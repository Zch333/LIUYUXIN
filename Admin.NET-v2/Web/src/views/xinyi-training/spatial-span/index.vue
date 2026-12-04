<template>
	<TrainingShell title="空间导航" @exit="exitTraining">
		<InstructionPanel
			v-if="!isReady"
			title="空间路径复现"
			intro="请先观看系统点亮的格子顺序，再按相同顺序点击九宫格。"
			:steps="['点击开始后进入九宫格训练界面。', '先点击播放路径，系统会依次点亮需要记住的位置。', '路径播放结束后，按刚才看到的顺序点击格子。', '确认顺序后点击完成，页面会记录本次尝试结果。']"
			:notices="['播放路径时先不要点击格子。', '如果点错，可点击清空选择后重新输入。', '训练期间请尽量保持全屏与页面焦点。']"
			practice-text="练习模式"
			@start="startMode(false)"
			@practice="startMode(true)"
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
import { ref } from 'vue';
import { ElMessage } from 'element-plus';
import TrainingShell from '/@/training-engine/components/TrainingShell.vue';
import InstructionPanel from '/@/training-engine/components/InstructionPanel.vue';
import ResponseHint from '/@/training-engine/components/ResponseHint.vue';
import { buildSpatialPath } from '/@/training-engine/tasks/spatial-span';
import { now, waitUntilFrame } from '/@/training-engine/core/clock';
import { snapshotQuality } from '/@/training-engine/core/quality-control';
import { exitFullscreen } from '/@/training-engine/runtime/fullscreen';
import { createManualTrial, readNumberParam, trainingSeed } from '/@/training-engine/runtime/session';
import { applySessionQualityToTrial, useTrainingLifecycle } from '/@/training-engine/runtime/useTrainingLifecycle';

const path = ref<number[]>([]);
const answer = ref<number[]>([]);
const active = ref(-1);
const isReady = ref(false);
const isPlaying = ref(false);
const submitting = ref(false);
let responseStartTime = 0;
let stimulusShowTime = 0;
let flashMs = 650;
let gapMs = 200;
let playVersion = 0;

const cancelPlay = () => {
	playVersion++;
	isPlaying.value = false;
	active.value = -1;
};

const { quality, getSession, resetGuards, beginSession, finishAndSync, abortSession, exitTraining } = useTrainingLifecycle({
	taskType: 3,
	onCleanup: cancelPlay,
});

const startMode = async (practice: boolean) => {
	try {
		const { session, params } = await beginSession(practice);
		const recommendedLen = session?.recommendedDifficulty?.level;
		const basePathLength =
			recommendedLen && recommendedLen >= 2 && recommendedLen <= 9
				? recommendedLen
				: readNumberParam(params, ['pathLength', 'sequenceLength'], 4);
		const pathLength = practice ? Math.min(basePathLength, 3) : basePathLength;
		flashMs = practice ? 520 : readNumberParam(params, ['flashMs', 'stimulusMs'], 650);
		gapMs = readNumberParam(params, ['gapMs', 'isiMs'], 200);
		const seed = trainingSeed(session, params, practice ? 'spatial-span:practice' : 'spatial-span');

		path.value = buildSpatialPath(pathLength, seed);
		answer.value = [];
		responseStartTime = 0;
		stimulusShowTime = 0;
		isReady.value = true;
	} catch {
		isReady.value = false;
		await abortSession('训练启动失败，请返回今日任务后重试');
	}
};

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
		if (version === playVersion) responseStartTime = now();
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
	const trial = createManualTrial({
		taskId: getSession()?.taskId,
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
	});
	applySessionQualityToTrial(trial, quality);

	try {
		await finishAndSync([trial], { ...snapshotQuality(quality), pathLength: path.value.length });
	} catch {
		ElMessage.error('训练数据提交失败，请稍后重试');
		return;
	} finally {
		submitting.value = false;
		resetGuards();
		await exitFullscreen();
	}
	ElMessage.success(isCorrect ? '复现正确' : '已记录本次尝试');
	exitTraining();
};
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
