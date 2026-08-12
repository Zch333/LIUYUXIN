/**
 * 训练引擎运行时状态管理。
 *
 * 🧠 管理一次训练 Session 的全过程状态：
 * - Session ID（后端分配的训练会话标识，用于 Trial 数据上报关联）
 * - Trial 列表（每个 Trial 的刺激、反应时、正确性、质控事件等）
 * - 质控事件累积（失焦、切屏、长帧等影响数据有效性的环境事件）
 *
 * 🎯 设计要点：
 * - 使用 LosslessXinyiId 保持后端 long 类型 ID 的精度（避免 JS number 截断）
 * - setTrials 采用批量写入而非逐条 push，避免每 Trial 触发 Pinia 响应式更新
 *   造成不必要的渲染开销（训练循环中 Trial 频率高，每秒可能多个）
 *
 * 📘 类型说明：
 * - `LosslessXinyiId` = string，用于安全传输后端 long/Int64 ID
 * - `XyTrial` 是前端训练引擎的核心数据结构，包含刺激呈现与反应记录
 * - `QualityState` 来自质控模块，记录失焦/切屏/长帧等事件计数
 */
import { defineStore } from 'pinia';
import type { LosslessXinyiId } from '/@/utils/xinyi-id';
import type { XyTrial } from '/@/training-engine/types/trial';
import type { QualityState } from '/@/training-engine/core/quality-control';

export const useXinyiTraining = defineStore('xinyiTraining', {
	state: () => ({
		/** 当前训练 Session 的后端 ID（startTrainingSession 返回），练习模式下为 undefined */
		sessionId: undefined as LosslessXinyiId | undefined,
		/** 本次 Session 的所有 Trial 数据，按时间正序排列 */
		trials: [] as XyTrial[],
		/** 质控事件累积列表，用于上报后端判定 Trial 有效性 */
		qualityEvents: [] as Partial<QualityState>[],
	}),
	actions: {
		/** 初始化一次新的训练 Session，清空历史数据并记录 Session ID */
		start(sessionId: LosslessXinyiId) {
			this.sessionId = sessionId;
			this.trials = [];
			this.qualityEvents = [];
		},
		/** 逐条追加 Trial 数据（适用于边训练边记录的场景） */
		addTrial(trial: XyTrial) {
			this.trials.push(trial);
		},
		/** Trial 循环结束后一次性写入，避免每 Trial 触发响应式更新 */
		setTrials(trials: XyTrial[]) {
			this.trials = trials;
		},
		/** 追加一条质控事件（失焦、切屏、长帧等），上报时附带在 Session 数据中 */
		addQualityEvent(event: Partial<QualityState>) {
			this.qualityEvents.push(event);
		},
		/** 清空所有训练状态，通常在训练结束或退出时调用 */
		clear() {
			this.sessionId = undefined;
			this.trials = [];
			this.qualityEvents = [];
		},
	},
});
