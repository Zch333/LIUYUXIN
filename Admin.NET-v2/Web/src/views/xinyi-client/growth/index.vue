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
				<div class="growth-title">勋章墙（连续 7 天解锁限定版星座徽章）</div>
				<div class="badge-wall">
					<el-tag v-for="badge in badges" :key="badge.name" :type="badge.unlocked ? 'success' : 'info'">{{ badge.name }}</el-tag>
				</div>
			</div>
			<el-empty v-if="!summary" description="暂无成长记录" />
		</XinyiSection>

		<el-row :gutter="16" class="growth-grid">
			<el-col :xs="24" :lg="12">
				<XinyiSection title="星尘兑换中心" subtitle="星尘可兑换星球皮肤、头像框及实体文创（如 1000 星尘兑换减压本）。">
					<div class="reward-balance">当前可用星尘：<strong>{{ rewardBalance }}</strong></div>
					<el-table :data="rewardItems" border size="small" empty-text="暂无可兑换项">
						<el-table-column label="兑换项" min-width="150">
							<template #default="{ row }">
								<span>{{ row.name }}</span>
								<el-tag v-if="num(row.redeemedCount) > 0" size="small" type="success" class="me-tag">已兑 {{ row.redeemedCount }}</el-tag>
							</template>
						</el-table-column>
						<el-table-column prop="category" label="分类" width="90" />
						<el-table-column prop="costPoints" label="所需星尘" width="90" />
						<el-table-column prop="description" label="说明" min-width="160" show-overflow-tooltip />
						<el-table-column label="操作" width="90" fixed="right">
							<template #default="{ row }">
								<el-button
									type="primary"
									link
									:disabled="!row.canRedeem"
									:loading="redeemingCode === row.code"
									@click="redeem(row)"
								>
									兑换
								</el-button>
							</template>
						</el-table-column>
					</el-table>
					<div v-if="redemptions.length > 0" class="growth-block">
						<div class="growth-title">近期兑换记录</div>
						<div class="badge-wall">
							<el-tag v-for="rec in redemptions" :key="String(rec.id)" type="warning" effect="plain">
								{{ rec.rewardName }}（-{{ rec.points }} 星尘）
							</el-tag>
						</div>
					</div>
				</XinyiSection>
			</el-col>
			<el-col :xs="24" :lg="12">
				<XinyiSection title="星球联盟 · 班级匿名排行榜" subtitle="仅展示去标识化星球探索者代号与星尘积分，不暴露真实姓名。">
					<el-table :data="rankingRows" border size="small" empty-text="暂无排行榜数据">
						<el-table-column prop="rank" label="排名" width="70" />
						<el-table-column label="匿名探索者" min-width="150">
							<template #default="{ row }">
								<span>{{ row.displayName }}</span>
								<el-tag v-if="row.isCurrent" size="small" type="success" class="me-tag">我</el-tag>
							</template>
						</el-table-column>
						<el-table-column prop="points" label="星尘积分" width="100" />
						<el-table-column prop="finishedSessions" label="完成场次" width="100" />
					</el-table>
				</XinyiSection>
			</el-col>
		</el-row>
	</ClientLayout>
</template>

<script lang="ts" setup name="xinyiClientGrowth">
import { computed, nextTick, onBeforeUnmount, onMounted, ref } from 'vue';
import * as echarts from 'echarts';
import { ElMessage, ElMessageBox } from 'element-plus';
import ClientLayout from '/@/layouts/ClientLayout.vue';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import XinyiMetricGrid from '/@/components/xinyi/XinyiMetricGrid.vue';
import { clientApi, type XinyiClientRankingRow, type XinyiRecord } from '/@/api/xinyi';

const summary = ref<XinyiRecord>();
const rankingRows = ref<XinyiClientRankingRow[]>([]);
const rewardBalance = ref(0);
const rewardItems = ref<XinyiRecord[]>([]);
const redemptions = ref<XinyiRecord[]>([]);
const redeemingCode = ref<string | null>(null);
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
	{ name: '限定星座徽章（连续7天）', unlocked: num(summary.value?.currentStreakDays) >= 7 },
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

const loadAll = async () => {
	const [summaryData, rankingData, rewardData] = await Promise.all([
		clientApi.growthSummary(),
		clientApi.ranking().catch(() => []),
		clientApi.stardustRewards().catch(() => ({ balance: 0, items: [] })),
	]);
	summary.value = summaryData;
	rankingRows.value = rankingData ?? [];
	rewardBalance.value = num(rewardData?.balance ?? summaryData?.points);
	rewardItems.value = Array.isArray(rewardData?.items) ? (rewardData.items as XinyiRecord[]) : [];
	redemptions.value = Array.isArray(rewardData?.redemptions) ? (rewardData.redemptions as XinyiRecord[]) : [];
	await renderChart();
};

const redeem = async (row: XinyiRecord) => {
	const code = String(row.code ?? '');
	if (!code) return;
	try {
		await ElMessageBox.confirm(`确认消耗 ${row.costPoints} 星尘兑换「${row.name}」吗？`, '确认星尘兑换', {
			type: 'info',
			confirmButtonText: '确认兑换',
			cancelButtonText: '取消',
		});
	} catch {
		return;
	}

	redeemingCode.value = code;
	try {
		const result = await clientApi.redeemStardust(code);
		ElMessage.success(String(result?.message ?? '兑换申请已提交'));
		await loadAll();
	} finally {
		redeemingCode.value = null;
	}
};

onMounted(loadAll);
onBeforeUnmount(() => chart?.dispose());
</script>

<style scoped>
.growth-block {
	margin-top: 18px;
}

.growth-grid {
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

.reward-balance {
	margin-bottom: 12px;
	font-size: 14px;
	color: var(--el-text-color-regular);
}

.me-tag {
	margin-left: 6px;
}
</style>
