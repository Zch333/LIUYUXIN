<template>
	<ResearchLayout>
		<XinyiSection title="测评数据" subtitle="按科研授权查看量表响应与题目级答案明细。">
			<el-form inline>
				<el-form-item label="被试ID">
					<XinyiIdInput v-model="query.participantId" clearable placeholder="被试ID" />
				</el-form-item>
				<el-form-item label="量表ID">
					<XinyiIdInput v-model="query.scaleId" clearable placeholder="量表ID" />
				</el-form-item>
				<el-button v-auth="'xinyi:research:report'" type="primary" :loading="loading" @click="load">查询</el-button>
			</el-form>

			<el-table v-loading="loading" :data="rows" border>
				<el-table-column prop="id" label="响应ID" width="120" />
				<el-table-column prop="participantId" label="被试ID" width="140" />
				<el-table-column prop="scaleId" label="量表ID" width="120" />
				<el-table-column prop="timePoint" label="测评时点" width="130" />
				<el-table-column prop="totalScore" label="总分" width="110" />
				<el-table-column prop="feedback" label="反馈" min-width="240" show-overflow-tooltip />
				<el-table-column prop="submittedTime" label="提交时间" width="180" />
				<el-table-column label="操作" width="120" fixed="right">
					<template #default="{ row }">
						<el-button v-auth="'xinyi:research:report'" link type="primary" @click="openAnswers(row)">答案明细</el-button>
					</template>
				</el-table-column>
			</el-table>

			<el-dialog v-model="answerVisible" title="答案明细" width="720px">
				<el-table v-loading="answerLoading" :data="answers" border>
					<el-table-column prop="questionId" label="题目ID" />
					<el-table-column prop="optionId" label="选项ID" />
					<el-table-column prop="score" label="得分" />
				</el-table>
			</el-dialog>
		</XinyiSection>
	</ResearchLayout>
</template>

<script lang="ts" setup name="xinyiResearchScaleData">
import { onMounted, reactive, ref } from 'vue';
import { ElMessage } from 'element-plus';
import ResearchLayout from '/@/layouts/ResearchLayout.vue';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import XinyiIdInput from '/@/components/xinyi/XinyiIdInput.vue';
import { researchApi, type XinyiId, type XinyiResearchScaleAnswer, type XinyiResearchScaleResponse } from '/@/api/xinyi';

const loading = ref(false);
const answerLoading = ref(false);
const answerVisible = ref(false);
const rows = ref<XinyiResearchScaleResponse[]>([]);
const answers = ref<XinyiResearchScaleAnswer[]>([]);
const query = reactive({
	participantId: undefined as XinyiId | undefined,
	scaleId: undefined as XinyiId | undefined,
});

const load = async () => {
	loading.value = true;
	try {
		const result = await researchApi.scaleResponsePage({
			page: 1,
			pageSize: 50,
			participantId: query.participantId || undefined,
			scaleId: query.scaleId || undefined,
		});
		rows.value = result?.items ?? [];
	} catch {
		ElMessage.error('测评数据加载失败');
	} finally {
		loading.value = false;
	}
};

const openAnswers = async (row: XinyiResearchScaleResponse) => {
	answerVisible.value = true;
	answerLoading.value = true;
	answers.value = [];
	try {
		answers.value = await researchApi.scaleAnswers(row.id);
	} catch {
		ElMessage.error('答案明细加载失败');
	} finally {
		answerLoading.value = false;
	}
};

onMounted(load);
</script>
