<template>
	<ClientLayout>
		<XinyiSection title="个人报告" subtitle="报告展示训练趋势和温和建议，结果不构成医学诊断。">
			<XinyiMetricGrid :items="metrics" />
			<el-descriptions class="report-summary" border :column="1">
				<el-descriptions-item label="报告类型">{{ report?.reportType ?? 'Weekly' }}</el-descriptions-item>
				<el-descriptions-item label="温和建议">{{ report?.suggestion ?? '保持规律训练和休息。' }}</el-descriptions-item>
			</el-descriptions>
			<div ref="chartRef" class="report-chart" />

			<el-table v-if="trendRows.length > 0" class="report-table" :data="trendRows" border>
				<el-table-column prop="label" label="观察项" min-width="160" />
				<el-table-column prop="value" label="结果" min-width="160" />
				<el-table-column prop="note" label="说明" min-width="220" show-overflow-tooltip />
			</el-table>
			<el-empty v-else class="report-table" description="暂无阶段趋势记录" />
			<el-table class="report-table" :data="rankingRows" border>
				<el-table-column prop="rank" label="匿名排名" width="110" />
				<el-table-column prop="displayName" label="匿名昵称" min-width="140" />
				<el-table-column prop="points" label="星尘积分" width="120" />
				<el-table-column prop="finishedSessions" label="完成训练" width="120" />
			</el-table>
		</XinyiSection>
	</ClientLayout>
</template>

<script lang="ts" setup name="xinyiClientReport">
import { computed, nextTick, onBeforeUnmount, onMounted, ref } from 'vue';
import * as echarts from 'echarts';
import ClientLayout from '/@/layouts/ClientLayout.vue';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import XinyiMetricGrid from '/@/components/xinyi/XinyiMetricGrid.vue';
import { clientApi, type XinyiClientRankingRow, type XinyiRecord } from '/@/api/xinyi';

const report = ref<XinyiRecord>();
const rankingRows = ref<XinyiClientRankingRow[]>([]);
const chartRef = ref<HTMLDivElement>();
let chart: echarts.ECharts | undefined;
const num = (value: unknown) => Number(value ?? 0);

const parsedReport = computed(() => {
	if (!report.value?.reportJson) return {};
	try {
		return JSON.parse(String(report.value.reportJson));
	} catch {
		return {};
	}
});

const metrics = computed(() => [
	{ label: '累计训练', value: num(report.value?.totalSessions) },
	{ label: '近7天训练', value: num(report.value?.weeklySessions) },
	{ label: '平均正确率', value: `${Math.round(num(report.value?.averageAccuracy) * 100)}%` },
	{ label: '平均反应时', value: `${Math.round(num(report.value?.averageReactionTime))}ms` },
	{ label: '最近训练', value: report.value?.lastTrainingTime ? String(report.value.lastTrainingTime).slice(0, 10) : '-' },
]);

const trendRows = computed<XinyiRecord[]>(() => {
	const raw = parsedReport.value as Record<string, unknown>;
	if (Array.isArray(raw.trends)) return raw.trends as XinyiRecord[];
	const rows: XinyiRecord[] = [];
	if (raw.trainingCompletionRate != null) rows.push({ label: '训练完成率', value: `${Math.round(Number(raw.trainingCompletionRate) * 100)}%`, note: '阶段训练参与度' });
	if (raw.workingMemoryTrend) rows.push({ label: '工作记忆表现', value: raw.workingMemoryTrend, note: '仅用于自我观察' });
	if (raw.attentionStability) rows.push({ label: '专注稳定性', value: raw.attentionStability, note: '仅用于训练反馈' });
	if (raw.emotionTrend) rows.push({ label: '情绪趋势', value: raw.emotionTrend, note: '不构成诊断结论' });
	return rows;
});

const chartRows = computed(() =>
	trendRows.value.map((row, index) => ({
		label: String(row.label ?? `观察项${index + 1}`),
		value:
			Number(
				String(row.value ?? '0')
					.replace('%', '')
					.replace(/[^\d.-]/g, '')
			) || 0,
	}))
);

const renderChart = async () => {
	await nextTick();
	if (!chartRef.value) return;
	chart ??= echarts.init(chartRef.value);
	chart.setOption({
		tooltip: { trigger: 'axis' },
		grid: { left: 36, right: 20, top: 20, bottom: 40 },
		xAxis: { type: 'category', data: chartRows.value.map((item) => item.label) },
		yAxis: { type: 'value' },
		series: [{ name: '阶段趋势', type: 'bar', data: chartRows.value.map((item) => item.value), itemStyle: { color: '#409eff' } }],
	});
};

onMounted(async () => {
	report.value = await clientApi.myReport();
	try {
		rankingRows.value = await clientApi.ranking();
	} catch {
		rankingRows.value = [];
	}
	await renderChart();
});

onBeforeUnmount(() => chart?.dispose());
</script>

<style scoped>
.report-summary,
.report-table {
	margin-top: 18px;
}

.report-chart {
	width: 100%;
	height: 280px;
	margin-top: 18px;
}
</style>
