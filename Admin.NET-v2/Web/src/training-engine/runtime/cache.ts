/**
 * 离线缓存模块（IndexedDB 断点续传）。
 *
 * 🧠 网络不稳定时训练数据不能丢：
 * 使用浏览器内置的 IndexedDB 数据库缓存未成功上传的训练 Session，
 * 待网络恢复后自动重试（retryPendingSessions）。
 *
 * 🎯 并发与数据安全模型（审阅报告 FE-01 / FE-02）：
 * - 逐记录原子操作：保存=单条 put、补传成功=单条 delete，
 *   绝不执行"读全量 → clear() → 全量重写"——该模型在多标签页/
 *   多窗口/Service Worker 并发下会用旧快照覆盖新数据，造成永久丢失。
 * - 阶段即时持久化：upload 成功立刻落库 `__uploadDone=true`，
 *   之后 finish 失败不会退回整包重传（防重复 Trial 入库）。
 * - 不静默删除：超过 TTL 或超过容量阈值的记录**不会被丢弃**，
 *   只标记 `needsAttention` 并交由 UI 明示、用户触发补传。
 *   这里缓存的是"尚未确认上传的训练 Session"，静默丢弃会损坏
 *   Trial 级科研数据、依从性指标与积分结算。
 *
 * 🎯 容量语义：
 * - maxPendingSessionCount 是"软上限"：超过后不删数据，
 *   由训练中心入口阻止开始新训练并提示先补传（防积压无限增长）。
 * - TTL 24 小时仅用于计算 needsAttention 标记，不参与删除。
 *
 * 📘 IndexedDB 基础概念：
 * - **Database**（数据库）：应用级，如 'xinyi-training-cache'
 * - **Object Store**（对象仓库）：类似 SQL 表，如 'pendingSessions'
 * - **Index**（索引）：加速查询的二级索引，如 'createdAt' 用于按时间排序
 * - **Key Path**（键路径）：类似主键，此处为 'sessionId'，
 *   同一 sessionId 的 put 是"原地更新"，不会产生重复记录。
 *
 * 📘 TypeScript 语法：
 * - `IndexedDB` 使用异步 API，全部基于回调（onsuccess、onerror），
 *   这里用 `requestToPromise` 和 `transactionDone` 包装为 Promise 模式，
 *   以支持 async/await 语法
 * - `new Promise<T>((resolve, reject) => { ... })` 是从回调到 Promise 的标准包装方式
 * - `finally { db.close() }` 确保数据库连接被关闭（finally 不管成功/失败都会执行）
 * - `window.dispatchEvent(new Event(...))` 触发自定义事件，通知 UI 层更新待缓存计数
 */

import { clientApi } from '/@/api/xinyi';
import {
	requireLosslessXinyiId,
	tryLosslessXinyiId,
	type LosslessXinyiId,
} from '/@/utils/xinyi-id';

/** IndexedDB 数据库名称 */
const dbName = 'xinyi-training-cache';
/** 数据库版本号（升级 schema 时递增） */
const dbVersion = 1;
/** 对象仓库名称（Pending Session 表） */
const pendingStoreName = 'pendingSessions';
/**
 * 待同步软上限（审阅报告 FE-02）：超过后训练中心阻止开始新训练并提示先补传。
 * ⚠️ 仅作告警/阻断阈值，绝不用于删除记录。
 */
export const maxPendingSessionCount = 20;
/** 缓存关注阈值：24 小时（毫秒）。超过仅标记 needsAttention，不删除 */
const attentionThresholdMs = 24 * 60 * 60 * 1000;
/** 缓存状态变更事件名（UI 可通过此事件监听重试结果更新） */
export const pendingSessionsChangedEvent = 'xinyi-training-pending-changed';

/**
 * 待上传的训练 Session 数据结构。
 *
 * @property sessionId - Session 主键（也是 IndexedDB 的 keyPath 主键）
 * @property createdAt - 创建时间戳（毫秒），用于 needsAttention 标记和排序
 * @property __uploadDone - upload 阶段已完成标记（Trial 已入后端库，仅 finish 待重试）
 * @property needsAttention - 派生标记：缓存超过 24 小时未同步（读取时计算，仅提示用）
 * @property lastRetryAt - 最近一次补传失败时间戳（诊断用）
 */
interface PendingTrainingSession {
	sessionId: LosslessXinyiId;
	createdAt?: number;
	/** upload 已成功，补传仅 finish */
	__uploadDone?: boolean;
	/** 超过 24 小时未同步（读取时派生，不写库） */
	needsAttention?: boolean;
	/** 最近一次补传失败时间 */
	lastRetryAt?: number;
	[key: string]: unknown;
}

export interface PendingSessionRetryResult {
	totalCount: number;
	successCount: number;
	failedCount: number;
}

/**
 * 将 IndexedDB 的 IDBRequest 转换为 Promise。
 *
 * 📘 TypeScript 泛型 `<T>` 允许此函数适用于任意类型的 IDBRequest，
 * 调用时通过 `requestToPromise<PendingTrainingSession[]>(store.getAll())`
 * 自动推断 T 的类型。
 *
 * @param request - IndexedDB 请求对象
 * @returns Promise，resolve 结果为 request.result
 */
const requestToPromise = <T>(request: IDBRequest<T>) =>
	new Promise<T>((resolve, reject) => {
		request.onsuccess = () => resolve(request.result);
		request.onerror = () => reject(request.error);
	});

/**
 * 将 IDBTransaction 完成事件转换为 Promise。
 *
 * 🧠 IndexedDB 的事务是异步提交的——即使 put/get 等操作成功，
 * 事务可能在之后才完全提交（oncomplete）。需要等待 oncomplete 事件
 * 才能确保数据真正写入磁盘。
 *
 * @param transaction - IndexedDB 事务
 * @returns Promise，事务完成时 resolve
 */
const transactionDone = (transaction: IDBTransaction) =>
	new Promise<void>((resolve, reject) => {
		transaction.oncomplete = () => resolve();
		transaction.onerror = () => reject(transaction.error);
		transaction.onabort = () => reject(transaction.error);
	});

/**
 * 打开 IndexedDB 数据库（自动创建/升级 schema）。
 *
 * 🧠 `onupgradeneeded` 在首次创建数据库或数据库版本号变更时触发。
 * 这里创建 pendingSessions 对象仓库（若不存在），并建立 createdAt 索引。
 */
const openDb = () =>
	new Promise<IDBDatabase>((resolve, reject) => {
		const request = indexedDB.open(dbName, dbVersion);
		request.onupgradeneeded = () => {
			const db = request.result;
			if (!db.objectStoreNames.contains(pendingStoreName)) {
				const store = db.createObjectStore(pendingStoreName, { keyPath: 'sessionId' });
				store.createIndex('createdAt', 'createdAt');
			}
		};
		request.onsuccess = () => resolve(request.result);
		request.onerror = () => reject(request.error);
	});

/** 通知 UI 层待同步计数已变化（角标/横幅刷新）。 */
const notifyPendingChanged = () => window.dispatchEvent(new Event(pendingSessionsChangedEvent));

/**
 * 单记录写入（审阅报告 FE-01 核心修复）。
 *
 * 🧠 keyPath 为 sessionId，put 对同一 Session 是"原地覆盖更新"，
 * 不会触碰任何其他记录——多标签页并发保存互不覆盖，
 * 从根上消除"读全量→清空→重写"的快照竞态。
 *
 * @param payload - 完整 Session 缓存记录
 */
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

/**
 * 单记录删除（审阅报告 FE-01 核心修复）。
 *
 * 🧠 只在"upload + finish 双双被服务端确认"后删除本记录，
 * 其他待同步记录不受任何影响。
 *
 * @param sessionId - 已确认同步完成的 Session 主键
 */
const deletePendingSession = async (sessionId: LosslessXinyiId): Promise<void> => {
	const db = await openDb();
	try {
		const transaction = db.transaction(pendingStoreName, 'readwrite');
		transaction.objectStore(pendingStoreName).delete(sessionId);
		await transactionDone(transaction);
	} finally {
		db.close();
	}
	notifyPendingChanged();
};

/**
 * 读取全部 Pending Session，并派生 needsAttention 标记。
 *
 * 🧠 审阅报告 FE-02：过期只改变状态、不删除数据。
 * 返回按 createdAt 升序（旧的在前），方便补传按产生顺序回放。
 *
 * @returns 标注 needsAttention 后的 Pending Session 列表
 */
const readAllPendingSessions = async (): Promise<PendingTrainingSession[]> => {
	const db = await openDb();
	try {
		const transaction = db.transaction(pendingStoreName, 'readonly');
		const list = await requestToPromise<PendingTrainingSession[]>(transaction.objectStore(pendingStoreName).getAll());
		return list
			.filter((item) => Boolean(item?.sessionId))
			.map((item) => {
				const createdAt = item.createdAt ?? Date.now();
				// 过期是"需要关注"的信息标记，绝不是删除依据
				return { ...item, createdAt, needsAttention: Date.now() - createdAt > attentionThresholdMs };
			})
			.sort((left, right) => (left.createdAt ?? 0) - (right.createdAt ?? 0));
	} finally {
		db.close();
	}
};

/**
 * 保存一条 Pending Session（上传失败的训练数据）。
 *
 * 🧠 审阅报告 FE-01/FE-02：
 * - 单条 put，不读取也不重写其他记录（并发安全）；
 * - 不执行容量/TTL 裁剪丢弃（数据安全）；
 *   超过软上限由训练中心入口阻断新训练并引导补传。
 *
 * @param payload - 待缓存的 Session 数据
 */
export const savePendingSession = async (payload: PendingTrainingSession) => {
	const sessionId = requireLosslessXinyiId(payload.sessionId, 'sessionId');
	await putPendingSession({ ...payload, sessionId, createdAt: payload.createdAt ?? Date.now() });
};

/**
 * 获取缓存中的 Pending Session 数量（UI 角标用）。
 *
 * @returns 待处理的 Session 数（含超过 24h 的记录，不会因过期而减少）
 */
export const getPendingSessionCount = async () => (await readAllPendingSessions()).length;

/**
 * 获取超过 24 小时仍未同步的记录数（UI 强提醒用）。
 *
 * 🧠 超过 24 小时通常意味着长期断网或账号长期未登录，
 * UI 应给出比普通待同步更强的提示，但数据仍在、仍可补传。
 *
 * @returns 需要关注的 Session 数
 */
export const getAttentionNeededSessionCount = async () => (await readAllPendingSessions()).filter((item) => item.needsAttention).length;

/**
 * 重试所有 Pending Session 的上传。
 *
 * 🧠 针对每条缓存的 Session（审阅报告 FE-01 逐记录语义）：
 * - 若 `__uploadDone` !== true → 先调 uploadSession 上传 Trial 数据，
 *   成功后**立即**持久化 `__uploadDone=true`（崩溃也不退回整包重传）
 * - 再调 finishSession 标记完成
 * - 双确认 → 单条 delete 自身；失败 → 单条 put 保留最新阶段与 lastRetryAt
 * - 全程无 clear()：重试期间其他窗口新保存的 Session 不受影响
 *
 * @returns 重试统计（总数、成功数、失败数）
 */
const retryPendingSessionsOnce = async (): Promise<PendingSessionRetryResult> => {
	const pending = await readAllPendingSessions();
	let successCount = 0;
	let failedCount = 0;

	for (const payload of pending) {
		const sessionId = tryLosslessXinyiId(payload.sessionId);
		if (!sessionId) {
			// 修复前缓存中的不安全 number 已无法还原；保留记录待人工诊断，阻断错误主键回传。
			console.warn('[XinYi] pending training session retry blocked because its legacy identifier is lossy');
			failedCount++;
			continue;
		}

		let uploadDone = payload.__uploadDone === true;
		const normalizedPayload = { ...payload, sessionId };
		try {
			if (!uploadDone) {
				await clientApi.uploadSession(normalizedPayload);
				uploadDone = true;
				// 阶段推进立即落库：后续 finish 失败仅重试 finish，绝不整包重传
				await putPendingSession({ ...normalizedPayload, __uploadDone: true });
			}
			await clientApi.finishSession(sessionId);
			// upload + finish 双确认后才删除本记录
			await deletePendingSession(sessionId);
			successCount++;
		} catch (error) {
			failedCount++;
			// 仅更新本记录的最新阶段（不动其他记录）；upload 未成功保持 __uploadDone=false
			await putPendingSession({ ...normalizedPayload, __uploadDone: uploadDone, lastRetryAt: Date.now() });
			console.warn('[XinYi] pending training session retry failed', { sessionId, error });
		}
	}

	return {
		totalCount: pending.length,
		successCount,
		failedCount,
	};
};

let retryInFlight: Promise<PendingSessionRetryResult> | undefined;

/** 同一页面生命周期内合并并发重试，避免布局与训练中心同时重复提交。 */
export const retryPendingSessions = (): Promise<PendingSessionRetryResult> => {
	retryInFlight ??= retryPendingSessionsOnce().finally(() => {
		retryInFlight = undefined;
	});
	return retryInFlight;
};
