<template>
	<TrainingShell title="情绪日志" @exit="router.push('/xinyi/client/today')">
		<InstructionPanel
			v-if="!started"
			title="情绪日志"
			intro="用 30 秒记录此刻状态，帮助自己观察训练前后的感受变化。"
			:steps="['选择此刻心情星级，星级越高表示越积极。', '拖动能量滑块，0 表示很疲惫，100 表示精力充足。', '如有需要，可用一句话写下当前感受。', '点击提交后返回今日任务。']"
			:notices="['如出现强烈不适或自伤相关表达，页面会提示联系学校心理中心。', '记录内容仅用于支持性反馈，不构成医学诊断。']"
			practice-text="练习模式"
			@start="start"
			@practice="startPractice"
		/>
		<div v-else class="emotion-log">
			<h2>现在的状态</h2>
			<el-rate v-model="mood" :max="5" size="large" />
			<el-slider v-model="energy" :min="0" :max="100" />
			<el-input v-model="note" type="textarea" placeholder="可选备注，30秒内完成即可" />
			<el-alert v-if="riskWords.length" type="warning" show-icon title="检测到需要关注的表达，建议联系学校心理中心。" />
			<el-button type="primary" :loading="submitting" @click="submit">提交</el-button>
		</div>
	</TrainingShell>
</template>

<script lang="ts" setup name="xinyiTrainingEmotionLog">
import { computed, ref } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { ElMessage } from 'element-plus';
import { useXinyiTraining } from '/@/stores/xinyiTraining';
import TrainingShell from '/@/training-engine/components/TrainingShell.vue';
import InstructionPanel from '/@/training-engine/components/InstructionPanel.vue';
import { detectRiskWords } from '/@/training-engine/tasks/emotion-log';
import { now } from '/@/training-engine/core/clock';
import { createManualTrial, finishTrainingSession, startTrainingSession, type TrainingSessionContext } from '/@/training-engine/runtime/session';

const router = useRouter();
const route = useRoute();
const trainingStore = useXinyiTraining();
const started = ref(false);
const mood = ref(3);
const energy = ref(60);
const note = ref('');
const submitting = ref(false);
let session: TrainingSessionContext | undefined;
let startedAt = 0;
const riskWords = computed(() => detectRiskWords(note.value));
const routeTaskId = () => route.query.taskId ?? 0;

const startMode = async (practice: boolean) => {
	try {
		session = practice ? undefined : await startTrainingSession(5, routeTaskId());
		if (session?.sessionId) trainingStore.start(session.sessionId);
		else trainingStore.clear();
		startedAt = now();
		started.value = true;
	} catch {
		session = undefined;
		started.value = false;
		trainingStore.clear();
		ElMessage.error('训练启动失败，请返回今日任务后重试');
	}
};

const start = () => startMode(false);
const startPractice = () => startMode(true);

const submit = async () => {
	if (submitting.value) return;
	submitting.value = true;
	try {
		const responseTime = now();
		const trial = createManualTrial({
			taskId: session?.taskId,
			trialType: 'emotion_log',
			difficultyLevel: 'self-report',
			stimulusType: 'emotion_state',
			stimulusContent: `mood=${mood.value};energy=${energy.value}`,
			stimulusPayloadJson: JSON.stringify({ mood: mood.value, energy: energy.value, note: note.value, riskWords: riskWords.value }),
			scheduledShowTime: startedAt,
			actualShowTime: startedAt,
			responseTime,
			reactionTimeMs: responseTime - startedAt,
			isCorrect: true,
		});
		trainingStore.addTrial(trial);
		if (session) {
			const uploaded = await finishTrainingSession(session, [trial], { riskWordCount: riskWords.value.length });
			if (!uploaded) ElMessage.warning('情绪日志已暂存，将在网络恢复后重试同步');
		}
		ElMessage.success('情绪日志已提交');
		await router.push('/xinyi/client/today');
	} catch {
		ElMessage.error('情绪日志提交失败，请稍后重试');
	} finally {
		submitting.value = false;
	}
};
</script>

<style scoped>
.emotion-log {
	width: min(520px, 96vw);
	display: flex;
	flex-direction: column;
	gap: 18px;
}
</style>
