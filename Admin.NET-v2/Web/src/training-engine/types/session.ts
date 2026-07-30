import type { XyTrial } from './trial';
import type { LosslessXinyiId } from '/@/utils/xinyi-id';

/**
 * 训练 Session 上报载荷（Post 到后端的完整数据结构）。
 *
 * 🎯 一次完整的训练 Session（如"完成一次 2-back 训练"）结束后，前端将所有
 * Trial 数据和汇总统计打包为 XyTrainingSessionPayload，通过 uploader 发送到后端。
 *
 * 🧠 Session vs Trial vs Task：
 * - Task（任务）：一种范式类型定义（如 N-back 任务的配置参数）
 * - Session（会话）：一次训练过程，由一系列 Trial 组成，关联到一个 Task
 * - Trial（试次）：最小的实验单元，单次"刺激→响应"周期
 *
 * ⚠️ 注意：此类型也作为部分上传失败后 IndexedDB 缓存的内容结构，
 * 修改字段后需确保与后端 API 契约一致（Admin.NET 对应 Controller 的入参 DTO）。
 */
export interface XyTrainingSessionPayload {
	/** 后端 Session 记录主键（由 startSession API 返回） */
	sessionId: LosslessXinyiId;

	/** 所属科研项目 ID（可选，有些 Session 可能独立于项目） */
	projectId?: LosslessXinyiId;

	/** 训练被试 ID（由系统分配） */
	participantId?: LosslessXinyiId;

	/** 关联 Task 记录主键 */
	taskId: LosslessXinyiId;

	/** Session 开始时间（ISO 8601 字符串，如 '2026-07-09T10:30:00.000Z'） */
	startTime: string;

	/** Session 结束时间（ISO 8601 字符串） */
	endTime: string;

	/** 总 Trial 数（含无效） */
	totalTrialsCount: number;

	/** 有效 Trial 中回答正确的数量 */
	correctTrialsCount: number;

	/** 正确 Trial 的反应时平均值（毫秒） */
	averageReactionTime: number;

	/** 设备检查快照（JSON 字符串，含屏幕尺寸、DPR 等环境信息） */
	deviceCheckSnapshotJson?: string;

	/**
	 * 质控遥测数据（JSON 字符串，含失焦次数、切屏次数、长帧记录等聚合统计）。
	 * 用于后端/科研端监测试验环境质量，进行数据清洗决策。
	 */
	qualityTelemetryJson?: string;

	/** 完整性签名（HMAC-SHA256），用于防篡改校验，见 integrity.ts */
	integritySignature?: string;

	/** 所有 Trial 的完整数据数组 */
	trials: XyTrial[];
}
