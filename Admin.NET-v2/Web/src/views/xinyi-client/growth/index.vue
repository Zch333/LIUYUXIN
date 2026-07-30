<template>
	<ClientLayout>
		<XinyiSection title="我的成长" subtitle="匿名成长反馈不展示真实姓名、风险等级或敏感得分。">
			<XinyiMetricGrid :items="metrics" />
			<div ref="chartRef" class="growth-chart" />
			<div class="growth-block">
				<div class="growth-title">等级进度</div>
				<el-progress :percentage="levelProgress" :format="() => `Lv.${level} · ${levelProgress}%`" />
			</div>
			<div class="growth-block">
				<div class="growth-title">勋章墙</div>
				<div class="badge-wall">
					<el-tag v-for="badge in badges" :key="badge.name" :type="badge.unlocked ? 'success' : 'info'">{{ badge.name }}</el-tag>
				</div>
			</div>
			<el-empty v-if="!summary" description="暂无成长记录" />
		</XinyiSection>
	</ClientLayout>
</template>

<script lang="ts" setup name="xinyiClientGrowth">
import { computed, nextTick, onBeforeUnmount, onMounted, ref } from 'vue';
import * as echarts from 'echarts';
import ClientLayout from '/@/layouts/ClientLayout.vue';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import XinyiMetricGrid from '/@/components/xinyi/XinyiMetricGrid.vue';
import { clientApi, type XinyiRecord } from '/@/api/xinyi';

const summary = ref<XinyiRecord>();
const chartRef = ref<HTMLDivElement>();
let chart: echarts.ECharts | undefined;
const num = (value: unknown) => Number(value ?? 0);
const level = computed(() => Math.max(1, Math.floor(num(summary.value?.points) / 100) + 1));
const levelProgress = computed(() => Math.min(100, num(summary.value?.points) % 100));
const metrics = computed(() => [
	{ label: '星尘积分', value: num(summary.value?.points) },
	{ label: '完成训练', value: num(summary.value?.finishedSessions) },
	{ label: '连续训练', value: `${num(summary.value?.currentStreakDays)}天` },
	{ label: '漏训天数', value: `${num(summary.value?.missedTrainingDays)}天` },
	{ label: '星尘衰减', value: num(summary.value?.decayedPoints) },
	{ label: '本周完成率', value: `${Math.round(num(summary.value?.weeklyCompletionRate) * 100)}%` },
]);
const badges = computed(() => [
	{ name: '初次启航', unlocked: num(summary.value?.finishedSessions) >= 1 },
	{ name: '三日探索者', unlocked: num(summary.value?.currentStreakDays) >= 3 },
	{ name: '一周守护者', unlocked: num(summary.value?.currentStreakDays) >= 7 },
	{ name: '情绪观察者', unlocked: num(summary.value?.finishedSessions) >= 5 },
	{ name: '科研贡献者', unlocked: num(summary.value?.finishedSessions) >= 20 },
]);

const renderChart = async () => {
	await nextTick();
	if (!chartRef.value) return;
	chart ??= echarts.init(chartRef.value);
	chart.setOption({
		tooltip: {},
		radar: {
			indicator: [
				{ name: '积分', max: 500 },
				{ name: '训练', max: 40 },
				{ name: '连续', max: 14 },
				{ name: '完成率', max: 100 },
			],
		},
		series: [
			{
				type: 'radar',
				data: [
					{
						value: [
							Math.min(500, num(summary.value?.points)),
							Math.min(40, num(summary.value?.finishedSessions)),
							Math.min(14, num(summary.value?.currentStreakDays)),
							Math.round(num(summary.value?.weeklyCompletionRate) * 100),
						],
					},
				],
			},
		],
	});
};

onMounted(async () => {
	summary.value = await clientApi.growthSummary();
	await renderChart();
});

onBeforeUnmount(() => chart?.dispose());
</script>

<style scoped>
.growth-block {
	margin-top: 18px;
}

.growth-chart {
	width: 100%;
	height: 280px;
	margin-top: 18px;
}

.growth-title {
	margin-bottom: 10px;
	font-weight: 600;
}

.badge-wall {
	display: flex;
	flex-wrap: wrap;
	gap: 8px;
}
</style>
