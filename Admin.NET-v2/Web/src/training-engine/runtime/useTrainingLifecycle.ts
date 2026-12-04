import { onBeforeUnmount, reactive } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { ElMessage } from 'element-plus';
import { useXinyiTraining } from '/@/stores/xinyiTraining';
import { createQualityState, type QualityState } from '/@/training-engine/core/quality-control';
import { enterFullscreen, exitFullscreen } from '/@/training-engine/runtime/fullscreen';
import { attachTrainingGuards, type TrainingGuardsDispose } from '/@/training-engine/runtime/training-guards';
import {
	finishTrainingSession,
	parseTaskParams,
	startTrainingSession,
	type TrainingSessionContext,
} from '/@/training-engine/runtime/session';
import type { XyTrial } from '/@/training-engine/types/trial';

export interface TrainingLifecycleOptions {
	taskType: number;
	requireFullscreen?: boolean;
	onCleanup?: () => void;
}

/**
 * 统一训练任务页生命周期 Composable：
 * 收敛全屏切换、切屏/失焦质控守卫、Session 启动与离线暂存上报、异常回滚与卸载清理。
 */
export function useTrainingLifecycle(options: TrainingLifecycleOptions) {
	const requireFullscreen = options.requireFullscreen ?? true;
	const router = useRouter();
	const route = useRoute();
	const trainingStore = useXinyiTraining();
	const quality = reactive(createQualityState());
	let session: TrainingSessionContext | undefined;
	let disposeGuards: TrainingGuardsDispose | undefined;

	const resetGuards = () => {
		disposeGuards?.();
		disposeGuards = undefined;
		Object.assign(quality, createQualityState());
	};

	const routeTaskId = () => route.query.taskId ?? 0;

	const beginSession = async (practice: boolean) => {
		options.onCleanup?.();
		resetGuards();
		session = practice ? undefined : await startTrainingSession(options.taskType, routeTaskId());
		const params = parseTaskParams(session?.paramsJson);
		if (session?.sessionId) trainingStore.start(session.sessionId);
		else trainingStore.clear();
		if (requireFullscreen) await enterFullscreen();
		disposeGuards = attachTrainingGuards(quality);
		return { session, params };
	};

	const finishAndSync = async (
		trials: XyTrial[],
		telemetry: Record<string, unknown>,
		offlineWarning = '训练数据已暂存，将在网络恢复后重试同步'
	) => {
		if (trials.length > 0) trainingStore.setTrials(trials);
		trainingStore.addQualityEvent({ ...quality });
		if (session?.sessionId) {
			const uploaded = await finishTrainingSession(session, trials, telemetry);
			if (!uploaded) ElMessage.warning(offlineWarning);
		}
	};

	const abortSession = async (errorMessage?: string) => {
		options.onCleanup?.();
		resetGuards();
		if (requireFullscreen) await exitFullscreen();
		session = undefined;
		trainingStore.clear();
		if (errorMessage) ElMessage.error(errorMessage);
	};

	const exitTraining = () => router.push('/xinyi/client/today');

	onBeforeUnmount(() => {
		options.onCleanup?.();
		resetGuards();
		if (requireFullscreen) void exitFullscreen();
	});

	return {
		router,
		route,
		trainingStore,
		quality,
		getSession: () => session,
		resetGuards,
		beginSession,
		finishAndSync,
		abortSession,
		exitTraining,
	};
}

/** 将会话级质控标记统一写回单试次记录（倒背数字、空间广度等单试次任务共用）。 */
export function applySessionQualityToTrial(trial: XyTrial, quality: QualityState) {
	const focusLost = quality.focusLostCount > 0;
	const visibilityHidden = quality.visibilityHiddenCount > 0;
	const fullscreenExit = quality.fullscreenExitCount > 0;
	const longFrame = quality.longFrameCount > 0;
	const invalidParts = [
		focusLost ? 'focus_lost' : '',
		visibilityHidden ? 'visibility_hidden' : '',
		fullscreenExit ? 'fullscreen_exit' : '',
		longFrame ? 'long_frame' : '',
	].filter(Boolean);
	trial.isFocusLost = focusLost;
	trial.isVisibilityHidden = visibilityHidden;
	trial.isFullscreenExit = fullscreenExit;
	trial.isLongFrame = longFrame;
	trial.isValidTrial = invalidParts.length === 0;
	trial.invalidReason = invalidParts.length ? invalidParts.join(',') : undefined;
}
