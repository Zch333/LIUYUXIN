<template>
	<ClientLayout>
		<XinyiSection title="今日任务" subtitle="按顺序完成今天的小任务即可。">
			<template #actions>
				<el-button type="primary" icon="ele-VideoPlay" @click="goPrimaryAction">一键开始</el-button>
			</template>
			<XinyiMetricGrid :items="metrics" />
			<el-alert v-if="gatingMessage" :type="gatingAlertType" show-icon :title="gatingMessage" />
			<el-table :data="tasks" border>
				<el-table-column prop="name" label="任务" />
				<el-table-column prop="status" label="状态" width="120" />
				<el-table-column label="操作" width="160">
					<template #default="{ row }">
						<el-button v-auth="XyPermission.ClientView" link type="primary" @click="row.action()">进入</el-button>
					</template>
				</el-table-column>
			</el-table>
		</XinyiSection>
	</ClientLayout>
</template>

<script lang="ts" setup name="xinyiClientToday">
import { computed, onMounted, ref } from 'vue';
import { useRouter } from 'vue-router';
import type { RouteLocationRaw } from 'vue-router';
import { ElMessage } from 'element-plus';
import ClientLayout from '/@/layouts/ClientLayout.vue';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import XinyiMetricGrid from '/@/components/xinyi/XinyiMetricGrid.vue';
import { xinyiApi, XyPermission, type XinyiTodayOutput } from '/@/api/xinyi';
import { tryLosslessXinyiId } from '/@/utils/xinyi-id';

const router = useRouter();
const today = ref<XinyiTodayOutput | null>(null);

const metrics = computed(() => [
	{ label: '当前阶段', value: today.value?.currentStage ?? '-' },
	{ label: '当前步骤', value: gatingName.value },
	{ label: '知情同意', value: today.value?.consentStatus === 1 || today.value?.consentStatus === 5 ? '已完成' : '待完成' },
	{ label: '设备检测', value: today.value?.deviceChecked ? '已完成' : '待检测' },
	{ label: '今日训练', value: today.value?.todayTrainingFinished ? '已完成' : '待完成' },
	// 学生端仅布尔态，不展示 HRV 指标（非诊断）
	{ label: '生理记录', value: today.value?.hrvRecorded ? '已记录' : '未记录' },
]);

const gatingName = computed(() => {
	const map: Record<string, string> = {
		consent: '知情同意',
		guardian: '监护授权',
		device_check: '设备检测',
		baseline: '基线测评',
		training: '今日训练',
		completed: '今日已完成',
		risk_rest: '休息建议',
		finished: '项目结束',
	};
	return map[today.value?.gatingStep] ?? '-';
});

const gatingMessage = computed(() => {
	const map: Record<string, string> = {
		consent: '请先完成知情同意，再进入正式训练。',
		guardian: '未成年人账号需要先完成监护人授权确认。',
		device_check: '请先完成设备检测，确认浏览器、键盘和网络适合训练。',
		baseline: '请先完成 T0 基线测评，再进入训练阶段。',
		risk_rest: today.value?.gentleReminder ?? '建议先休息或联系学校心理中心，暂缓高负荷训练。',
		finished: '当前项目流程已结束或账号已退出研究。',
	};
	return map[today.value?.gatingStep] ?? '';
});

const gatingAlertType = computed(() => (today.value?.gatingStep === 'risk_rest' ? 'warning' : 'info'));

const tasks = computed(() => [
	{ name: '知情同意', status: today.value?.consentStatus === 1 || today.value?.consentStatus === 5 ? '已完成' : '待完成', action: () => router.push('/xinyi/client/consent') },
	{ name: '设备检测', status: today.value?.deviceChecked ? '已完成' : '待检测', action: () => router.push('/xinyi/client/device-check') },
	{ name: today.value?.trainingTask?.taskName ?? '训练任务', status: today.value?.todayTrainingFinished ? '已完成' : '待训练', action: goTraining },
	{ name: '测评中心', status: today.value?.hasT0ScaleTodo ? '待完成' : '按计划', action: () => router.push('/xinyi/client/scale-center') },
]);

const resolveTrainingRoute = (taskType?: number | string) => {
	const map: Record<number, string> = {
		1: '/xinyi/training/nback',
		2: '/xinyi/training/stroop',
		3: '/xinyi/training/spatial-span',
		4: '/xinyi/training/digit-backward',
		5: '/xinyi/training/emotion-log',
		6: '/xinyi/training/control-reading',
		7: '/xinyi/training/dot-probe', // ABM 点探测
	};
	return map[Number(taskType)];
};

const resolveTrainingLocation = () => {
	const path = resolveTrainingRoute(today.value?.trainingTask?.taskType);
	if (!path) return undefined;
	const rawTaskId = today.value?.trainingTask?.taskId;
	const taskId = tryLosslessXinyiId(rawTaskId);
	if (rawTaskId && !taskId) return undefined;
	return {
		path,
		query: taskId ? { taskId } : {},
	};
};

const goTraining = () => {
	const location = resolveTrainingLocation();
	if (!location) {
		ElMessage.error('当前训练任务配置无效，请联系项目管理员。');
		return;
	}
	router.push(location);
};
const goPrimaryAction = () => {
	const trainingLocation = resolveTrainingLocation();
	const map: Record<string, RouteLocationRaw | undefined> = {
		consent: '/xinyi/client/consent',
		guardian: '/xinyi/client/consent',
		device_check: '/xinyi/client/device-check',
		baseline: '/xinyi/client/scale-center',
		training: trainingLocation,
		completed: '/xinyi/client/growth',
		risk_rest: '/xinyi/client/today',
		finished: '/xinyi/client/report',
	};
	const target = map[today.value?.gatingStep] ?? '/xinyi/client/today';
	if (!target) {
		ElMessage.error('当前训练任务配置无效，请联系项目管理员。');
		return;
	}
	router.push(target);
};

onMounted(async () => {
	try {
		today.value = await xinyiApi.today();
	} catch {
		ElMessage.error('今日任务加载失败，请稍后重试');
	}
});
</script>
