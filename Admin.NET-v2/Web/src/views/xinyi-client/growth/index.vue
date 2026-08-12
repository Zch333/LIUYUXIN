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
/**
 * 学生端我的成长页面。
 *
 * 🧠 页面职责：
 * - 展示学生的成长激励体系：星尘积分、等级进度、连续训练天数、勋章墙
 * - 通过游戏化机制（Gamification）提升训练依从性和留存率
 * - 展示匿名成长反馈，不展示真实姓名、风险等级或敏感得分（非诊断化红线）
 *
 * 🎯 游戏化设计：
 * - 星尘积分：完成训练获得积分，连续训练有加成，漏训会衰减
 * - 等级进度：每 100 积分升一级，进度条可视化当前等级进度
 * - 勋章墙：达成特定条件解锁勋章（如连续 7 天训练、完成 20 次训练）
 *
 * 🎯 星尘结算不变量（BLUE.MD）：
 * - 奖励与衰减在一次 TrainingRewardDecision 中给出
 * - 当日已发放过奖励不再重复衰减
 * - 衰减只在"恢复训练"时结算
 *
 * 📘 Vue 3 语法：
 * - `echarts` 是百度开源的图表库，用于绘制雷达图展示成长维度
 * - `nextTick` 等待 DOM 更新完成后执行，确保图表容器已渲染
 * - `computed` 创建计算属性，自动追踪依赖变化
 */
import { computed, nextTick, onBeforeUnmount, onMounted, ref } from 'vue';
import * as echarts from 'echarts';
import ClientLayout from '/@/layouts/ClientLayout.vue';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import XinyiMetricGrid from '/@/components/xinyi/XinyiMetricGrid.vue';
import { clientApi, type XinyiRecord } from '/@/api/xinyi';

/** 成长摘要数据（积分、训练次数、连续天数、漏训天数、衰减积分、完成率） */
const summary = ref<XinyiRecord>();
/** ECharts 图表容器引用 */
const chartRef = ref<HTMLDivElement>();
/** ECharts 实例（延迟初始化，避免 SSR 问题） */
let chart: echarts.ECharts | undefined;
/** 安全数值转换：将后端可能返回 null/undefined 的值转为 0 或数字 */
const num = (value: unknown) => Number(value ?? 0);
/** 当前等级：每 100 积分升一级，最低 Lv.1 */
const level = computed(() => Math.max(1, Math.floor(num(summary.value?.points) / 100) + 1));
/** 当前等级进度：取积分模 100，表示当前等级内的进度百分比 */
const levelProgress = computed(() => Math.min(100, num(summary.value?.points) % 100));
/** 顶部指标卡片：展示星尘积分、训练次数、连续天数、漏训天数、衰减积分、本周完成率 */
const metrics = computed(() => [
	{ label: '星尘积分', value: num(summary.value?.points) },
	{ label: '完成训练', value: num(summary.value?.finishedSessions) },
	{ label: '连续训练', value: `${num(summary.value?.currentStreakDays)}天` },
	{ label: '漏训天数', value: `${num(summary.value?.missedTrainingDays)}天` },
	{ label: '星尘衰减', value: num(summary.value?.decayedPoints) },
	{ label: '本周完成率', value: `${Math.round(num(summary.value?.weeklyCompletionRate) * 100)}%` },
]);
/** 勋章墙：根据达成条件解锁勋章 */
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
