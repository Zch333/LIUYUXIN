<template>
	<TrainingShell title="数字倒背" @exit="router.push('/xinyi/client/today')">
		<InstructionPanel
			v-if="!started"
			title="数字倒背"
			intro="请记住听到和看到的数字串，并在数字消失后倒序输入。"
			:steps="['点击开始后会播放并显示一串数字。', '数字显示结束后自动隐藏。', '隐藏后在输入框中按倒序输入刚才看到的数字。', '输入完成后点击提交，页面会记录本次尝试结果。']"
			:notices="['请不要截图或记录在纸上。', '如果没有看清，也请按记住的内容尝试作答。', '训练期间请尽量保持全屏与页面焦点。']"
			practice-text="练习模式"
			@start="start"
			@practice="startPractice"
		/>
		<div v-else class="digit-task">
			<div class="digits">{{ visible ? displayText : '请倒序输入' }}</div>
			<el-input v-model="answer" :disabled="visible" placeholder="数字隐藏后输入倒序结果" />
			<el-button type="primary" :loading="submitting" :disabled="visible || !answer" @click="check">提交</el-button>
		</div>
	</TrainingShell>
</template>

<script lang="ts" setup name="xinyiTrainingDigitBackward">
import { computed, onBeforeUnmount, reactive, ref } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { ElMessage } from 'element-plus';
import { useXinyiTraining } from '/@/stores/xinyiTraining';
import TrainingShell from '/@/training-engine/components/TrainingShell.vue';
import InstructionPanel from '/@/training-engine/components/InstructionPanel.vue';
import { buildDigitSequence, isBackwardCorrect } from '/@/training-engine/tasks/digit-backward';
import { now, waitUntilFrame } from '/@/training-engine/core/clock';
import { createQualityState, snapshotQuality } from '/@/training-engine/core/quality-control';
import { createAudioEngine, type AudioEngine } from '/@/training-engine/runtime/audio';
import { enterFullscreen, exitFullscreen } from '/@/training-engine/runtime/fullscreen';
import { attachTrainingGuards, type TrainingGuardsDispose } from '/@/training-engine/runtime/training-guards';
import {
	createManualTrial,
	finishTrainingSession,
	parseTaskParams,
	readNumberParam,
	startTrainingSession,
	trainingSeed,
	type TrainingSessionContext,
} from '/@/training-engine/runtime/session';

const router = useRouter();
const route = useRoute();
const trainingStore = useXinyiTraining();
const sequence = ref<number[]>([]);
const highlightIndex = ref(-1);
const started = ref(false);
const visible = ref(false);
const answer = ref('');
const submitting = ref(false);
const quality = reactive(createQualityState());
let session: TrainingSessionContext | undefined;
let showTime = 0;
let responseStartTime = 0;
let playbackVersion = 0;
let disposeGuards: TrainingGuardsDispose | undefined;
let audioEngine: AudioEngine | undefined;
let audioMode: string = 'tts';
let outputLatencyMs = 0;
const routeTaskId = () => route.query.taskId ?? 0;

/** 视觉降级时逐字高亮；否则整串显示 */
const displayText = computed(() => {
	if (audioMode === 'visual' && highlightIndex.value >= 0) {
		return String(sequence.value[highlightIndex.value] ?? '');
	}
	return sequence.value.join(' ');
});

const resetGuards = () => {
	disposeGuards?.();
	disposeGuards = undefined;
	Object.assign(quality, createQualityState());
};

const disposeAudio = () => {
	audioEngine?.dispose();
	audioEngine = undefined;
};

const abortPlayback = () => {
	playbackVersion++;
	disposeAudio();
	window.speechSynthesis?.cancel();
	highlightIndex.value = -1;
	if (visible.value) {
		visible.value = false;
		responseStartTime = now();
	}
};

const startMode = async (practice: boolean) => {
	abortPlayback();
	resetGuards();
	try {
		session = practice ? undefined : await startTrainingSession(4, routeTaskId());
		const params = parseTaskParams(session?.paramsJson);
		// 主路径：后端自适应推荐序列长度（G3）
		const recommendedLen = session?.recommendedDifficulty?.level;
		const sequenceLength =
			recommendedLen && recommendedLen >= 2 && recommendedLen <= 7
				? recommendedLen
				: readNumberParam(params, ['sequenceLength', 'digitLength'], 5);
		const displayMs = practice
			? Math.min(readNumberParam(params, ['displayMs', 'stimulusMs'], 2500), 1800)
			: readNumberParam(params, ['displayMs', 'stimulusMs'], 2500);
		const seed = trainingSeed(session, params, practice ? 'digit-backward:practice' : 'digit-backward');
		if (session?.sessionId) trainingStore.start(session.sessionId);
		else trainingStore.clear();

		await enterFullscreen();
		disposeGuards = attachTrainingGuards(quality);
		audioEngine = await createAudioEngine();
		audioMode = audioEngine.mode;
		outputLatencyMs = audioEngine.outputLatencyMs;

		sequence.value = buildDigitSequence(sequenceLength, seed);
		started.value = true;
		visible.value = true;
		answer.value = '';
		showTime = now();
		const version = ++playbackVersion;
		await playDigitSequence(sequence.value, version);
		if (version !== playbackVersion) return;
		// 整串视觉停留（buffer/tts 播完后；visual 模式已在循环中逐字展示）
		if (audioMode !== 'visual') {
			await waitUntilFrame(showTime + displayMs);
		} else {
			await waitUntilFrame(now() + 400);
		}
		if (version !== playbackVersion) return;
		visible.value = false;
		highlightIndex.value = -1;
		responseStartTime = now();
	} catch {
		abortPlayback();
		resetGuards();
		await exitFullscreen();
		session = undefined;
		started.value = false;
		trainingStore.clear();
		ElMessage.error('训练启动失败，请返回今日任务后重试');
	}
};

const start = () => startMode(false);
const startPractice = () => startMode(true);

const playDigitSequence = async (digits: number[], version: number) => {
	const engine = audioEngine;
	if (!engine) return;
	for (let i = 0; i < digits.length; i++) {
		if (version !== playbackVersion) break;
		const digit = digits[i]!;
		if (audioMode === 'visual') {
			highlightIndex.value = i;
		}
		await engine.playDigit(digit);
		// 数字间短间隔，避免 TTS/Buffer 粘连
		if (version === playbackVersion && i < digits.length - 1) {
			await waitUntilFrame(now() + 120);
		}
	}
};

const check = async () => {
	if (submitting.value || visible.value) return;
	// 提交前停止任何残留播放，不重置 quality 计数（全程会话质控）
	playbackVersion++;
	disposeAudio();
	window.speechSynthesis?.cancel();

	submitting.value = true;
	const responseTime = now();
	const isCorrect = isBackwardCorrect(sequence.value, answer.value);
	// 单试次任务：会话级质控任一触发即标记（与 nback 分 trial 差分语义不同）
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

	const trial = createManualTrial({
		taskId: session?.taskId,
		trialType: 'digit_backward',
		difficultyLevel: `${sequence.value.length}-digit`,
		stimulusType: 'digit_sequence',
		stimulusContent: sequence.value.join(''),
		stimulusPayloadJson: JSON.stringify({
			sequence: sequence.value,
			answer: answer.value,
			audioMode,
			outputLatencyMs,
		}),
		scheduledShowTime: showTime,
		actualShowTime: showTime,
		responseTime,
		reactionTimeMs: responseTime - (responseStartTime || responseTime),
		keyPressed: answer.value,
		isCorrect,
		isValidTrial: invalidParts.length === 0,
		invalidReason: invalidParts.length ? invalidParts.join(',') : undefined,
	});
	// 质控标记写回 Trial（createManualTrial 默认全 false）
	trial.isFocusLost = focusLost;
	trial.isVisibilityHidden = visibilityHidden;
	trial.isFullscreenExit = fullscreenExit;
	trial.isLongFrame = longFrame;

	trainingStore.setTrials([trial]);
	trainingStore.addQualityEvent({ ...quality });
	try {
		if (session) {
			const uploaded = await finishTrainingSession(session, [trial], {
				...snapshotQuality(quality),
				sequenceLength: sequence.value.length,
				audioMode,
				outputLatencyMs,
			});
			if (!uploaded) ElMessage.warning('训练数据已暂存，将在网络恢复后重试同步');
		}
	} catch {
		ElMessage.error('训练数据提交失败，请稍后重试');
		return;
	} finally {
		submitting.value = false;
		resetGuards();
		await exitFullscreen();
	}
	ElMessage.success(isCorrect ? '倒序正确' : '已记录本次尝试');
	router.push('/xinyi/client/today');
};

onBeforeUnmount(() => {
	abortPlayback();
	resetGuards();
	void exitFullscreen();
});
</script>

<style scoped>
.digit-task {
	width: min(420px, 96vw);
	display: flex;
	flex-direction: column;
	gap: 18px;
}
.digits {
	min-height: 80px;
	display: grid;
	place-items: center;
	font-size: 44px;
	font-weight: 700;
}
</style>
