/**
 * 训练数据上传模块（带断点续传能力）。
 *
 * 🧠 上传分两阶段（幂等性设计）：
 * 阶段 1 — uploadSession：上传 Trials 和 Session 数据到后端
 * 阶段 2 — finishSession：通知后端标记 Session 完成（触发后续处理流程）
 *
 * ⚠️ 稳定性策略：
 * - upload 失败 → 整包缓存在 IndexedDB（含 Trial 数据），后续重试
 * - upload 成功但 finish 失败 → 仅缓存 finish 请求（不含 Trial），避免重复写库
 * - 标记 `__uploadDone: true` 表示 "Trial 已入后端库，不要再 upload"
 *
 * 📘 TypeScript 语法：
 * - `...payload` 是扩展运算符（Spread），将对象的属性"展开"到新对象中
 * - `{ ...payload, __uploadDone: false }` 创建一个新对象，包含 payload 的所有属性，
 *   然后覆盖 __uploadDone 属性。这是不可变更新的惯用手法。
 * - `console.warn(...)` 在训练引擎中作为"非关键错误"的日志方式，
 *   不影响用户体验但可被监控系统捕获。
 */

import { clientApi, type XinyiRecord } from '/@/api/xinyi';
import { requireLosslessXinyiId, type LosslessXinyiId } from '/@/utils/xinyi-id';
import { requireCurrentTrainingOwnerScope, savePendingSession, withTrainingSyncLock } from './cache';

/**
 * 训练上传载荷类型。
 * 继承 XinyiRecord（后端 API DTO），扩展 __uploadDone 内部标记。
 *
 * @property __uploadDone - 内部标记：upload 阶段已完成（Trial 已入后端库），
 *   仅 finish 阶段待重试。防止断点续传时重复 upload 导致 Trial 数据重复入库。
 */
export type TrainingUploadPayload = XinyiRecord & {
	sessionId: LosslessXinyiId;
	participantId: LosslessXinyiId;
	/** 内部标记：upload 已成功、仅 finish 待重试（勿重复 upload 防重复 Trial） */
	__uploadDone?: boolean;
};

/**
 * 上传 + 完成训练 Session。
 *
 * 上载流程：
 * 1. 若 __uploadDone ≠ true，调 uploadSession API 上传 Trial 数据
 *    失败 → savePendingSession({ __uploadDone: false }) 缓存待重试
 * 2. 调 finishSession API 通知后端 Session 完成
 *    失败 → savePendingSession({ __uploadDone: true }) 缓存仅 finish 重试
 *
 * @param payload - 训练 Session 数据
 * @returns 是否全部成功（false 表示已缓存待重试）
 */
export const uploadTrainingSession = async (payload: TrainingUploadPayload): Promise<boolean> => {
	const sessionId = requireLosslessXinyiId(payload.sessionId, 'sessionId');
	const normalizedPayload = { ...payload, sessionId };
	const ownerScope = requireCurrentTrainingOwnerScope();

	return withTrainingSyncLock(ownerScope, async () => {
		try {
			// 阶段 1：上传 Trial 数据（如果之前未成功过）
			if (!payload.__uploadDone) {
				await clientApi.uploadSession(normalizedPayload);
			}
		} catch (error) {
			console.warn('[XinYi] training session upload failed, cached for retry', error);
			await savePendingSession({ ...normalizedPayload, __uploadDone: false });
			return false;
		}

		try {
			// 阶段 2：通知后端完成 Session
			await clientApi.finishSession(sessionId);
			return true;
		} catch (error) {
			console.warn('[XinYi] training session finish failed, cached for finish-only retry', error);
			await savePendingSession({ ...normalizedPayload, __uploadDone: true });
			return false;
		}
	});
};
