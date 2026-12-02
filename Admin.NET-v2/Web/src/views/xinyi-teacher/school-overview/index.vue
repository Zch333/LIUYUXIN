<template>
	<TeacherLayout>
		<XinyiSection title="学校总览" subtitle="查看授权学校范围内的训练与风险概览。">
			<el-row :gutter="16">
				<el-col :span="6" v-for="item in cards" :key="item.label">
					<el-statistic :title="item.label" :value="item.value" />
				</el-col>
			</el-row>
			<el-table class="mt16" :data="attentionRows" border>
				<el-table-column prop="participantNo" label="匿名编号" min-width="140" />
				<el-table-column prop="riskLevel" label="关注等级" width="120" />
				<el-table-column prop="attentionReason" label="提醒原因" min-width="220" />
				<el-table-column prop="inactiveDays" label="未训练天数" width="120" />
				<el-table-column prop="lastTrainingDate" label="最近训练" min-width="170" />
			</el-table>
			<el-table class="mt16" :data="inactiveRows" border>
				<el-table-column prop="participantNo" label="连续未训练匿名编号" min-width="160" />
				<el-table-column prop="inactiveDays" label="未训练天数" width="120" />
				<el-table-column prop="attentionReason" label="原因" min-width="220" />
			</el-table>
		</XinyiSection>
	</TeacherLayout>
</template>

<script lang="ts" setup name="xinyiTeacherSchoolOverview">
import { computed, onMounted, ref } from 'vue';
import TeacherLayout from '/@/layouts/TeacherLayout.vue';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import { teacherApi, type XinyiTeacherAttentionRow, type XinyiTeacherDashboard } from '/@/api/xinyi';

const dashboard = ref<Partial<XinyiTeacherDashboard>>({});
const attentionRows = ref<XinyiTeacherAttentionRow[]>([]);
const inactiveRows = ref<XinyiTeacherAttentionRow[]>([]);
const cards = computed(() => [
	{ label: '本校参与人数', value: dashboard.value?.schoolParticipants ?? 0 },
	{ label: '本班参与人数', value: dashboard.value?.classParticipants ?? 0 },
	{ label: '本周活跃率', value: `${Math.round((dashboard.value?.weeklyActiveRate ?? 0) * 100)}%` },
	{ label: '平均完成率', value: `${Math.round((dashboard.value?.averageCompletionRate ?? 0) * 100)}%` },
	{ label: '需关注人数', value: dashboard.value?.attentionCount ?? 0 },
	{ label: '连续未训练', value: dashboard.value?.inactiveCount ?? 0 },
	{ label: '本周测评完成率', value: `${Math.round((dashboard.value?.weeklyScaleCompletionRate ?? 0) * 100)}%` },
	{ label: '待处理预警', value: dashboard.value?.pendingRisk ?? 0 },
]);

onMounted(async () => {
	const [dashboardData, attentionData, inactiveData] = await Promise.all([teacherApi.dashboard(), teacherApi.attentionList(), teacherApi.inactiveList()]);
	dashboard.value = dashboardData ?? {};
	attentionRows.value = attentionData ?? [];
	inactiveRows.value = inactiveData ?? [];
});
</script>

<style scoped>
.mt16 {
	margin-top: 16px;
}
</style>
