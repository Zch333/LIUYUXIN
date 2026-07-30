<template>
	<TrainingShell title="记忆刷新星球：N-back" @exit="router.push('/xinyi/client/today')">
		<InstructionPanel
			v-if="stage === 'intro'"
			title="N-back 规则"
			:intro="`请判断当前字母是否和前 ${taskConfig.nValue} 个字母相同。系统会记录反应时和训练质量事件。`"
			:steps="[
				'点击开始后进入全屏，倒计时结束才会出现字母。',
				'每次只看屏幕中央当前字母，不需要回看或记录全部序列。',
				'看到字母后尽快按键；不确定时也请按最符合直觉的答案。',
				`完成 ${taskConfig.totalTrials} 个 Trial 后返回结果页，结果仅用于训练反馈。`,
			]"
			:keys="[
				{ key: 'J', label: `与前 ${taskConfig.nValue} 个字母相同` },
				{ key: 'K', label: `与前 ${taskConfig.nValue} 个字母不同` },
			]"
			:notices="['训练期间请保持当前页面和全屏状态。', 'SuperAdmin 演示时可跑通页面，但没有被试档案时训练数据不会保存。']"
			practice-text="练习模式"
			@start="start"
			@practice="startPractice"
		/>
		<Countdown v-else-if="stage === 'countdown'" @done="run" />
		<div v-else-if="stage === 'running'" class="training-stage">
			<StimulusStage :content="stimulus" />
			<ResponseHint>J = 匹配，K = 不匹配</ResponseHint>
		</div>
		<FeedbackPanel v-else :total="summary.totalTrialsCount" :correct="summary.correctTrialsCount" :average-reaction-time="summary.averageReactionTime" @done="router.push('/xinyi/client/today')" />
	</TrainingShell>
</template>

<script lang="ts" setup name="xinyiTrainingNback">
import { onBeforeUnmount, reactive, ref } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { ElMessage } from 'element-plus';
import { useXinyiTraining } from '/@/stores/xinyiTraining';
import TrainingShell from '/@/training-engine/components/TrainingShell.vue';
import InstructionPanel from '/@/training-engine/components/InstructionPanel.vue';
import Countdown from '/@/training-engine/components/Countdown.vue';
import StimulusStage from '/@/training-engine/components/StimulusStage.vue';
import ResponseHint from '/@/training-engine/components/ResponseHint.vue';
import FeedbackPanel from '/@/training-engine/components/FeedbackPanel.vue';
import { buildNBackTrials } from '/@/training-engine/tasks/nback';
import { createQualityState } from '/@/training-engine/core/quality-control';
import { TrialPool } from '/@/training-engine/core/object-pool';
import { runKeyTrial } from '/@/training-engine/core/trial-runner';
import { summarizeTrials } from '/@/training-engine/core/scoring';
import { enterFullscreen, exitFullscreen } from '/@/training-engine/runtime/fullscreen';
import { attachTrainingGuards, type TrainingGuardsDispose } from '/@/training-engine/runtime/training-guards';
import { finishTrainingSession, parseTaskParams, readNumberParam, startTrainingSession, trainingSeed, type TrainingSessionContext } from '/@/training-engine/runtime/session';

const router = useRouter();
const route = useRoute();
const trainingStore = useXinyiTraining();
const stage = ref<'intro' | 'countdown' | 'running' | 'feedback'>('intro');
const stimulus = ref('');
const quality = reactive(createQualityState());
const summary = reactive({ totalTrialsCount: 0, correctTrialsCount: 0, averageReactionTime: 0 });
const taskConfig = reactive({ nValue: 2, totalTrials: 20, stimulusMs: 450, responseWindowMs: 1400, isiMs: 500 });
let session: TrainingSessionContext | undefined;
let currentTaskId: TrainingSessionContext['taskId'] | 0 = 0;
let currentSeed = '';
let disposeGuards: TrainingGuardsDispose | undefined;
const isPractice = ref(false);

const defaultConfig = { nValue: 2, totalTrials: 20, stimulusMs: 450, responseWindowMs: 1400, isiMs: 500 };
const routeTaskId = () => route.query.taskId ?? 0;

const resetGuards = () => {
	disposeGuards?.();
	disposeGuards = undefined;
	Object.assign(quality, createQualityState());
};

const startMode = async (practice: boolean) => {
	isPractice.value = practice;
	resetGuards();
	try {
		session = practice ? undefined : await startTrainingSession(1, routeTaskId());
		currentTaskId = session?.taskId ?? 0;
		Object.assign(taskConfig, defaultConfig);
		const params = parseTaskParams(session?.paramsJson);
		applyTaskConfig(session?.paramsJson);
		// 主路径：消费后端自适应推荐（G3）；无推荐时保留任务配置默认
		const recLevel = session?.recommendedDifficulty?.level;
		if (recLevel && recLevel >= 1 && recLevel <= 3) taskConfig.nValue = recLevel;
		if (practice) taskConfig.totalTrials = Math.min(taskConfig.totalTrials, 6);
		currentSeed = trainingSeed(session, params, practice ? 'nback:practice' : 'nback');
		if (session?.sessionId) trainingStore.start(session.sessionId);
		else trainingStore.clear();
		await enterFullscreen();
		disposeGuards = attachTrainingGuards(quality);
		stage.value = 'countdown';
	} catch {
		resetGuards();
		await exitFullscreen();
		stage.value = 'intro';
		ElMessage.error('训练启动失败，请稍后重试');
	}
};

const start = () => startMode(false);
const startPractice = () => startMode(true);

const applyTaskConfig = (paramsJson?: string) => {
	const params = parseTaskParams(paramsJson);
	taskConfig.nValue = readNumberParam(params, ['nValue', 'n', 'level'], taskConfig.nValue);
	taskConfig.totalTrials = readNumberParam(params, ['totalTrials', 'trialCount'], taskConfig.totalTrials);
	taskConfig.stimulusMs = readNumberParam(params, ['stimulusMs', 'stimulusDurationMs'], taskConfig.stimulusMs);
	taskConfig.responseWindowMs = readNumberParam(params, ['responseWindowMs'], taskConfig.responseWindowMs);
	taskConfig.isiMs = readNumberParam(params, ['isiMs'], taskConfig.isiMs);
};

const run = async () => {
	try {
		stage.value = 'running';
		const items = buildNBackTrials(taskConfig.nValue, taskConfig.totalTrials, currentSeed);
		// 对象池：Trial 循环内零 new；结束后一次性 snapshot 写 store / 上报
		const pool = new TrialPool(items.length);
		for (const [index, item] of items.entries()) {
			await runKeyTrial({
				taskId: currentTaskId,
				trialIndex: index + 1,
				trialType: item.isMatch ? 'match' : 'non_match',
				difficultyLevel: `${taskConfig.nValue}-back`,
				stimulusType: 'letter',
				stimulusContent: item.content,
				stimulusPayloadJson: JSON.stringify(item),
				correctCode: item.correctCode,
				validCodes: ['KeyJ', 'KeyK'],
				stimulusDurationMs: taskConfig.stimulusMs,
				responseWindowMs: taskConfig.responseWindowMs,
				isiMs: taskConfig.isiMs,
				show: () => (stimulus.value = item.content),
				clear: () => (stimulus.value = ''),
				quality,
				target: pool.next(),
			});
		}
		const trials = pool.snapshot();
		Object.assign(summary, summarizeTrials(trials));
		trainingStore.setTrials(trials);
		trainingStore.addQualityEvent({ ...quality });
		if (session?.sessionId) {
			const uploaded = await finishTrainingSession(session, trials, { ...quality });
			if (!uploaded) ElMessage.warning('训练数据已暂存，将在网络恢复后重试同步');
		}
		stage.value = 'feedback';
	} catch {
		resetGuards();
		await exitFullscreen();
		stage.value = 'intro';
		ElMessage.error('训练过程异常，请返回今日任务后重试');
	} finally {
		// 反馈页仍可展示质控，延迟到离开页再 dispose
	}
};

onBeforeUnmount(() => {
	resetGuards();
	void exitFullscreen();
});
</script>

<style scoped>
.training-stage {
	display: flex;
	flex-direction: column;
	align-items: center;
	gap: 22px;
}
</style>
