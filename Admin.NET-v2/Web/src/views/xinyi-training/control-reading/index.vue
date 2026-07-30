<template>
	<TrainingShell title="对照阅读" @exit="router.push('/xinyi/client/today')">
		<InstructionPanel
			v-if="stage === 'intro'"
			title="阅读说明"
			intro="请认真阅读下方短文。系统会记录阅读时长与完成打卡，不进行对错评分。"
			:steps="[
				'进入后全文呈现，请保持当前页面。',
				`建议阅读不少于 ${taskConfig.minReadSeconds} 秒。`,
				'滚动至文末后，点击「我已认真阅读」完成。',
				'本任务用于对照流程，结果仅作完成标记。',
			]"
			:notices="['阅读内容与训练任务负荷量匹配，但不构成认知干预。']"
			practice-text="预览模式"
			@start="start"
			@practice="startPractice"
		/>
		<div v-else-if="stage === 'reading'" class="control-reading">
			<h2>{{ taskConfig.title }}</h2>
			<div ref="scrollEl" class="control-reading__body" @scroll="onScroll">
				<p v-for="(para, i) in paragraphs" :key="i">{{ para }}</p>
			</div>
			<div class="control-reading__meta">
				<span>已读 {{ elapsedSec }} 秒 / 建议 {{ taskConfig.minReadSeconds }} 秒</span>
				<span>滚动深度 {{ Math.round(scrollDepth * 100) }}%</span>
			</div>
			<el-button type="primary" :disabled="!canComplete || submitting" :loading="submitting" @click="complete">
				我已认真阅读
			</el-button>
		</div>
		<FeedbackPanel
			v-else
			:total="1"
			:correct="1"
			:average-reaction-time="summaryDurationMs"
			@done="router.push('/xinyi/client/today')"
		/>
	</TrainingShell>
</template>

<script lang="ts" setup name="xinyiTrainingControlReading">
import { computed, onBeforeUnmount, reactive, ref } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { ElMessage } from 'element-plus';
import { useXinyiTraining } from '/@/stores/xinyiTraining';
import TrainingShell from '/@/training-engine/components/TrainingShell.vue';
import InstructionPanel from '/@/training-engine/components/InstructionPanel.vue';
import FeedbackPanel from '/@/training-engine/components/FeedbackPanel.vue';
import { now } from '/@/training-engine/core/clock';
import { createQualityState, snapshotQuality } from '/@/training-engine/core/quality-control';
import {
	computeScrollDepth,
	resolveControlReadingParams,
} from '/@/training-engine/tasks/control-reading';
import { attachTrainingGuards, type TrainingGuardsDispose } from '/@/training-engine/runtime/training-guards';
import {
	finishTrainingSession,
	parseTaskParams,
	startTrainingSession,
	type TrainingSessionContext,
} from '/@/training-engine/runtime/session';

const router = useRouter();
const route = useRoute();
const trainingStore = useXinyiTraining();
const stage = ref<'intro' | 'reading' | 'feedback'>('intro');
const submitting = ref(false);
const scrollEl = ref<HTMLElement | null>(null);
const scrollDepth = ref(0);
const elapsedSec = ref(0);
const summaryDurationMs = ref(0);
const taskConfig = ref(resolveControlReadingParams());
const quality = reactive(createQualityState());
let session: TrainingSessionContext | undefined;
let startedAt = 0;
let timer: ReturnType<typeof setInterval> | undefined;
let disposeGuards: TrainingGuardsDispose | undefined;
const isPractice = ref(false);

const resetGuards = () => {
	disposeGuards?.();
	disposeGuards = undefined;
	Object.assign(quality, createQualityState());
};

const paragraphs = computed(() =>
	(taskConfig.value.content || '')
		.split(/(?<=[。！？])/u)
		.map((s) => s.trim())
		.filter(Boolean)
);

const canComplete = computed(
	() => elapsedSec.value >= (taskConfig.value.minReadSeconds || 0) || scrollDepth.value >= 0.95
);

const routeTaskId = () => route.query.taskId ?? 0;

const clearTimer = () => {
	if (timer) {
		clearInterval(timer);
		timer = undefined;
	}
};

const startMode = async (practice: boolean) => {
	isPractice.value = practice;
	resetGuards();
	try {
		session = practice ? undefined : await startTrainingSession(6, routeTaskId());
		const params = parseTaskParams(session?.paramsJson);
		taskConfig.value = resolveControlReadingParams(params);
		if (session?.sessionId) trainingStore.start(session.sessionId);
		else trainingStore.clear();
		startedAt = now();
		elapsedSec.value = 0;
		scrollDepth.value = 0;
		clearTimer();
		// 对照阅读不强制全屏，但仍挂切屏/失焦质控，保证 telemetry 可比
		disposeGuards = attachTrainingGuards(quality);
		timer = setInterval(() => {
			elapsedSec.value = Math.floor((now() - startedAt) / 1000);
		}, 250);
		stage.value = 'reading';
	} catch {
		resetGuards();
		session = undefined;
		stage.value = 'intro';
		ElMessage.error('训练启动失败，请返回今日任务后重试');
	}
};

const start = () => startMode(false);
const startPractice = () => startMode(true);

const onScroll = () => {
	scrollDepth.value = computeScrollDepth(scrollEl.value);
};

const complete = async () => {
	if (!canComplete.value || submitting.value) return;
	submitting.value = true;
	clearTimer();
	const durationMs = Math.max(0, now() - startedAt);
	summaryDurationMs.value = durationMs;
	const telemetry = {
		readingDurationMs: durationMs,
		scrollDepth: scrollDepth.value,
		completed: true,
		contentId: taskConfig.value.contentId,
		minReadSeconds: taskConfig.value.minReadSeconds,
		taskType: 6,
		...snapshotQuality(quality),
	};
	try {
		if (session?.sessionId) {
			// 对照组：0 Trial，仅 QualityTelemetry；后端 Finish 对 ControlReading 放行
			const uploaded = await finishTrainingSession(session, [], telemetry);
			if (!uploaded) ElMessage.warning('阅读记录已暂存，将在网络恢复后重试同步');
		}
		trainingStore.addQualityEvent({ ...quality });
		resetGuards();
		stage.value = 'feedback';
	} catch {
		ElMessage.error('提交失败，请稍后重试');
	} finally {
		submitting.value = false;
	}
};

onBeforeUnmount(() => {
	clearTimer();
	resetGuards();
});
</script>

<style scoped>
.control-reading {
	width: min(720px, 96vw);
	display: flex;
	flex-direction: column;
	gap: 16px;
}
.control-reading__body {
	max-height: 52vh;
	overflow: auto;
	padding: 16px 18px;
	border-radius: 12px;
	background: rgba(255, 255, 255, 0.06);
	line-height: 1.8;
	text-align: left;
}
.control-reading__meta {
	display: flex;
	justify-content: space-between;
	font-size: 13px;
	opacity: 0.85;
}
</style>
