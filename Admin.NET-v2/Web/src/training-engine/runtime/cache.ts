/**
 * 离线缓存模块（IndexedDB 断点续传）。
 *
 * 🧠 网络不稳定时训练数据不能丢：
 * 使用浏览器内置的 IndexedDB 数据库缓存未成功上传的训练 Session，
 * 待网络恢复后自动重试（retryPendingSessions）。
 *
 * 🎯 缓存容量控制：
 * - 最大缓存 20 条 Pending Session（maxPendingCount）
 * - TTL 24 小时（ttlMs = 24 * 60 * 60 * 1000），过期自动清除
 * - 超限时丢弃最旧的 Session（保留最新的 20 条）
 *
 * 📘 IndexedDB 基础概念：
 * - **Database**（数据库）：应用级，如 'xinyi-training-cache'
 * - **Object Store**（对象仓库）：类似 SQL 表，如 'pendingSessions'
 * - **Index**（索引）：加速查询的二级索引，如 'createdAt' 用于按时间排序
 * - **Key Path**（键路径）：类似主键，此处为 'sessionId'
 *
 * 📘 TypeScript 语法：
 * - `IndexedDB` 使用异步 API，全部基于回调（onsuccess、onerror），
 *   这里用 `requestToPromise` 和 `transactionDone` 包装为 Promise 模式，
 *   以支持 async/await 语法
 * - `new Promise<T>((resolve, reject) => { ... })` 是从回调到 Promise 的标准包装方式
 * - `finally { db.close() }` 确保数据库连接被关闭（finally 不管成功/失败都会执行）
 * - `window.dispatchEvent(new Event(...))` 触发自定义事件，通知 UI 层更新待缓存计数
 * - `(window as any)` 类型断言绕过 TypeScript 的类型检查（某些浏览器特定的 API）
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
/** 最大缓存条目数 */
const maxPendingCount = 20;
/** 缓存 TTL：24 小时（毫秒） */
const ttlMs = 24 * 60 * 60 * 1000;
/** 缓存状态变更事件名（UI 可通过此事件监听重试结果更新） */
export const pendingSessionsChangedEvent = 'xinyi-training-pending-changed';

/**
 * 待上传的训练 Session 数据结构。
 *
 * @property sessionId - Session 主键（也是 IndexedDB 的 keyPath 主键）
 * @property createdAt - 创建时间戳（毫秒），用于 TTL 和排序
 * @property __uploadDone - upload 阶段已完成标记
 */
interface PendingTrainingSession {
	sessionId: LosslessXinyiId;
	createdAt?: number;
	/** upload 已成功，补传仅 finish */
	__uploadDone?: boolean;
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

/**
 * 裁剪列表：移除 TTL 过期的 Session，并限制最大数量。
 *
 * 🧠 按创建时间排序，保留最新的 maxPendingCount 条，
 * 且所有条目必须在 TTL 窗口内。
 *
 * @param list - Pending Session 列表
 * @returns 裁剪后的列表
 */
const prune = (list: PendingTrainingSession[]) => {
	const now = Date.now();
	return list
		.filter((item) => item?.sessionId && now - (item.createdAt ?? now) <= ttlMs)
		.slice(-maxPendingCount);
};

/**
 * 读取所有 Pending Session（不裁剪）。
 *
 * @returns Pending Session 列表，按 createdAt 升序（旧的在前）
 */
const readAllPendingSessions = async () => {
	const db = await openDb();
	try {
		const transaction = db.transaction(pendingStoreName, 'readonly');
		const store = transaction.objectStore(pendingStoreName);
		const list = await requestToPromise<PendingTrainingSession[]>(store.getAll());
		return list.sort((left, right) => (left.createdAt ?? 0) - (right.createdAt ?? 0));
	} finally {
		db.close();
	}
};

/**
 * 清空并重新写入 Pending Session 列表。
 *
 * 🧠 全量替换而非逐条增删，是因为 IndexedDB 在批量操作时：
 * - clear() + 批量 put() 比逐条 add/delete 事务更少，性能更好
 * - 逻辑更简单：读全量 → 内存中修改 → 清空 → 全量写回
 *
 * @param list - 要写入的新列表（会先 prune 再写入）
 */
const writePendingSessions = async (list: PendingTrainingSession[]) => {
	const pruned = prune(list);
	const db = await openDb();
	try {
		const transaction = db.transaction(pendingStoreName, 'readwrite');
		const store = transaction.objectStore(pendingStoreName);
		await requestToPromise(store.clear());
		pruned.forEach((payload) => store.put(payload));
		await transactionDone(transaction);
	} finally {
		db.close();
	}
	window.dispatchEvent(new Event(pendingSessionsChangedEvent));
};

/**
 * 读取 Pending Session 列表（读取后自动裁剪过期条目）。
 *
 * @returns 有效的 Pending Session 列表
 */
const readPendingSessions = async () => {
	const list = await readAllPendingSessions();
	const pruned = prune(list);
	if (pruned.length !== list.length) await writePendingSessions(pruned);
	return pruned;
};

/**
 * 保存一条 Pending Session（上传失败的训练数据）。
 *
 * 🧠 如果缓存已满（超过 maxPendingCount），最旧的条目被自动丢弃。
 *
 * @param payload - 待缓存的 Session 数据
 */
export const savePendingSession = async (payload: PendingTrainingSession) => {
	const sessionId = requireLosslessXinyiId(payload.sessionId, 'sessionId');
	const list = await readPendingSessions();
	list.push({ ...payload, sessionId, createdAt: payload.createdAt ?? Date.now() });
	await writePendingSessions(list);
};

/**
 * 取出所有 Pending Session（读取并清空缓存）。
 *
 * 🧠 在 retryPendingSessions 之前调用此函数获取快照，
 * 避免重试过程中新写入的 Pending Session 被误取。
 *
 * @returns 所有被取出的 Pending Session
 */
export const takePendingSessions = async () => {
	const list = await readPendingSessions();
	await writePendingSessions([]);
	window.dispatchEvent(new Event(pendingSessionsChangedEvent));
	return list;
};

/**
 * 获取缓存中的 Pending Session 数量（UI 角标用）。
 *
 * @returns 待处理的 Session 数
 */
export const getPendingSessionCount = async () => (await readPendingSessions()).length;

/**
 * 重试所有 Pending Session 的上传。
 *
 * 🧠 针对每条缓存的 Session：
 * - 若 `__uploadDone` !== true → 先调 uploadSession 上传 Trial 数据
 * - 调 finishSession 标记完成
 * - 成功 → successCount++
 * - 失败 → 重新放回缓存（upload 失败保留 __uploadDone=false，仅 finish 失败标记 true）
 *
 * @returns 重试统计（总数、成功数、失败数）
 */
const retryPendingSessionsOnce = async (): Promise<PendingSessionRetryResult> => {
	const pending = await readPendingSessions();
	const failed: PendingTrainingSession[] = [];
	let successCount = 0;

	for (const payload of pending) {
		let uploadDone = payload.__uploadDone === true;
		const sessionId = tryLosslessXinyiId(payload.sessionId);
		if (!sessionId) {
			// 修复前缓存中的不安全 number 已无法还原；保留待办并阻断错误主键回传。
			console.warn('[XinYi] pending training session retry blocked because its legacy identifier is lossy');
			failed.push(payload);
			continue;
		}
		const normalizedPayload = { ...payload, sessionId };
		try {
			if (!uploadDone) {
				await clientApi.uploadSession(normalizedPayload);
				uploadDone = true;
			}
			await clientApi.finishSession(sessionId);
			successCount++;
		} catch {
			// upload 失败仍保留 false；只有 upload 已成功时才进入 finish-only 重试。
			failed.push({ ...normalizedPayload, __uploadDone: uploadDone });
		}
	}

	// 保留重试期间新写入的其它 Session，避免最后一次全量写回覆盖并发缓存。
	const retriedSessionIds = new Set(pending.map((item) => item.sessionId));
	const newlyPending = (await readPendingSessions()).filter((item) => !retriedSessionIds.has(item.sessionId));
	await writePendingSessions([...newlyPending, ...failed]);

	return {
		totalCount: pending.length,
		successCount,
		failedCount: failed.length,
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
