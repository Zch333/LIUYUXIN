<template>
	<TrainingShell title="数字倒背" @exit="exitTraining">
		<InstructionPanel
			v-if="!started"
			title="数字倒背"
			intro="请记住听到和看到的数字串，并在数字消失后倒序输入。"
			:steps="['点击开始后会播放并显示一串数字。', '数字显示结束后自动隐藏。', '隐藏后在输入框中按倒序输入刚才看到的数字。', '输入完成后点击提交，页面会记录本次尝试结果。']"
			:notices="['请不要截图或记录在纸上。', '如果没有看清，也请按记住的内容尝试作答。', '训练期间请尽量保持全屏与页面焦点。']"
			practice-text="练习模式"
			@start="startMode(false)"
			@practice="startMode(true)"
		/>
		<div v-else class="digit-task">
			<div class="digits">{{ visible ? displayText : '请倒序输入' }}</div>
			<el-input v-model="answer" :disabled="visible" placeholder="数字隐藏后输入倒序结果" />
			<el-button type="primary" :loading="submitting" :disabled="visible || !answer" @click="check">提交</el-button>
		</div>
	</TrainingShell>
</template>

<script lang="ts" setup name="xinyiTrainingDigitBackward">
import { computed, ref } from 'vue';
import { ElMessage } from 'element-plus';
import TrainingShell from '/@/training-engine/components/TrainingShell.vue';
import InstructionPanel from '/@/training-engine/components/InstructionPanel.vue';
import { buildDigitSequence, isBackwardCorrect } from '/@/training-engine/tasks/digit-backward';
import { now, waitUntilFrame } from '/@/training-engine/core/clock';
import { snapshotQuality } from '/@/training-engine/core/quality-control';
import { createAudioEngine, type AudioEngine } from '/@/training-engine/runtime/audio';
import { exitFullscreen } from '/@/training-engine/runtime/fullscreen';
import { createManualTrial, readNumberParam, trainingSeed } from '/@/training-engine/runtime/session';
import { applySessionQualityToTrial, useTrainingLifecycle } from '/@/training-engine/runtime/useTrainingLifecycle';

const sequence = ref<number[]>([]);
const highlightIndex = ref(-1);
const started = ref(false);
const visible = ref(false);
const answer = ref('');
const submitting = ref(false);
let showTime = 0;
let responseStartTime = 0;
let playbackVersion = 0;
let audioEngine: AudioEngine | undefined;
let audioMode = 'tts';
let outputLatencyMs = 0;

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

const { quality, getSession, resetGuards, beginSession, finishAndSync, abortSession, exitTraining } = useTrainingLifecycle({
	taskType: 4,
	onCleanup: abortPlayback,
});

const displayText = computed(() =>
	audioMode === 'visual' && highlightIndex.value >= 0
		? String(sequence.value[highlightIndex.value] ?? '')
		: sequence.value.join(' ')
);

const playDigitSequence = async (digits: number[], version: number) => {
	if (!audioEngine) return;
	for (let i = 0; i < digits.length; i++) {
		if (version !== playbackVersion) break;
		if (audioMode === 'visual') highlightIndex.value = i;
		await audioEngine.playDigit(digits[i]!);
		if (version === playbackVersion && i < digits.length - 1) await waitUntilFrame(now() + 120);
	}
};

const startMode = async (practice: boolean) => {
	try {
		const { session, params } = await beginSession(practice);
		const recommendedLen = session?.recommendedDifficulty?.level;
		const sequenceLength =
			recommendedLen && recommendedLen >= 2 && recommendedLen <= 7
				? recommendedLen
				: readNumberParam(params, ['sequenceLength', 'digitLength'], 5);
		const displayMs = practice
			? Math.min(readNumberParam(params, ['displayMs', 'stimulusMs'], 2500), 1800)
			: readNumberParam(params, ['displayMs', 'stimulusMs'], 2500);
		const seed = trainingSeed(session, params, practice ? 'digit-backward:practice' : 'digit-backward');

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
		await waitUntilFrame(audioMode !== 'visual' ? showTime + displayMs : now() + 400);
		if (version !== playbackVersion) return;
		visible.value = false;
		highlightIndex.value = -1;
		responseStartTime = now();
	} catch {
		started.value = false;
		await abortSession('训练启动失败，请返回今日任务后重试');
	}
};

const check = async () => {
	if (submitting.value || visible.value) return;
	playbackVersion++;
	disposeAudio();
	window.speechSynthesis?.cancel();

	submitting.value = true;
	const responseTime = now();
	const isCorrect = isBackwardCorrect(sequence.value, answer.value);
	const trial = createManualTrial({
		taskId: getSession()?.taskId,
		trialType: 'digit_backward',
		difficultyLevel: `${sequence.value.length}-digit`,
		stimulusType: 'digit_sequence',
		stimulusContent: sequence.value.join(''),
		stimulusPayloadJson: JSON.stringify({ sequence: sequence.value, answer: answer.value, audioMode, outputLatencyMs }),
		scheduledShowTime: showTime,
		actualShowTime: showTime,
		responseTime,
		reactionTimeMs: responseTime - (responseStartTime || responseTime),
		keyPressed: answer.value,
		isCorrect,
	});
	applySessionQualityToTrial(trial, quality);

	try {
		await finishAndSync([trial], {
			...snapshotQuality(quality),
			sequenceLength: sequence.value.length,
			audioMode,
			outputLatencyMs,
		});
	} catch {
		ElMessage.error('训练数据提交失败，请稍后重试');
		return;
	} finally {
		submitting.value = false;
		resetGuards();
		await exitFullscreen();
	}
	ElMessage.success(isCorrect ? '倒序正确' : '已记录本次尝试');
	exitTraining();
};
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
