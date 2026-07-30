<template>
	<XinyiSection title="运营看板" subtitle="试点运营指标用于观察平台使用情况。">
		<template #actions>
			<el-date-picker v-model="dateRange" type="daterange" value-format="YYYY-MM-DD" start-placeholder="开始日期" end-placeholder="结束日期" @change="load" />
			<el-button icon="ele-Refresh" :loading="loading" @click="load">刷新</el-button>
		</template>
		<XinyiMetricGrid :items="metrics" />
		<div ref="chartRef" class="operation-chart" />
		<el-alert type="info" show-icon title="运营指标仅用于训练参与度观察，不构成医学或训练改善结论。" />
	</XinyiSection>
</template>

<script lang="ts" setup name="xinyiOperationDashboard">
import { computed, nextTick, onBeforeUnmount, onMounted, ref } from 'vue';
import { storeToRefs } from 'pinia';
import * as echarts from 'echarts';
import { useXinyiOperationStore } from '/@/stores/xinyiOperation';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import XinyiMetricGrid from '/@/components/xinyi/XinyiMetricGrid.vue';

interface TrendPoint {
	date: string;
	trainingUsers: number;
	finishedSessions: number;
	scaleResponses: number;
}

const operationStore = useXinyiOperationStore();
const { dashboard } = storeToRefs(operationStore);
const loading = ref(false);
const chartRef = ref<HTMLDivElement>();
let chart: echarts.ECharts | undefined;
const today = new Date();
const start = new Date(today);
start.setDate(today.getDate() - 13);
const toDate = (date: Date) => date.toISOString().slice(0, 10);
const dateRange = ref<string[]>([toDate(start), toDate(today)]);

const num = (value: unknown) => Number(value ?? 0);
const rate = (value: unknown) => `${Math.round(num(value) * 100)}%`;
const trend = computed<TrendPoint[]>(() => (Array.isArray(dashboard.value?.dailyTrend) ? (dashboard.value.dailyTrend as unknown as TrendPoint[]) : []));
const metrics = computed(() => [
	{ label: '被试数', value: num(dashboard.value?.totalParticipants) },
	{ label: '今日训练人数', value: num(dashboard.value?.todayTrainingUsers) },
	{ label: '首训完成率', value: rate(dashboard.value?.firstTrainingCompletionRate) },
	{ label: '单次完成率', value: rate(dashboard.value?.sessionCompletionRate) },
	{ label: '训练中断率', value: rate(dashboard.value?.interruptionRate) },
	{ label: '平均训练时长', value: `${num(dashboard.value?.avgTrainingDurationMinutes)} 分钟` },
	{ label: '7日留存', value: rate(dashboard.value?.sevenDayRetentionRate) },
	{ label: '测评完成率', value: rate(dashboard.value?.scaleCompletionRate) },
	{ label: '星尘总数', value: num(dashboard.value?.totalPoints) },
]);

const renderChart = async () => {
	await nextTick();
	if (!chartRef.value) return;
	chart ??= echarts.init(chartRef.value);
	chart.setOption({
		tooltip: { trigger: 'axis' },
		legend: { top: 0 },
		grid: { left: 36, right: 20, top: 42, bottom: 30 },
		xAxis: { type: 'category', data: trend.value.map((item) => item.date) },
		yAxis: { type: 'value', minInterval: 1 },
		series: [
			{ name: '训练人数', type: 'line', smooth: true, data: trend.value.map((item) => item.trainingUsers) },
			{ name: '完成Session', type: 'line', smooth: true, data: trend.value.map((item) => item.finishedSessions) },
			{ name: '量表答卷', type: 'line', smooth: true, data: trend.value.map((item) => item.scaleResponses) },
		],
	});
};

const load = async () => {
	loading.value = true;
	try {
		await operationStore.loadDashboard({ startDate: dateRange.value?.[0], endDate: dateRange.value?.[1] });
		await renderChart();
	} finally {
		loading.value = false;
	}
};

const resize = () => chart?.resize();

onMounted(async () => {
	await load();
	window.addEventListener('resize', resize);
});

onBeforeUnmount(() => {
	window.removeEventListener('resize', resize);
	chart?.dispose();
});
</script>

<style scoped>
.operation-chart {
	width: 100%;
	height: 320px;
	margin: 12px 0;
}
</style>
