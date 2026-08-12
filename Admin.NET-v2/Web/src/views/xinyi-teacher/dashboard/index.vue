<template>
	<TeacherLayout>
		<XinyiSection title="教师首页" subtitle="用于班级参与度、完成率和预警待处理概览。">
			<template #actions>
				<el-select v-model="selectedClassId" clearable filterable placeholder="切换班级" class="class-switcher" @change="changeClass">
					<el-option v-for="item in classOptions" :key="item.classId" :label="`${item.className}（${item.participantCount}人）`" :value="item.classId" />
				</el-select>
			</template>
			<XinyiMetricGrid v-loading="loading" :items="metrics" />
		</XinyiSection>
	</TeacherLayout>
</template>

<script lang="ts" setup name="xinyiTeacherDashboard">
/**
 * 教师端首页（驾驶舱看板）。
 *
 * 🧠 页面职责：
 * - 展示教师授权范围内的综合统计指标（参与人数、活跃率、完成率、预警数等）
 * - 提供班级切换器，查看单个班级的详细摘要
 * - 接收实时风险预警推送（SignalR），及时提醒教师处理危机事件
 *
 * 🎯 数据范围控制：
 * 教师只能看到被授权班级（classOptions）内的数据，
 * 后端通过 ABAC 数据范围校验（EnsureTeacherClassAccess）保证行级安全。
 *
 * 🎯 实时预警机制：
 * useXinyiRiskHub 建立 SignalR 连接，监听后端风险预警推送。
 * 当新预警产生时，自动刷新看板数据并弹出通知。
 *
 * 📘 Vue 3 语法：
 * - `storeToRefs` 将 Pinia store 的 state 转为响应式 ref，保持组件内模板引用一致
 * - `computed` 创建计算属性，自动追踪依赖变化并缓存结果
 * - `v-loading` 是 Element Plus 的加载指令，显示遮罩层
 */
import { computed, onMounted, ref } from 'vue';
import { ElNotification } from 'element-plus';
import { storeToRefs } from 'pinia';
import { useXinyiTeacher } from '/@/stores/xinyiTeacher';
import TeacherLayout from '/@/layouts/TeacherLayout.vue';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import XinyiMetricGrid from '/@/components/xinyi/XinyiMetricGrid.vue';
import { teacherApi, type XinyiId, type XinyiRecord } from '/@/api/xinyi';
import { isXinyiRiskNotificationTitle, useXinyiRiskHub } from '/@/composables/xinyi/useXinyiRiskHub';

const teacherStore = useXinyiTeacher();
// storeToRefs 将 store 的 state 解构为响应式 ref，保持模板内直接使用
const { classOptions, selectedClassId } = storeToRefs(teacherStore);
/** 全校/授权范围的统计指标（Dashboard API 返回） */
const data = ref<XinyiRecord>({});
/** 选中班级的详细摘要（ClassSummary API 返回） */
const classSummary = ref<XinyiRecord>({});
/** 加载状态标记，控制表格/看板的 loading 遮罩 */
const loading = ref(false);
/** 安全数值转换：将后端可能返回 null/undefined 的值转为 0 或数字 */
const num = (value: unknown) => Number(value ?? 0);

/** 顶部指标卡片：展示授权范围内的综合统计 */
const metrics = computed(() => [
	{ label: '本校参与人数', value: num(data.value.schoolParticipants) },
	// 若选中班级，显示该班参与人数；否则显示全校授权范围参与人数
	{ label: '本班参与人数', value: selectedClassId.value ? num(classSummary.value.participantCount) : num(data.value.classParticipants) },
	{ label: '本周活跃率', value: `${Math.round(num(data.value.weeklyActiveRate) * 100)}%` },
	{ label: '平均完成率', value: `${Math.round(num(data.value.averageCompletionRate) * 100)}%` },
	{ label: '需关注人数', value: selectedClassId.value ? num(classSummary.value.attentionCount) : num(data.value.attentionCount) },
	{ label: '连续未训练', value: num(data.value.inactiveCount) },
	{ label: '本周测评完成率', value: `${Math.round(num(data.value.weeklyScaleCompletionRate) * 100)}%` },
	{ label: '待处理预警', value: num(data.value.pendingRisk) },
]);

/** 加载选中班级的详细摘要 */
const loadClassSummary = async () => {
	classSummary.value = selectedClassId.value ? await teacherApi.classSummary(selectedClassId.value) : {};
};

/** 切换班级：更新选中班级 ID 并重新加载班级摘要 */
const changeClass = async (value?: XinyiId) => {
	teacherStore.setSelectedClass(value);
	await loadClassSummary();
};

/** 加载教师看板数据（全校授权范围统计 + 选中班级摘要） */
const load = async () => {
	loading.value = true;
	try {
		data.value = await teacherApi.dashboard();
		await loadClassSummary();
	} finally {
		loading.value = false;
	}
};

/** 处理 SignalR 推送的风险预警消息：过滤标题、弹出通知、刷新数据 */
const onRiskMessage = async (message: XinyiRecord) => {
	const title = String(message.title ?? message.Title ?? '');
	// 过滤非风险预警标题（如普通通知、系统消息等）
	if (!isXinyiRiskNotificationTitle(title)) return;
	// 弹出右下角通知提醒教师
	ElNotification({ title, message: String(message.message ?? message.Message ?? '请及时查看教师端预警。'), type: 'warning', position: 'bottom-right' });
	// 刷新看板数据，确保预警计数最新
	await load();
};

// 建立 SignalR 实时风险预警连接
useXinyiRiskHub(onRiskMessage);

/** 页面挂载时加载班级选项和看板数据 */
onMounted(async () => {
	await teacherStore.loadClassOptions();
	await load();
});
</script>

<style scoped>
.class-switcher {
	width: 240px;
}
</style>
