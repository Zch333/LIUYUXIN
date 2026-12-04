<template>
	<TrainingShell title="注意偏向训练：点探测" @exit="exitTraining">
		<InstructionPanel
			v-if="stage === 'intro'"
			title="点探测规则"
			intro="屏幕左右会同时出现两个词，随后一个圆点探针会出现在某一侧。请尽快判断探针在左还是在右。"
			:steps="[
				'点击开始后进入全屏倒计时。',
				'先看注视点，再出现词对，随后出现圆点。',
				'探针在左侧按 F，右侧按 J。',
				`完成 ${taskConfig.totalTrials} 个 Trial 后返回结果页。`,
			]"
			:keys="[
				{ key: 'F', label: '探针在左侧' },
				{ key: 'J', label: '探针在右侧' },
			]"
			:notices="['结果仅用于训练反馈和研究观察，不构成医学诊断。', '请使用物理键盘 F/J 作答。']"
			practice-text="练习模式"
			@start="startMode(false)"
			@practice="startMode(true)"
		/>
		<Countdown v-else-if="stage === 'countdown'" @done="run" />
		<div v-else-if="stage === 'running'" class="training-stage">
			<div v-if="phase === 'fix'" class="dot-probe__fix">+</div>
			<div v-else-if="phase === 'pair'" class="dot-probe__pair">
				<span class="dot-probe__word">{{ leftWord }}</span>
				<span class="dot-probe__word">{{ rightWord }}</span>
			</div>
			<div v-else class="dot-probe__probe-row">
				<span class="dot-probe__slot">{{ probeSide === 'left' ? '●' : '' }}</span>
				<span class="dot-probe__slot">{{ probeSide === 'right' ? '●' : '' }}</span>
			</div>
			<ResponseHint>F = 左，J = 右</ResponseHint>
		</div>
		<FeedbackPanel v-else :total="summary.totalTrialsCount" :correct="summary.correctTrialsCount" :average-reaction-time="summary.averageReactionTime" @done="exitTraining" />
	</TrainingShell>
</template>

<script lang="ts" setup name="xinyiTrainingDotProbe">
import { reactive, ref } from 'vue';
import TrainingShell from '/@/training-engine/components/TrainingShell.vue';
import InstructionPanel from '/@/training-engine/components/InstructionPanel.vue';
import Countdown from '/@/training-engine/components/Countdown.vue';
import ResponseHint from '/@/training-engine/components/ResponseHint.vue';
import FeedbackPanel from '/@/training-engine/components/FeedbackPanel.vue';
import { buildDotProbeTrials } from '/@/training-engine/tasks/dot-probe';
import { TrialPool } from '/@/training-engine/core/object-pool';
import { delayMs } from '/@/training-engine/core/clock';
import { runKeyTrial } from '/@/training-engine/core/trial-runner';
import { summarizeTrials } from '/@/training-engine/core/scoring';
import { readNumberParam, trainingSeed, type TrainingSessionContext } from '/@/training-engine/runtime/session';
import { useTrainingLifecycle } from '/@/training-engine/runtime/useTrainingLifecycle';

const { quality, beginSession, finishAndSync, abortSession, exitTraining } = useTrainingLifecycle({ taskType: 7 });
const stage = ref<'intro' | 'countdown' | 'running' | 'feedback'>('intro');
const phase = ref<'fix' | 'pair' | 'probe'>('fix');
const leftWord = ref('');
const rightWord = ref('');
const probeSide = ref<'left' | 'right'>('left');
const summary = reactive({ totalTrialsCount: 0, correctTrialsCount: 0, averageReactionTime: 0 });
const taskConfig = reactive({ totalTrials: 32, congruentRatio: 0.2, fixationMs: 500, pairMs: 500, responseWindowMs: 1600, isiMs: 400 });
let currentTaskId: TrainingSessionContext['taskId'] | 0 = 0;
let currentSeed = '';

const startMode = async (practice: boolean) => {
	try {
		const { session, params } = await beginSession(practice);
		currentTaskId = session?.taskId ?? 0;
		taskConfig.totalTrials = readNumberParam(params, ['totalTrials', 'total', 'trialCount'], 32);
		const ratio = Number(params.congruentRatio);
		taskConfig.congruentRatio = Number.isFinite(ratio) ? Math.min(1, Math.max(0, ratio)) : 0.2;
		taskConfig.fixationMs = readNumberParam(params, ['fixationMs'], 500);
		taskConfig.pairMs = readNumberParam(params, ['pairMs', 'stimulusMs'], 500);
		taskConfig.responseWindowMs = readNumberParam(params, ['responseWindowMs'], 1600);
		taskConfig.isiMs = readNumberParam(params, ['isiMs'], 400);
		if (practice) taskConfig.totalTrials = Math.min(taskConfig.totalTrials, 8);
		currentSeed = trainingSeed(session, params, practice ? 'dot-probe:practice' : 'dot-probe');
		stage.value = 'countdown';
	} catch {
		stage.value = 'intro';
		await abortSession('训练启动失败，请稍后重试');
	}
};

const run = async () => {
	try {
		stage.value = 'running';
		const items = buildDotProbeTrials(taskConfig.totalTrials, taskConfig.congruentRatio, currentSeed);
		const pool = new TrialPool(items.length);
		for (const [index, item] of items.entries()) {
			leftWord.value = item.threatSide === 'left' ? item.threatWord : item.neutralWord;
			rightWord.value = item.threatSide === 'right' ? item.threatWord : item.neutralWord;
			probeSide.value = item.probeSide;
			phase.value = 'fix';
			await delayMs(taskConfig.fixationMs);
			phase.value = 'pair';
			await delayMs(taskConfig.pairMs);
			phase.value = 'probe';

			await runKeyTrial({
				taskId: currentTaskId,
				trialIndex: index + 1,
				trialType: item.congruent ? 'congruent' : 'incongruent',
				difficultyLevel: `cr=${taskConfig.congruentRatio}`,
				stimulusType: 'dot_probe',
				stimulusContent: `${item.threatWord}|${item.neutralWord}|probe=${item.probeSide}`,
				stimulusPayloadJson: JSON.stringify(item),
				correctCode: item.correctCode,
				validCodes: ['KeyF', 'KeyJ'],
				stimulusDurationMs: 0,
				responseWindowMs: taskConfig.responseWindowMs,
				isiMs: taskConfig.isiMs,
				show: () => (phase.value = 'probe'),
				clear: () => {
					phase.value = 'fix';
					leftWord.value = '';
					rightWord.value = '';
				},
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
	gap: 28px;
	min-height: 220px;
}
.dot-probe__fix {
	font-size: 48px;
	font-weight: 600;
}
.dot-probe__pair,
.dot-probe__probe-row {
	display: flex;
	gap: 120px;
	min-width: 420px;
	justify-content: space-between;
}
.dot-probe__word,
.dot-probe__slot {
	width: 140px;
	text-align: center;
	font-size: 40px;
	font-weight: 700;
	min-height: 56px;
}
</style>
