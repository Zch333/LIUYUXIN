<template>
	<ResearchLayout>
		<XinyiSection title="训练数据" subtitle="Session 与 Trial 原始数据用于科研分析。">
			<template #actions>
				<XinyiIdInput v-model="query.projectId" clearable placeholder="项目ID" class="small-filter" @change="reload" />
				<XinyiIdInput v-model="query.taskId" clearable placeholder="任务ID" class="small-filter" @change="reload" />
				<XinyiIdInput v-model="query.participantId" clearable placeholder="被试ID" class="small-filter" @change="reload" />
				<el-select v-model="query.status" clearable placeholder="状态" class="small-filter" @change="reload">
					<el-option label="进行中" :value="1" />
					<el-option label="已完成" :value="2" />
					<el-option label="中断" :value="3" />
				</el-select>
				<el-date-picker v-model="dateRange" type="daterange" value-format="YYYY-MM-DD" start-placeholder="开始日期" end-placeholder="结束日期" @change="reload" />
				<el-button icon="ele-Search" @click="reload">查询</el-button>
			</template>

			<el-table v-loading="loading" :data="rows" border stripe>
				<el-table-column type="index" label="序号" width="70" />
				<el-table-column prop="participantId" label="被试ID" width="100" />
				<el-table-column prop="taskId" label="任务ID" width="90" />
				<el-table-column prop="status" label="状态" width="90" />
				<el-table-column prop="totalTrialsCount" label="Trial数" width="100" />
				<el-table-column prop="correctTrialsCount" label="正确数" width="100" />
				<el-table-column prop="averageReactionTime" label="平均反应时" width="130" />
				<el-table-column prop="validTrialRate" label="有效率" width="100" />
				<el-table-column prop="startTime" label="开始时间" min-width="170" />
				<el-table-column prop="endTime" label="结束时间" min-width="170" />
				<el-table-column label="操作" width="110" fixed="right">
					<template #default="{ row }">
						<el-button v-auth="'xinyi:research:report'" link type="primary" @click="openTrials(row)">Trial 明细</el-button>
					</template>
				</el-table-column>
			</el-table>
			<el-pagination class="xy-pager" background layout="total, prev, pager, next" :total="total" :current-page="query.page" :page-size="query.pageSize" @current-change="onPage" />
		</XinyiSection>
	</ResearchLayout>
</template>

<script lang="ts" setup name="xinyiResearchTrainingData">
import { onMounted, reactive, ref } from 'vue';
import { useRouter } from 'vue-router';
import { useXinyiResearch } from '/@/stores/xinyiResearch';
import ResearchLayout from '/@/layouts/ResearchLayout.vue';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import XinyiIdInput from '/@/components/xinyi/XinyiIdInput.vue';
import { researchApi, type XinyiId, type XinyiRecord } from '/@/api/xinyi';

const router = useRouter();
const researchStore = useXinyiResearch();
const rows = ref<XinyiRecord[]>([]);
const total = ref(0);
const loading = ref(false);
const dateRange = ref<string[]>([]);
const query = reactive({
	page: 1,
	pageSize: 20,
	projectId: researchStore.projectId,
	taskId: undefined as XinyiId | undefined,
	participantId: undefined as XinyiId | undefined,
	status: undefined as number | undefined,
});

const load = async () => {
	loading.value = true;
	try {
		const page = await researchApi.sessionPage({
			...query,
			projectId: query.projectId ?? null,
			taskId: query.taskId ?? null,
			participantId: query.participantId ?? null,
			status: query.status ?? null,
			startDate: dateRange.value?.[0] ?? null,
			endDate: dateRange.value?.[1] ?? null,
		});
		rows.value = page?.items ?? [];
		total.value = page?.total ?? 0;
	} finally {
		loading.value = false;
	}
};

const reload = () => {
	query.page = 1;
	load();
};

const onPage = (page: number) => {
	query.page = page;
	load();
};

const openTrials = (row: XinyiRecord) => {
	if (row.id == null) return;
	void router.push({ path: '/xinyi/research/trial-data', query: { sessionId: String(row.id) } });
};

onMounted(load);
</script>

<style scoped>
.small-filter {
	width: 118px;
}

.xy-pager {
	margin-top: 12px;
	justify-content: flex-end;
}
</style>
