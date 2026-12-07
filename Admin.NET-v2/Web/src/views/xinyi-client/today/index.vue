<template>
	<ClientLayout>
		<XinyiSection title="今日任务" subtitle="按顺序完成今天的小任务即可。">
			<template #actions>
				<el-button type="primary" icon="ele-VideoPlay" @click="goPrimaryAction">一键开始</el-button>
			</template>
			<XinyiMetricGrid :items="metrics" />
			<el-alert v-if="gatingMessage" :type="gatingAlertType" show-icon :title="gatingMessage" />
			<el-alert
				v-if="today?.restDayRecommended"
				type="warning"
				show-icon
				:closable="false"
				:title="today.restDayMessage || '你的星球需要充能，建议休息1天，可先尝试5秒正念呼吸放松后再继续。'"
				:description="today.restDayReason ? `触发参考：${today.restDayReason}（可先点击下方体验 5 秒正念呼吸）` : undefined"
			>
				<template #default>
					<el-button size="small" type="warning" plain @click="breathingVisible = true">开始 5 秒正念呼吸</el-button>
				</template>
			</el-alert>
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
		<el-dialog v-model="breathingVisible" title="5 秒正念呼吸充能" width="460px" destroy-on-close>
			<BreakScreen :seconds="5" @done="breathingVisible = false" />
		</el-dialog>
	</ClientLayout>
</template>

<script lang="ts" setup name="xinyiClientToday">
/**
 * 学生端今日任务页（C 端首页）。
 *
 * 🧠 页面职责：
 * - 展示学生当前阶段状态（知情同意/设备检测/基线测评/训练中/已完成）
 * - 展示今日待办任务列表（知情同意、设备检测、训练任务、测评）
 * - 提供"一键开始"按钮，根据门控步骤自动跳转到对应页面
 * - 展示知情同意/设备检测/训练/生理记录的完成状态指标
 *
 * 🎯 门控逻辑：
 * 后端返回 gatingStep 字段，指示当前被试应执行的下一步操作。
 * 前端根据 gatingStep 决定"一键开始"按钮的跳转目标。
 *
 * 📘 Vue 3 语法：
 * - `<script lang="ts" setup name="...">` 使用 Composition API + setup 语法糖
 * - `name` 属性用于 keep-alive 和 devtools 标识
 * - `computed` 创建计算属性，自动追踪依赖变化
 * - `ref` 创建响应式引用
 */
import { computed, onMounted, ref } from 'vue';
import { useRouter } from 'vue-router';
import type { RouteLocationRaw } from 'vue-router';
import { ElMessage } from 'element-plus';
import ClientLayout from '/@/layouts/ClientLayout.vue';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import XinyiMetricGrid from '/@/components/xinyi/XinyiMetricGrid.vue';
import BreakScreen from '/@/training-engine/components/BreakScreen.vue';
import { clientApi, XyPermission, type XinyiTodayOutput } from '/@/api/xinyi';
import { tryLosslessXinyiId } from '/@/utils/xinyi-id';

const router = useRouter();
/** 今日任务综合数据，由后端 /api/xinyi/client/today 返回 */
const today = ref<XinyiTodayOutput | null>(null);
const breathingVisible = ref(false);

/** 顶部指标卡片：展示当前阶段、步骤、知情同意/设备检测/训练/生理记录状态 */
const metrics = computed(() => [
	{ label: '当前阶段', value: today.value?.currentStage ?? '-' },
	{ label: '当前步骤', value: gatingName.value },
	// consentStatus: 1=已签署, 5=线下监护人确认, 其他=未完成
	{ label: '知情同意', value: today.value?.consentStatus === 1 || today.value?.consentStatus === 5 ? '已完成' : '待完成' },
	{ label: '设备检测', value: today.value?.deviceChecked ? '已完成' : '待检测' },
	{ label: '今日训练', value: today.value?.todayTrainingFinished ? '已完成' : '待完成' },
	// 学生端仅布尔态，不展示 HRV 指标（非诊断化红线：不向学生展示生理指标数值）
	{ label: '生理记录', value: today.value?.hrvRecorded ? '已记录' : '未记录' },
]);

/** 门控步骤中文名映射，用于指标卡片展示 */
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

/** 门控提示消息：根据当前步骤显示对应的引导文案（非诊断化） */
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

/** 门控提示类型：risk_rest 用 warning（橙色），其余用 info（蓝色） */
const gatingAlertType = computed(() => (today.value?.gatingStep === 'risk_rest' ? 'warning' : 'info'));

/** 今日待办任务列表：按门控顺序排列，每项包含名称、状态和跳转动作 */
const tasks = computed(() => [
	{ name: '知情同意', status: today.value?.consentStatus === 1 || today.value?.consentStatus === 5 ? '已完成' : '待完成', action: () => router.push('/xinyi/client/consent') },
	{ name: '设备检测', status: today.value?.deviceChecked ? '已完成' : '待检测', action: () => router.push('/xinyi/client/device-check') },
	{ name: today.value?.trainingTask?.taskName ?? '训练任务', status: today.value?.todayTrainingFinished ? '已完成' : '待训练', action: goTraining },
	{ name: '测评中心', status: today.value?.hasT0ScaleTodo ? '待完成' : '按计划', action: () => router.push('/xinyi/client/scale-center') },
]);

/** 训练任务类型 → 前端路由路径映射表 */
const resolveTrainingRoute = (taskType?: number | string) => {
	const map: Record<number, string> = {
		1: '/xinyi/training/nback',
		2: '/xinyi/training/stroop',
		3: '/xinyi/training/spatial-span',
		4: '/xinyi/training/digit-backward',
		5: '/xinyi/training/emotion-log',
		6: '/xinyi/training/control-reading',
		7: '/xinyi/training/dot-probe', // ABM 点探测（BLUE.MD 10B 补丁 E）
	};
	return map[Number(taskType)];
};

/** 构建训练页跳转位置（路径 + query 参数），使用 LosslessXinyiId 保持 taskId 精度 */
const resolveTrainingLocation = () => {
	const path = resolveTrainingRoute(today.value?.trainingTask?.taskType);
	if (!path) return undefined;
	const rawTaskId = today.value?.trainingTask?.taskId;
	// tryLosslessXinyiId: 将后端 long 类型 ID 安全转为 string，避免 JS number 精度截断
	const taskId = tryLosslessXinyiId(rawTaskId);
	if (rawTaskId && !taskId) return undefined;
	return {
		path,
		query: taskId ? { taskId } : {},
	};
};

/** 跳转到训练页：若任务配置无效则提示错误 */
const goTraining = () => {
	const location = resolveTrainingLocation();
	if (!location) {
		ElMessage.error('当前训练任务配置无效，请联系项目管理员。');
		return;
	}
	router.push(location);
};

/** "一键开始"按钮：根据门控步骤自动跳转到最优先待办页面 */
const goPrimaryAction = () => {
	const trainingLocation = resolveTrainingLocation();
	// 门控步骤 → 跳转目标映射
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

/** 页面挂载时加载今日任务数据 */
onMounted(async () => {
	try {
		today.value = await clientApi.today();
	} catch {
		ElMessage.error('今日任务加载失败，请稍后重试');
	}
});
</script>
