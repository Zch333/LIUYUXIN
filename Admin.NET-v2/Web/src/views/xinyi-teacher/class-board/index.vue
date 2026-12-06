<template>
	<TeacherLayout>
		<XinyiSection title="班级看板" subtitle="默认只展示班级参与、热力分布与非诊断化关注摘要。">
			<el-form inline>
				<el-form-item label="班级">
					<el-select v-model="classId" clearable filterable placeholder="请选择班级" style="width: 240px">
						<el-option v-for="item in classOptions" :key="item.classId" :label="`${item.className}（${item.participantCount}人）`" :value="item.classId" />
					</el-select>
				</el-form-item>
				<el-button v-auth="'xinyi:teacher:class-view'" type="primary" :loading="loading" @click="load">查询</el-button>
			</el-form>

			<XinyiMetricGrid :items="metrics" />

			<el-card v-if="classId" shadow="never" class="heatmap-card">
				<template #header>
					<div class="heatmap-header">
						<span>班级整体焦虑水平热力图（近 4 周匿名聚合分布）</span>
						<span class="heatmap-disclaimer">{{ heatmap?.disclaimer ?? '仅展示匿名聚合趋势，不构成诊断结论。' }}</span>
					</div>
				</template>
				<div ref="heatmapRef" class="heatmap-chart" />
			</el-card>

			<el-row :gutter="12">
				<el-col :xs="24" :lg="12">
					<el-table :data="trendRows" border>
						<el-table-column prop="date" label="日期" width="160" />
						<el-table-column prop="trainedCount" label="训练人数" width="120" />
						<el-table-column prop="totalCount" label="班级人数" width="120" />
						<el-table-column prop="completionRateText" label="完成率" />
					</el-table>
				</el-col>
				<el-col :xs="24" :lg="12">
					<el-tabs>
						<el-tab-pane label="关注名单">
							<el-table :data="attentionRows" border>
								<el-table-column prop="participantNo" label="匿名编号" />
								<el-table-column prop="riskLevel" label="风险等级" width="120" />
								<el-table-column prop="attentionReason" label="关注原因" show-overflow-tooltip />
							</el-table>
						</el-tab-pane>
						<el-tab-pane label="连续未训练">
							<el-table :data="inactiveRows" border>
								<el-table-column prop="participantNo" label="匿名编号" />
								<el-table-column prop="inactiveDaysText" label="断训天数" width="120" />
								<el-table-column prop="lastTrainingDate" label="最近训练" width="180" />
							</el-table>
						</el-tab-pane>
					</el-tabs>
				</el-col>
			</el-row>
		</XinyiSection>
	</TeacherLayout>
</template>

<script lang="ts" setup name="xinyiTeacherClassBoard">
import { computed, nextTick, onBeforeUnmount, onMounted, ref } from 'vue';
import * as echarts from 'echarts';
import { storeToRefs } from 'pinia';
import { useXinyiTeacher } from '/@/stores/xinyiTeacher';
import TeacherLayout from '/@/layouts/TeacherLayout.vue';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import XinyiMetricGrid from '/@/components/xinyi/XinyiMetricGrid.vue';
import { teacherApi, type XinyiId, type XinyiRecord } from '/@/api/xinyi';

const teacherStore = useXinyiTeacher();
const { classOptions, selectedClassId } = storeToRefs(teacherStore);
const classId = ref<XinyiId | undefined>(selectedClassId.value);
const loading = ref(false);
const data = ref<XinyiRecord>({});
const trend = ref<XinyiRecord>({});
const heatmap = ref<XinyiRecord>();
const attentionRows = ref<XinyiRecord[]>([]);
const inactiveRows = ref<XinyiRecord[]>([]);
const heatmapRef = ref<HTMLDivElement>();
let heatmapChart: echarts.ECharts | undefined;

const trendRows = computed(() =>
	(Array.isArray(trend.value?.dailyStats) ? (trend.value.dailyStats as XinyiRecord[]) : []).map((item) => ({
		...item,
		date: item.date ? String(item.date).slice(0, 10) : '-',
		completionRateText: `${Math.round(Number(item.completionRate ?? 0) * 100)}%`,
	}))
);

const metrics = computed(() => [
	{ label: '班级人数', value: data.value.participantCount ?? trend.value?.totalParticipants ?? 0 },
	{ label: '需关注人数', value: data.value.attentionCount ?? attentionRows.value.length },
	{ label: '连续未训练', value: inactiveRows.value.length },
	{ label: '提示', value: data.value.suggestion ?? '关注名单仅展示授权范围内的非诊断化摘要' },
]);

const renderHeatmap = async () => {
	await nextTick();
	if (!heatmapRef.value || !heatmap.value) return;
	const weeks = Array.isArray(heatmap.value.weeks) ? (heatmap.value.weeks as string[]) : [];
	const tiers = Array.isArray(heatmap.value.riskTiers) ? (heatmap.value.riskTiers as string[]) : ['平稳', '轻度波动', '需关注', '重点关怀'];
	const matrix = Array.isArray(heatmap.value.matrix) ? (heatmap.value.matrix as number[][]) : [];
	const maxVal = Math.max(1, ...matrix.map((cell) => Number(cell[2] ?? 0)));

	heatmapChart ??= echarts.init(heatmapRef.value);
	heatmapChart.setOption({
		tooltip: { position: 'top' },
		grid: { left: 80, right: 24, top: 20, bottom: 48 },
		xAxis: { type: 'category', data: weeks, splitArea: { show: true } },
		yAxis: { type: 'category', data: tiers, splitArea: { show: true } },
		visualMap: {
			min: 0,
			max: maxVal,
			calculable: true,
			orient: 'horizontal',
			left: 'center',
			bottom: 0,
		},
		series: [
			{
				name: '人次分布',
				type: 'heatmap',
				data: matrix,
				label: { show: true },
				emphasis: { itemStyle: { shadowBlur: 8, shadowColor: 'rgba(0, 0, 0, 0.25)' } },
			},
		],
	});
};

const load = async () => {
	loading.value = true;
	try {
		if (classId.value) {
			teacherStore.setSelectedClass(classId.value);
			const [summary, trendResult, attention, inactive, heatmapResult] = await Promise.all([
				teacherApi.classSummary(classId.value),
				teacherApi.classTrainingTrend(classId.value, 7),
				teacherApi.attentionList(classId.value),
				teacherApi.inactiveList(classId.value),
				teacherApi.classAnxietyHeatmap(classId.value, 4).catch(() => undefined),
			]);
			data.value = summary ?? {};
			trend.value = trendResult ?? {};
			heatmap.value = heatmapResult;
			attentionRows.value = attention ?? [];
			inactiveRows.value = (inactive ?? []).map((item) => ({
				...item,
				inactiveDaysText: item.inactiveDays === -1 ? '从未训练' : `${item.inactiveDays}天`,
				lastTrainingDate: item.lastTrainingDate ? String(item.lastTrainingDate).slice(0, 10) : '-',
			}));
			await renderHeatmap();
			return;
		}
		heatmap.value = undefined;
		const [attention, inactive] = await Promise.all([teacherApi.attentionList(), teacherApi.inactiveList()]);
		attentionRows.value = attention ?? [];
		inactiveRows.value = (inactive ?? []).map((item) => ({
			...item,
			inactiveDaysText: item.inactiveDays === -1 ? '从未训练' : `${item.inactiveDays}天`,
			lastTrainingDate: item.lastTrainingDate ? String(item.lastTrainingDate).slice(0, 10) : '-',
		}));
	} finally {
		loading.value = false;
	}
};

onMounted(async () => {
	await teacherStore.loadClassOptions();
	classId.value = selectedClassId.value;
	await load();
});

onBeforeUnmount(() => heatmapChart?.dispose());
</script>

<style scoped>
.heatmap-card {
	margin-bottom: 16px;
}

.heatmap-header {
	display: flex;
	align-items: center;
	justify-content: space-between;
	gap: 12px;
	flex-wrap: wrap;
}

.heatmap-disclaimer {
	font-size: 12px;
	color: var(--el-text-color-secondary);
}

.heatmap-chart {
	width: 100%;
	height: 260px;
}
</style>
