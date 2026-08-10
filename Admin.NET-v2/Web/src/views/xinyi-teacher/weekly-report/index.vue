<template>
	<TeacherLayout>
		<XinyiSection title="教师周报" subtitle="汇总授权班级的训练完成、风险处理和转介闭环。">
			<template #actions>
				<el-button v-auth="'xinyi:teacher:dashboard'" type="primary" :loading="loading" @click="load">刷新</el-button>
			</template>
			<el-alert v-if="report?.suggestion" :title="report.suggestion" type="info" show-icon />
			<el-table v-loading="loading" :data="rows" border>
				<el-table-column prop="name" label="指标" />
				<el-table-column prop="value" label="本周数据" />
				<el-table-column prop="remark" label="备注" />
			</el-table>
		</XinyiSection>
	</TeacherLayout>
</template>

<script lang="ts" setup name="xinyiTeacherWeeklyReport">
import { computed, onMounted, ref } from 'vue';
import TeacherLayout from '/@/layouts/TeacherLayout.vue';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import { xinyiApi, type XinyiTeacherWeeklyReport } from '/@/api/xinyi';

const loading = ref(false);
const report = ref<XinyiTeacherWeeklyReport>();

const rows = computed(() => {
	const rate = Math.round((report.value?.trainingCompletionRate ?? 0) * 100);
	const weekStart = report.value?.weekStart ? String(report.value.weekStart).slice(0, 10) : '-';
	const weekEnd = report.value?.weekEnd ? String(report.value.weekEnd).slice(0, 10) : '-';
	return [
		{ name: '统计周期', value: `${weekStart} 至 ${weekEnd}`, remark: '按后端自然周口径返回' },
		{ name: '授权被试数', value: report.value?.totalParticipants ?? 0, remark: '仅统计当前教师授权范围' },
		{ name: '本周训练人数', value: report.value?.trainedParticipants ?? 0, remark: `训练完成率 ${rate}%` },
		{ name: '已处理风险', value: report.value?.riskHandledCount ?? 0, remark: '本周关闭的风险预警记录' },
		{ name: '新增转介', value: report.value?.referralCount ?? 0, remark: '本周创建的转介记录' },
		{ name: '待处理预警', value: report.value?.pendingRiskCount ?? 0, remark: '需要继续跟进闭环' },
	];
});

const load = async () => {
	loading.value = true;
	try {
		report.value = await xinyiApi.teacherWeeklyReport();
	} finally {
		loading.value = false;
	}
};

onMounted(load);
</script>
