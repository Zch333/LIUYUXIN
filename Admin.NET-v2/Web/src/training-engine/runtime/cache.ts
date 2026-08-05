/**
 * 离线缓存模块（IndexedDB 断点续传）。
 *
 * 网络不稳定时训练数据不能丢：使用浏览器内置的 IndexedDB 数据库缓存未成功上传的
 * 训练 Session，待网络恢复后自动重试（retryPendingSessions）。
 *
 * 并发与隔离模型：
 * - 单记录 put/update/delete，绝不执行全量 clear + 重写；
 * - 同一账号租户在多标签页之间使用 Web Locks，旧浏览器退回 IndexedDB lease；
 * - 每条记录带 ownerScope 与 composite cacheKey，查询永远按当前账号租户过滤；
 * - v1 的无作用域 pendingSessions 仓库保留为 legacy 数据，不自动归属到当前账号，
 *   避免共享设备把旧数据错误地绑定给新登录用户。
 *
 * 阶段即时持久化：upload 成功立刻落库 __uploadDone=true，之后 finish 失败不会退回
 * 整包重传。超过 TTL 或容量阈值只标记/阻断，不静默删除训练数据。
 */

import { clientApi } from '/@/api/xinyi';
import { Session } from '/@/utils/storage';
import { requireLosslessXinyiId, tryLosslessXinyiId, type LosslessXinyiId } from '/@/utils/xinyi-id';

/** IndexedDB 数据库名称 */
const dbName = 'xinyi-training-cache';
/** v1 的 pendingSessions 仓库保留为不可自动迁移的 legacy 数据。 */
const legacyPendingStoreName = 'pendingSessions';
/** 当前带作用域的活动仓库。 */
const pendingStoreName = 'pendingSessionsV2';
/** 跨标签页 Web Locks 不可用时的租约仓库。 */
const retryLeaseStoreName = 'retryLeases';
/** 数据库版本号（v2 新增带作用域仓库与 lease 仓库，不删除 v1 数据）。 */
const dbVersion = 2;
const ownerScopeIndexName = 'ownerScope';
const lockNamePrefix = 'xinyi-training-sync';
const retryLeaseDurationMs = 30 * 1000;
const retryLeaseRenewIntervalMs = 10 * 1000;
const retryLeasePollIntervalMs = 250;

/** 待同步软上限：超过后阻止新训练，但绝不删除缓存记录。 */
export const maxPendingSessionCount = 20;
/** 缓存关注阈值：24 小时，仅派生 needsAttention。 */
const attentionThresholdMs = 24 * 60 * 60 * 1000;
/** 缓存状态变更事件名。 */
export const pendingSessionsChangedEvent = 'xinyi-training-pending-changed';

/**
 * 待上传训练 Session 的持久化结构。
 * ownerScope 使用当前租户 + 当前账号，不使用姓名、手机号等 PII；cacheKey 还绑定
 * participantId 与 sessionId，避免同账号的不同被试/Session 互相覆盖。
 */
export interface PendingTrainingSession {
	sessionId: LosslessXinyiId;
	participantId: LosslessXinyiId;
	ownerScope: string;
	cacheKey: string;
	createdAt?: number;
	/** upload 已成功，补传仅 finish。 */
	__uploadDone?: boolean;
	/** 超过 24 小时未同步（读取时派生，不写库）。 */
	needsAttention?: boolean;
	/** 最近一次补传失败时间。 */
	lastRetryAt?: number;
	[key: string]: unknown;
}

/** 调用方提供业务载荷，ownerScope/cacheKey 由缓存边界根据当前身份重新计算。 */
export type PendingTrainingSessionInput = Omit<PendingTrainingSession, 'ownerScope' | 'cacheKey'> & Partial<Pick<PendingTrainingSession, 'ownerScope' | 'cacheKey'>>;

interface RetryLease {
	ownerScope: string;
	ownerId: string;
	expiresAt: number;
}

interface StoredUserInfo {
	id?: unknown;
	currentTenantId?: unknown;
	tenantId?: unknown;
}

export interface PendingSessionRetryResult {
	totalCount: number;
	successCount: number;
	failedCount: number;
}

const requestToPromise = <T>(request: IDBRequest<T>) =>
	new Promise<T>((resolve, reject) => {
		request.onsuccess = () => resolve(request.result);
		request.onerror = () => reject(request.error);
	});

const transactionDone = (transaction: IDBTransaction) =>
	new Promise<void>((resolve, reject) => {
		transaction.oncomplete = () => resolve();
		transaction.onerror = () => reject(transaction.error);
		transaction.onabort = () => reject(transaction.error);
	});

/** 打开 IndexedDB；旧 v1 仓库故意不删除、不重写、不自动分配 ownerScope。 */
const openDb = () =>
	new Promise<IDBDatabase>((resolve, reject) => {
		const request = indexedDB.open(dbName, dbVersion);
		request.onupgradeneeded = () => {
			const db = request.result;
			if (!db.objectStoreNames.contains(pendingStoreName)) {
				const store = db.createObjectStore(pendingStoreName, { keyPath: 'cacheKey' });
				store.createIndex(ownerScopeIndexName, ownerScopeIndexName, { unique: false });
				store.createIndex('createdAt', 'createdAt', { unique: false });
			}
			if (!db.objectStoreNames.contains(retryLeaseStoreName)) {
				db.createObjectStore(retryLeaseStoreName, { keyPath: 'ownerScope' });
			}
			// legacyPendingStoreName 只用于说明兼容边界：绝不删除或批量迁移旧记录。
			void legacyPendingStoreName;
		};
		request.onsuccess = () => resolve(request.result);
		request.onerror = () => reject(request.error);
	});

const notifyPendingChanged = () => window.dispatchEvent(new Event(pendingSessionsChangedEvent));

/** 从当前登录会话读取租户/账号身份；缺失时 fail closed，不展示任意共享缓存。 */
const getCurrentOwnerScope = (): string | undefined => {
	let storedUserInfo: StoredUserInfo | undefined;
	try {
		const value = Session.get('userInfo');
		if (value && typeof value === 'object') storedUserInfo = value as StoredUserInfo;
	} catch {
		return undefined;
	}

	const userId = tryLosslessXinyiId(storedUserInfo?.id);
	const tenantId = tryLosslessXinyiId(storedUserInfo?.currentTenantId ?? storedUserInfo?.tenantId);
	if (!userId || !tenantId) return undefined;
	return `${tenantId}:${userId}`;
};

/** 上传/保存前要求有明确的账号租户归属，防止缓存落入无主共享空间。 */
export const requireCurrentTrainingOwnerScope = (): string => {
	const ownerScope = getCurrentOwnerScope();
	if (!ownerScope) throw new Error('Training cache owner scope is unavailable; refusing unscoped persistence');
	return ownerScope;
};

const buildCacheKey = (ownerScope: string, participantId: LosslessXinyiId, sessionId: LosslessXinyiId) => `${ownerScope}:${participantId}:${sessionId}`;

const normalizePendingPayload = (payload: PendingTrainingSessionInput): PendingTrainingSession => {
	const sessionId = requireLosslessXinyiId(payload.sessionId, 'sessionId');
	const participantId = requireLosslessXinyiId(payload.participantId, 'participantId');
	const ownerScope = requireCurrentTrainingOwnerScope();
	const createdAt = typeof payload.createdAt === 'number' ? payload.createdAt : Date.now();
	return {
		...payload,
		sessionId,
		participantId,
		ownerScope,
		cacheKey: buildCacheKey(ownerScope, participantId, sessionId),
		createdAt,
	};
};

const putPendingSession = async (payload: PendingTrainingSession): Promise<void> => {
	const db = await openDb();
	try {
		const transaction = db.transaction(pendingStoreName, 'readwrite');
		transaction.objectStore(pendingStoreName).put(payload);
		await transactionDone(transaction);
	} finally {
		db.close();
	}
	notifyPendingChanged();
};

/** 只在当前作用域仍持有该 key 时删除，避免旧快照删除其他作用域的数据。 */
const deletePendingSession = async (ownerScope: string, cacheKey: string): Promise<boolean> => {
	const db = await openDb();
	let deleted = false;
	try {
		const transaction = db.transaction(pendingStoreName, 'readwrite');
		const store = transaction.objectStore(pendingStoreName);
		const done = transactionDone(transaction);
		const current = await requestToPromise<PendingTrainingSession | undefined>(store.get(cacheKey));
		if (current?.ownerScope === ownerScope) {
			store.delete(cacheKey);
			deleted = true;
		}
		await done;
	} finally {
		db.close();
	}
	if (deleted) notifyPendingChanged();
	return deleted;
};

/** 只更新仍存在的记录；记录已被另一标签页删除时绝不重新 put（防止复活）。 */
const updatePendingSessionIfPresent = async (ownerScope: string, cacheKey: string, patch: Partial<Pick<PendingTrainingSession, '__uploadDone' | 'lastRetryAt'>>): Promise<boolean> => {
	const db = await openDb();
	let updated = false;
	try {
		const transaction = db.transaction(pendingStoreName, 'readwrite');
		const store = transaction.objectStore(pendingStoreName);
		const done = transactionDone(transaction);
		const current = await requestToPromise<PendingTrainingSession | undefined>(store.get(cacheKey));
		if (current?.ownerScope === ownerScope) {
			store.put({ ...current, ...patch, ownerScope: current.ownerScope, cacheKey: current.cacheKey });
			updated = true;
		}
		await done;
	} finally {
		db.close();
	}
	if (updated) notifyPendingChanged();
	return updated;
};

/** 按当前账号租户的 ownerScope 读取，legacy v1 仓库不会被混入结果。 */
const readAllPendingSessions = async (ownerScope: string): Promise<PendingTrainingSession[]> => {
	const db = await openDb();
	try {
		const transaction = db.transaction(pendingStoreName, 'readonly');
		const done = transactionDone(transaction);
		const store = transaction.objectStore(pendingStoreName);
		const list = await requestToPromise<PendingTrainingSession[]>(store.index(ownerScopeIndexName).getAll(ownerScope));
		await done;
		return list
			.filter((item) => item?.ownerScope === ownerScope && Boolean(item?.sessionId) && Boolean(item?.cacheKey))
			.map((item) => {
				const createdAt = item.createdAt ?? Date.now();
				return { ...item, createdAt, needsAttention: Date.now() - createdAt > attentionThresholdMs };
			})
			.sort((left, right) => (left.createdAt ?? 0) - (right.createdAt ?? 0));
	} finally {
		db.close();
	}
};

/** 保存一条待补传 Session；participantId、账号和租户均必须能无损归一化。 */
export const savePendingSession = async (payload: PendingTrainingSessionInput) => {
	await putPendingSession(normalizePendingPayload(payload));
};

export const getPendingSessionCount = async () => {
	const ownerScope = getCurrentOwnerScope();
	return ownerScope ? (await readAllPendingSessions(ownerScope)).length : 0;
};

export const getAttentionNeededSessionCount = async () => {
	const ownerScope = getCurrentOwnerScope();
	return ownerScope ? (await readAllPendingSessions(ownerScope)).filter((item) => item.needsAttention).length : 0;
};

const createLeaseOwnerId = () => (typeof crypto !== 'undefined' && typeof crypto.randomUUID === 'function' ? crypto.randomUUID() : `${Date.now()}-${Math.random().toString(36).slice(2)}`);

const wait = (milliseconds: number) => new Promise<void>((resolve) => window.setTimeout(resolve, milliseconds));

const tryAcquireRetryLease = async (ownerScope: string, ownerId: string): Promise<boolean> => {
	const db = await openDb();
	try {
		const transaction = db.transaction(retryLeaseStoreName, 'readwrite');
		const done = transactionDone(transaction);
		const store = transaction.objectStore(retryLeaseStoreName);
		const current = await requestToPromise<RetryLease | undefined>(store.get(ownerScope));
		const now = Date.now();
		if (current && current.ownerId !== ownerId && current.expiresAt > now) {
			await done;
			return false;
		}
		store.put({ ownerScope, ownerId, expiresAt: now + retryLeaseDurationMs });
		await done;
		return true;
	} finally {
		db.close();
	}
};

const renewRetryLease = async (ownerScope: string, ownerId: string): Promise<boolean> => {
	const db = await openDb();
	try {
		const transaction = db.transaction(retryLeaseStoreName, 'readwrite');
		const done = transactionDone(transaction);
		const store = transaction.objectStore(retryLeaseStoreName);
		const current = await requestToPromise<RetryLease | undefined>(store.get(ownerScope));
		if (!current || current.ownerId !== ownerId) {
			await done;
			return false;
		}
		store.put({ ...current, expiresAt: Date.now() + retryLeaseDurationMs });
		await done;
		return true;
	} finally {
		db.close();
	}
};

const releaseRetryLease = async (ownerScope: string, ownerId: string): Promise<void> => {
	const db = await openDb();
	try {
		const transaction = db.transaction(retryLeaseStoreName, 'readwrite');
		const done = transactionDone(transaction);
		const store = transaction.objectStore(retryLeaseStoreName);
		const current = await requestToPromise<RetryLease | undefined>(store.get(ownerScope));
		if (current?.ownerId === ownerId) store.delete(ownerScope);
		await done;
	} finally {
		db.close();
	}
};

const withIndexedDbLease = async <T>(ownerScope: string, work: () => Promise<T>): Promise<T> => {
	const ownerId = createLeaseOwnerId();
	while (!(await tryAcquireRetryLease(ownerScope, ownerId))) await wait(retryLeasePollIntervalMs);

	const renewTimer = window.setInterval(() => {
		void renewRetryLease(ownerScope, ownerId).catch((error) => {
			console.warn('[XinYi] training cache lease renewal failed', { ownerScope, error });
		});
	}, retryLeaseRenewIntervalMs);
	try {
		return await work();
	} finally {
		window.clearInterval(renewTimer);
		try {
			await releaseRetryLease(ownerScope, ownerId);
		} catch (error) {
			console.warn('[XinYi] training cache lease release failed', { ownerScope, error });
		}
	}
};

/**
 * 同一账号租户的上传与补传共用互斥锁，防止一个标签页 delete 后另一个标签页 catch put
 * 旧快照复活。现代浏览器优先使用 Web Locks，旧浏览器使用 IndexedDB lease。
 */
export const withTrainingSyncLock = async <T>(ownerScope: string, work: () => Promise<T>): Promise<T> => {
	if (typeof navigator !== 'undefined' && navigator.locks) {
		return navigator.locks.request(`${lockNamePrefix}:${ownerScope}`, { mode: 'exclusive' }, () => work());
	}
	return withIndexedDbLease(ownerScope, work);
};

const retryPendingSessionsOnce = async (ownerScope: string): Promise<PendingSessionRetryResult> => {
	const pending = await readAllPendingSessions(ownerScope);
	let successCount = 0;
	let failedCount = 0;

	for (const payload of pending) {
		const sessionId = tryLosslessXinyiId(payload.sessionId);
		if (!sessionId) {
			console.warn('[XinYi] pending training session retry blocked because its identifier is lossy');
			failedCount++;
			continue;
		}

		let uploadDone = payload.__uploadDone === true;
		const normalizedPayload = { ...payload, sessionId };
		try {
			if (!uploadDone) {
				await clientApi.uploadSession(normalizedPayload);
				uploadDone = true;
				// 记录若已被另一标签页完成并删除，则不重新 put；继续 finish 是幂等的。
				await updatePendingSessionIfPresent(payload.ownerScope, payload.cacheKey, { __uploadDone: true });
			}
			await clientApi.finishSession(sessionId);
			await deletePendingSession(payload.ownerScope, payload.cacheKey);
			successCount++;
		} catch (error) {
			failedCount++;
			// 记录已被删除时只记录诊断，不复活旧缓存。
			await updatePendingSessionIfPresent(payload.ownerScope, payload.cacheKey, {
				__uploadDone: uploadDone,
				lastRetryAt: Date.now(),
			});
			console.warn('[XinYi] pending training session retry failed', { sessionId, error });
		}
	}

	return { totalCount: pending.length, successCount, failedCount };
};

let retryInFlight: Promise<PendingSessionRetryResult> | undefined;

/** 同一页面合并并发重试，跨页面互斥由 withTrainingSyncLock 保证。 */
export const retryPendingSessions = (): Promise<PendingSessionRetryResult> => {
	retryInFlight ??= (async () => {
		const ownerScope = getCurrentOwnerScope();
		if (!ownerScope) return { totalCount: 0, successCount: 0, failedCount: 0 };
		return withTrainingSyncLock(ownerScope, () => retryPendingSessionsOnce(ownerScope));
	})().finally(() => {
		retryInFlight = undefined;
	});
	return retryInFlight;
};
