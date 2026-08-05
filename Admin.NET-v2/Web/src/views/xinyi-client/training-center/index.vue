<template>
	<ClientLayout>
		<XinyiSection title="训练中心" subtitle="训练数据会记录浏览器计时和质量事件，用于后续分析。">
			<template #actions>
				<el-button v-auth="'xinyi:client:view'" icon="ele-Monitor" @click="runDeviceCheck">设备检测</el-button>
			</template>
			<div v-if="pendingCount > 0" class="pending-upload">
				<div>
					<strong>有 {{ pendingCount }} 条训练记录等待重传</strong>
					<span v-if="attentionCount > 0" class="pending-upload__attention">其中 {{ attentionCount }} 条已缓存超过 24 小时，请尽快补传，数据会一直保留直到同步成功。</span>
					<span>网络恢复或重新登录被试账号后，可在这里补传缓存数据。</span>
				</div>
				<el-button type="warning" :loading="retrying" @click="retryPending">立即重传</el-button>
			</div>
			<el-row :gutter="12">
				<el-col v-for="item in trainings" :key="item.path" :xs="24" :sm="12" :md="8">
					<el-card class="training-card" shadow="hover">
						<div class="training-card__main">
							<h3>{{ item.title }}</h3>
							<p>{{ item.desc }}</p>
							<ul>
								<li v-for="step in item.steps" :key="step">{{ step }}</li>
							</ul>
							<div v-if="item.keys.length" class="training-card__keys">
								<el-tag v-for="key in item.keys" :key="key" size="small" effect="plain">{{ key }}</el-tag>
							</div>
						</div>
						<el-alert :title="item.tip" type="info" :closable="false" show-icon />
						<el-button type="primary" icon="ele-VideoPlay" @click="startTraining(item)">开始</el-button>
					</el-card>
				</el-col>
			</el-row>
		</XinyiSection>
	</ClientLayout>
</template>

<script lang="ts" setup name="xinyiClientTrainingCenter">
import { onBeforeUnmount, onMounted, ref } from 'vue';
import { ElMessage } from 'element-plus';
import { useRouter } from 'vue-router';
import ClientLayout from '/@/layouts/ClientLayout.vue';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import { getAttentionNeededSessionCount, getPendingSessionCount, maxPendingSessionCount, pendingSessionsChangedEvent, retryPendingSessions } from '/@/training-engine/runtime/cache';
import { clientApi } from '/@/api/xinyi';
import { requireLosslessXinyiId } from '/@/utils/xinyi-id';

const router = useRouter();
const trainings = [
	{
		title: '记忆刷新星球',
		desc: 'N-back 工作记忆刷新训练',
		path: '/xinyi/training/nback',
		taskType: 1,
		steps: ['看当前字母', '判断是否与前 2 个字母相同', '完成 20 次反应'],
		keys: ['J 匹配', 'K 不匹配'],
		tip: '训练会进入全屏，请保持当前页面。',
	},
	{
		title: '注意力打卡',
		desc: '情绪 Stroop 颜色判断训练',
		path: '/xinyi/training/stroop',
		taskType: 2,
		steps: ['忽略词语含义', '只判断文字颜色', '按 D/F/J/K 作答'],
		keys: ['D 红', 'F 蓝', 'J 绿', 'K 黄'],
		tip: '重点是颜色，不是词语本身。',
	},
	{
		title: '空间导航',
		desc: '3x3 路径记忆与顺序复现',
		path: '/xinyi/training/spatial-span',
		taskType: 3,
		steps: ['先播放路径', '记住格子顺序', '按相同顺序点击'],
		keys: [],
		tip: '播放路径时先不要点击格子。',
	},
	{
		title: '数字倒背',
		desc: '视觉数字记忆与倒序输入',
		path: '/xinyi/training/digit-backward',
		taskType: 4,
		steps: ['记住 5 位数字', '等待数字隐藏', '倒序输入结果'],
		keys: [],
		tip: '点击开始后才会显示数字。',
	},
	{
		title: '情绪日志',
		desc: '30 秒状态记录',
		path: '/xinyi/training/emotion-log',
		taskType: 5,
		steps: ['选择心情星级', '拖动能量滑块', '可选填写备注'],
		keys: [],
		tip: '支持性反馈不构成医学诊断。',
	},
	{
		title: '对照阅读',
		desc: '主动对照组阅读任务（CEQ 期望等效）',
		path: '/xinyi/training/control-reading',
		taskType: 6,
		steps: ['阅读短文', '保持页面不切换', '完成后打卡'],
		keys: [],
		tip: '用于 RCT 对照流程，无对错评分。',
	},
	{
		title: '点探测',
		desc: '注意偏向（ABM）训练：词对后判断探针位置',
		path: '/xinyi/training/dot-probe',
		taskType: 7,
		steps: ['注视十字', '词对短暂呈现', '探针出现后按 F/J'],
		keys: ['F 左', 'J 右'],
		tip: '训练版探针更多出现在中性词一侧。',
	},
];
const pendingCount = ref(0);
const attentionCount = ref(0);
const retrying = ref(false);

const refreshPendingCount = async () => {
	pendingCount.value = await getPendingSessionCount();
	attentionCount.value = await getAttentionNeededSessionCount();
};

const runDeviceCheck = async () => {
	await router.push('/xinyi/client/device-check');
};

const startTraining = async (item: (typeof trainings)[number]) => {
	// 审阅报告 FE-02：待同步积压达到软上限时阻止开始新训练并给出可执行指引，
	// 防止积压无限增长；缓存数据不会被删除，补传成功后即可继续训练。
	if (pendingCount.value >= maxPendingSessionCount) {
		ElMessage.warning(`有 ${pendingCount.value} 条训练记录尚未同步，请先点击"立即重传"完成补传后再开始新训练。`);
		return;
	}
	try {
		const plan = await clientApi.todayTrainingPlan();
		const task = plan.trainingTask;
		if (!task?.taskId) {
			ElMessage.warning('今日暂无可开始的训练任务，请先查看今日任务。');
			return;
		}
		if (Number(task.taskType) !== item.taskType) {
			ElMessage.warning(`今日计划为「${task.taskName ?? '训练任务'}」，请从对应训练入口开始。`);
			return;
		}
		const taskId = requireLosslessXinyiId(task.taskId, 'taskId');
		await router.push({ path: item.path, query: { taskId } });
	} catch {
		ElMessage.error('读取今日训练计划失败，请稍后重试');
	}
};

const retryPending = async () => {
	retrying.value = true;
	try {
		const result = await retryPendingSessions();
		await refreshPendingCount();

		if (result.failedCount > 0) {
			ElMessage.warning(`已重传 ${result.successCount} 条，仍有 ${result.failedCount} 条待处理`);
			return;
		}

		ElMessage.success(`已重传 ${result.successCount} 条训练记录`);
	} catch {
		ElMessage.error('当前登录身份不可用于补传训练数据，请重新登录后重试');
	} finally {
		retrying.value = false;
	}
};

onMounted(() => {
	refreshPendingCount();
	window.addEventListener(pendingSessionsChangedEvent, refreshPendingCount);
});

onBeforeUnmount(() => {
	window.removeEventListener(pendingSessionsChangedEvent, refreshPendingCount);
});
</script>

<style scoped lang="scss">
.pending-upload {
	display: flex;
	align-items: center;
	justify-content: space-between;
	gap: 12px;
	padding: 12px 14px;
	border: 1px solid var(--el-color-warning-light-5);
	border-radius: 6px;
	background: var(--el-color-warning-light-9);

	div {
		display: flex;
		flex-direction: column;
		gap: 4px;
	}

	strong {
		color: var(--el-text-color-primary);
	}

	span {
		color: var(--el-text-color-secondary);
	}

	&__attention {
		color: var(--el-color-warning-dark-2) !important;
		font-weight: 600;
	}
}

.training-card {
	height: 100%;

	:deep(.el-card__body) {
		min-height: 300px;
		display: flex;
		flex-direction: column;
		gap: 12px;
	}
}

.training-card__main {
	display: flex;
	flex: 1;
	flex-direction: column;
	gap: 8px;

	h3 {
		margin: 0;
		font-size: 17px;
		color: var(--el-text-color-primary);
	}

	p {
		margin: 0;
		color: var(--el-text-color-secondary);
	}

	ul {
		margin: 0;
		padding-left: 18px;
		color: var(--el-text-color-regular);
		line-height: 1.7;
	}
}

.training-card__keys {
	display: flex;
	flex-wrap: wrap;
	gap: 6px;
}

@media (max-width: 640px) {
	.pending-upload {
		align-items: stretch;
		flex-direction: column;
	}
}
</style>
