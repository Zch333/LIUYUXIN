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
/**
 * N-back 训练任务页面（记忆刷新星球）。
 *
 * 🧠 N-back 范式简介：
 * N-back 是工作记忆训练的经典范式，要求被试判断当前刺激是否与前 N 个刺激相同。
 * N=2 时，被试需在心中维护最近 2 个刺激的序列，并判断当前刺激是否与 2 步前匹配。
 * 这持续刷新工作记忆中的信息，锻炼中央执行系统的更新功能。
 *
 * 🎯 页面流程（状态机）：
 * intro（介绍页）→ countdown（倒计时）→ running（训练中）→ feedback（结果反馈）
 *
 * 🎯 训练引擎架构：
 * - TrialPool：对象池，Trial 循环内零 new，减少 GC 压力
 * - runKeyTrial：单个 Trial 运行器（刺激呈现 → 等待按键 → 记录反应时）
 * - attachTrainingGuards：质控守卫（失焦/切屏/长帧监听）
 * - finishTrainingSession：训练结束后上报后端（含 HMAC 签名）
 *
 * 📘 Vue 3 语法：
 * - `reactive` 创建深层响应式对象（用于 quality/summary/taskConfig）
 * - `ref<'intro'|'countdown'|'running'|'feedback'>` 联合类型 ref，控制页面阶段
 * - `onBeforeUnmount` 在组件卸载前清理资源（退出全屏、dispose 守卫）
 */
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
/** 页面阶段状态：intro→countdown→running→feedback */
const stage = ref<'intro' | 'countdown' | 'running' | 'feedback'>('intro');
/** 当前呈现的刺激内容（字母） */
const stimulus = ref('');
/** 质控状态（失焦/切屏/长帧计数器，由 training-guards 监听器更新） */
const quality = reactive(createQualityState());
/** 训练结果摘要（总 Trial 数、正确数、平均反应时） */
const summary = reactive({ totalTrialsCount: 0, correctTrialsCount: 0, averageReactionTime: 0 });
/** 任务配置参数（N 值、Trial 数、刺激呈现时间、响应窗口、ISI） */
const taskConfig = reactive({ nValue: 2, totalTrials: 20, stimulusMs: 450, responseWindowMs: 1400, isiMs: 500 });
/** 训练 Session 上下文（包含 sessionId、taskId、paramsJson 等） */
let session: TrainingSessionContext | undefined;
let currentTaskId: TrainingSessionContext['taskId'] | 0 = 0;
/** 训练种子（用于 Trial 随机化，保证可复现） */
let currentSeed = '';
/** 质控守卫 dispose 函数（用于清理事件监听器） */
let disposeGuards: TrainingGuardsDispose | undefined;
/** 是否练习模式（练习模式不上报后端，Trial 数减至 6） */
const isPractice = ref(false);

/** 默认任务配置（后端未提供参数时使用） */
const defaultConfig = { nValue: 2, totalTrials: 20, stimulusMs: 450, responseWindowMs: 1400, isiMs: 500 };
/** 从路由 query 获取 taskId（用于关联后端训练任务配置） */
const routeTaskId = () => route.query.taskId ?? 0;

/** 重置质控守卫：dispose 旧监听器 + 重置计数器 */
const resetGuards = () => {
	disposeGuards?.();
	disposeGuards = undefined;
	Object.assign(quality, createQualityState());
};

/** 启动训练（正式/练习模式） */
const startMode = async (practice: boolean) => {
	isPractice.value = practice;
	resetGuards();
	try {
		// 正式模式调用后端 startTrainingSession 创建 Session；练习模式跳过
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

/** 从后端 ParamsJson 解析任务配置参数 */
const applyTaskConfig = (paramsJson?: string) => {
	const params = parseTaskParams(paramsJson);
	// 支持多种参数命名（nValue/n/level），兼容不同版本后端配置
	taskConfig.nValue = readNumberParam(params, ['nValue', 'n', 'level'], taskConfig.nValue);
	taskConfig.totalTrials = readNumberParam(params, ['totalTrials', 'trialCount'], taskConfig.totalTrials);
	taskConfig.stimulusMs = readNumberParam(params, ['stimulusMs', 'stimulusDurationMs'], taskConfig.stimulusMs);
	taskConfig.responseWindowMs = readNumberParam(params, ['responseWindowMs'], taskConfig.responseWindowMs);
	taskConfig.isiMs = readNumberParam(params, ['isiMs'], taskConfig.isiMs);
};

/** 执行 N-back 训练循环：构建 Trial → 逐个运行 → 汇总 → 上报 */
const run = async () => {
	try {
		stage.value = 'running';
		// 构建 N-back Trial 列表（匹配/非匹配序列，基于种子可复现）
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
		// 批量获取 Trial 结果快照（避免逐条触发响应式更新）
		const trials = pool.snapshot();
		Object.assign(summary, summarizeTrials(trials));
		trainingStore.setTrials(trials);
		trainingStore.addQualityEvent({ ...quality });
		// 正式模式上报后端；练习模式跳过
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
