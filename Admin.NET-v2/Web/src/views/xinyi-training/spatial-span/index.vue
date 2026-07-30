<template>
	<TrainingShell title="空间导航" @exit="router.push('/xinyi/client/today')">
		<InstructionPanel
			v-if="!isReady"
			title="空间路径复现"
			intro="请先观看系统点亮的格子顺序，再按相同顺序点击九宫格。"
			:steps="['点击开始后进入九宫格训练界面。', '先点击播放路径，系统会依次点亮需要记住的位置。', '路径播放结束后，按刚才看到的顺序点击格子。', '确认顺序后点击完成，页面会记录本次尝试结果。']"
			:notices="['播放路径时先不要点击格子。', '如果点错，可点击清空选择后重新输入。', '训练期间请尽量保持全屏与页面焦点。']"
			practice-text="练习模式"
			@start="start"
			@practice="startPractice"
		/>
		<div v-else class="grid-wrap">
			<div class="grid">
				<button
					v-for="i in 9"
					:key="i"
					:class="{ active: active === i - 1, selected: answer.includes(i - 1) }"
					:aria-label="`第 ${i} 格`"
					:disabled="isPlaying || submitting"
					@click="select(i - 1)"
				>
					{{ i }}
				</button>
			</div>
			<div class="grid-actions">
				<el-button type="primary" :loading="isPlaying" :disabled="submitting" @click="play">播放路径</el-button>
				<el-button :disabled="isPlaying || submitting" @click="answer = []">清空选择</el-button>
				<el-button :loading="submitting" :disabled="isPlaying || answer.length === 0" @click="finish">完成</el-button>
			</div>
			<ResponseHint>已选择 {{ answer.length }} / {{ path.length }} 格。请按播放顺序点击。</ResponseHint>
		</div>
	</TrainingShell>
</template>

<script lang="ts" setup name="xinyiTrainingSpatialSpan">
import { onBeforeUnmount, reactive, ref } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { ElMessage } from 'element-plus';
import { useXinyiTraining } from '/@/stores/xinyiTraining';
import TrainingShell from '/@/training-engine/components/TrainingShell.vue';
import InstructionPanel from '/@/training-engine/components/InstructionPanel.vue';
import ResponseHint from '/@/training-engine/components/ResponseHint.vue';
import { buildSpatialPath } from '/@/training-engine/tasks/spatial-span';
import { now, waitUntilFrame } from '/@/training-engine/core/clock';
import { createQualityState, snapshotQuality } from '/@/training-engine/core/quality-control';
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
const path = ref<number[]>([]);
const answer = ref<number[]>([]);
const active = ref(-1);
const isReady = ref(false);
const isPlaying = ref(false);
const submitting = ref(false);
const quality = reactive(createQualityState());
let session: TrainingSessionContext | undefined;
let responseStartTime = 0;
let stimulusShowTime = 0;
let flashMs = 650;
let gapMs = 200;
let playVersion = 0;
let disposeGuards: TrainingGuardsDispose | undefined;

const routeTaskId = () => route.query.taskId ?? 0;

const resetGuards = () => {
	disposeGuards?.();
	disposeGuards = undefined;
	Object.assign(quality, createQualityState());
};

const cancelPlay = () => {
	playVersion++;
	isPlaying.value = false;
	active.value = -1;
};

const startMode = async (practice: boolean) => {
	cancelPlay();
	resetGuards();
	try {
		session = practice ? undefined : await startTrainingSession(3, routeTaskId());
		const params = parseTaskParams(session?.paramsJson);
		// 主路径：后端自适应推荐路径长度（G3）；无推荐时读任务参数
		const recommendedLen = session?.recommendedDifficulty?.level;
		const basePathLength =
			recommendedLen && recommendedLen >= 2 && recommendedLen <= 9
				? recommendedLen
				: readNumberParam(params, ['pathLength', 'sequenceLength'], 4);
		const pathLength = practice ? Math.min(basePathLength, 3) : basePathLength;
		flashMs = practice ? 520 : readNumberParam(params, ['flashMs', 'stimulusMs'], 650);
		gapMs = readNumberParam(params, ['gapMs', 'isiMs'], 200);
		const seed = trainingSeed(session, params, practice ? 'spatial-span:practice' : 'spatial-span');
		if (session?.sessionId) trainingStore.start(session.sessionId);
		else trainingStore.clear();

		await enterFullscreen();
		disposeGuards = attachTrainingGuards(quality);
		path.value = buildSpatialPath(pathLength, seed);
		answer.value = [];
		responseStartTime = 0;
		stimulusShowTime = 0;
		isReady.value = true;
	} catch {
		cancelPlay();
		resetGuards();
		await exitFullscreen();
		session = undefined;
		isReady.value = false;
		trainingStore.clear();
		ElMessage.error('训练启动失败，请返回今日任务后重试');
	}
};

const start = () => startMode(false);
const startPractice = () => startMode(true);

const play = async () => {
	if (isPlaying.value || submitting.value) return;
	const version = ++playVersion;
	answer.value = [];
	isPlaying.value = true;
	stimulusShowTime = now();
	try {
		for (const cell of path.value) {
			if (version !== playVersion) return;
			active.value = cell;
			await waitUntilFrame(now() + flashMs);
			if (version !== playVersion) return;
			active.value = -1;
			await waitUntilFrame(now() + gapMs);
		}
		if (version === playVersion) {
			responseStartTime = now();
		}
	} finally {
		if (version === playVersion) {
			isPlaying.value = false;
			active.value = -1;
		}
	}
};

const select = (cell: number) => {
	if (isPlaying.value || submitting.value) return;
	if (!responseStartTime) responseStartTime = now();
	if (answer.value.length < path.value.length) answer.value.push(cell);
};

const finish = async () => {
	if (submitting.value || isPlaying.value || answer.value.length === 0) return;
	cancelPlay();
	submitting.value = true;
	const responseTime = now();
	const isCorrect = answer.value.join(',') === path.value.join(',');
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
		trialType: 'sequence_recall',
		difficultyLevel: `${path.value.length}-cell`,
		stimulusType: 'grid_path',
		stimulusContent: path.value.join(','),
		stimulusPayloadJson: JSON.stringify({ path: path.value, answer: answer.value }),
		scheduledShowTime: stimulusShowTime || responseStartTime,
		actualShowTime: stimulusShowTime || responseStartTime,
		responseTime,
		reactionTimeMs: responseTime - (responseStartTime || responseTime),
		keyPressed: answer.value.join(','),
		isCorrect,
		isValidTrial: invalidParts.length === 0,
		invalidReason: invalidParts.length ? invalidParts.join(',') : undefined,
	});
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
				pathLength: path.value.length,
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
	ElMessage.success(isCorrect ? '复现正确' : '已记录本次尝试');
	router.push('/xinyi/client/today');
};

onBeforeUnmount(() => {
	cancelPlay();
	resetGuards();
	void exitFullscreen();
});
</script>

<style scoped>
.grid-wrap {
	display: flex;
	flex-direction: column;
	gap: 16px;
	align-items: center;
}
.grid {
	display: grid;
	grid-template-columns: repeat(3, 90px);
	gap: 8px;
}
.grid-actions {
	display: flex;
	flex-wrap: wrap;
	justify-content: center;
	gap: 10px;
}
.grid button {
	height: 90px;
	border: 1px solid #64748b;
	background: #111827;
	color: #fff;
}
.grid button.active,
.grid button.selected {
	background: #2da44e;
}
</style>
