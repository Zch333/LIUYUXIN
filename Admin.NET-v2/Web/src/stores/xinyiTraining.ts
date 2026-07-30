import { defineStore } from 'pinia';
import type { LosslessXinyiId } from '/@/utils/xinyi-id';
import type { XyTrial } from '/@/training-engine/types/trial';
import type { QualityState } from '/@/training-engine/core/quality-control';

export const useXinyiTraining = defineStore('xinyiTraining', {
	state: () => ({
		sessionId: undefined as LosslessXinyiId | undefined,
		trials: [] as XyTrial[],
		qualityEvents: [] as Partial<QualityState>[],
	}),
	actions: {
		start(sessionId: LosslessXinyiId) {
			this.sessionId = sessionId;
			this.trials = [];
			this.qualityEvents = [];
		},
		addTrial(trial: XyTrial) {
			this.trials.push(trial);
		},
		/** Trial 循环结束后一次性写入，避免每 Trial 触发响应式更新 */
		setTrials(trials: XyTrial[]) {
			this.trials = trials;
		},
		addQualityEvent(event: Partial<QualityState>) {
			this.qualityEvents.push(event);
		},
		clear() {
			this.sessionId = undefined;
			this.trials = [];
			this.qualityEvents = [];
		},
	},
});
