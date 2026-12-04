<template>
	<TrainingShell title="注意力打卡：情绪 Stroop" @exit="exitTraining">
		<InstructionPanel
			v-if="stage === 'intro'"
			title="颜色判断"
			intro="请忽略词语含义，只判断文字显示出来的颜色。"
			:steps="[
				'点击开始后进入全屏倒计时。',
				'屏幕中央会出现带颜色的词语，请只看颜色，不按词义作答。',
				'每个词语出现后尽快按 D/F/J/K；超时会被记录为一次未响应。',
				`完成 ${taskConfig.totalTrials} 个 Trial 后显示正确数和平均反应时。`,
			]"
			:keys="[
				{ key: 'D', label: '红色' },
				{ key: 'F', label: '蓝色' },
				{ key: 'J', label: '绿色' },
				{ key: 'K', label: '黄色' },
			]"
			:notices="['请使用物理键盘 D/F/J/K 作答。', '结果只用于训练反馈和自我观察，不构成诊断。']"
			practice-text="练习模式"
			@start="startMode(false)"
			@practice="startMode(true)"
		/>
		<Countdown v-else-if="stage === 'countdown'" @done="run" />
		<div v-else-if="stage === 'running'" class="training-stage">
			<StimulusStage :content="stimulus.word" :color="stimulus.color" />
			<ResponseHint>D红 F蓝 J绿 K黄</ResponseHint>
		</div>
		<FeedbackPanel v-else :total="summary.totalTrialsCount" :correct="summary.correctTrialsCount" :average-reaction-time="summary.averageReactionTime" @done="exitTraining" />
	</TrainingShell>
</template>

<script lang="ts" setup name="xinyiTrainingStroop">
import { reactive, ref } from 'vue';
import { clientApi, type XinyiRecord } from '/@/api/xinyi';
import TrainingShell from '/@/training-engine/components/TrainingShell.vue';
import InstructionPanel from '/@/training-engine/components/InstructionPanel.vue';
import Countdown from '/@/training-engine/components/Countdown.vue';
import StimulusStage from '/@/training-engine/components/StimulusStage.vue';
import ResponseHint from '/@/training-engine/components/ResponseHint.vue';
import FeedbackPanel from '/@/training-engine/components/FeedbackPanel.vue';
import { buildStroopTrials } from '/@/training-engine/tasks/emotional-stroop';
import { TrialPool } from '/@/training-engine/core/object-pool';
import { runKeyTrial } from '/@/training-engine/core/trial-runner';
import { summarizeTrials } from '/@/training-engine/core/scoring';
import { readNumberParam, trainingSeed, type TrainingSessionContext } from '/@/training-engine/runtime/session';
import { useTrainingLifecycle } from '/@/training-engine/runtime/useTrainingLifecycle';

const { quality, beginSession, finishAndSync, abortSession, exitTraining } = useTrainingLifecycle({ taskType: 2 });
const stage = ref<'intro' | 'countdown' | 'running' | 'feedback'>('intro');
const stimulus = reactive({ word: '', color: '#fff' });
const summary = reactive({ totalTrialsCount: 0, correctTrialsCount: 0, averageReactionTime: 0 });
const defaultConfig = { totalTrials: 20, stimulusMs: 500, responseWindowMs: 1600, isiMs: 500 };
const taskConfig = reactive({ ...defaultConfig });
let currentTaskId: TrainingSessionContext['taskId'] | 0 = 0;
let currentSeed = '';
let neutralOnly = false;

const shouldUseNeutralOnly = async () => {
	const me = (await clientApi.me()) as XinyiRecord;
	const riskLevel = Number(((me.participant ?? {}) as XinyiRecord).riskLevel ?? 0);
	return Number.isFinite(riskLevel) && riskLevel >= 1;
};

const startMode = async (practice: boolean) => {
	try {
		const { session, params } = await beginSession(practice);
		currentTaskId = session?.taskId ?? 0;
		Object.assign(taskConfig, defaultConfig);
		taskConfig.totalTrials = readNumberParam(params, ['totalTrials', 'trialCount'], taskConfig.totalTrials);
		taskConfig.stimulusMs = readNumberParam(params, ['stimulusMs', 'stimulusDurationMs'], taskConfig.stimulusMs);
		taskConfig.responseWindowMs = readNumberParam(params, ['responseWindowMs'], taskConfig.responseWindowMs);
		taskConfig.isiMs = readNumberParam(params, ['isiMs'], taskConfig.isiMs);
		if (practice) taskConfig.totalTrials = Math.min(taskConfig.totalTrials, 8);
		neutralOnly = practice ? false : await shouldUseNeutralOnly();
		if (session?.recommendedDifficulty?.useNeutralStroop) neutralOnly = true;
		currentSeed = trainingSeed(session, params, practice ? 'stroop:practice' : 'stroop');
		stage.value = 'countdown';
	} catch {
		stage.value = 'intro';
		await abortSession('训练启动失败，请稍后重试');
	}
};

const run = async () => {
	try {
		stage.value = 'running';
		const items = buildStroopTrials(taskConfig.totalTrials, neutralOnly, currentSeed);
		const pool = new TrialPool(items.length);
		for (const [index, item] of items.entries()) {
			await runKeyTrial({
				taskId: currentTaskId,
				trialIndex: index + 1,
				trialType: item.stimulusType,
				difficultyLevel: 'color',
				stimulusType: item.stimulusType,
				stimulusContent: item.word,
				stimulusPayloadJson: JSON.stringify({ word: item.word, color: item.color.name }),
				correctCode: item.correctCode,
				validCodes: ['KeyD', 'KeyF', 'KeyJ', 'KeyK'],
				stimulusDurationMs: taskConfig.stimulusMs,
				responseWindowMs: taskConfig.responseWindowMs,
				isiMs: taskConfig.isiMs,
				show: () => Object.assign(stimulus, { word: item.word, color: item.color.css }),
				clear: () => Object.assign(stimulus, { word: '', color: '#fff' }),
				quality,
				target: pool.next(),
			});
		}
		const trials = pool.snapshot();
		Object.assign(summary, summarizeTrials(trials));
		await finishAndSync(trials, { ...quality });
		stage.value = 'feedback';
	} catch {
		stage.value = 'intro';
		await abortSession('训练过程异常，请返回今日任务后重试');
	}
};
</script>

<style scoped>
.training-stage {
	display: flex;
	flex-direction: column;
	align-items: center;
	gap: 22px;
}
</style>
