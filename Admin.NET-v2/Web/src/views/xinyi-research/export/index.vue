<template>
	<ResearchLayout>
		<XinyiSection title="科研导出" subtitle="导出必须审批，并记录申请人、用途、下载与过期。">
			<el-form :model="form" label-width="120px" class="xy-export-form">
				<el-form-item label="项目ID"><XinyiIdInput v-model="form.projectId" placeholder="项目ID" /></el-form-item>
				<el-form-item label="数据集">
					<el-select v-model="form.datasetType" filterable>
						<el-option label="Trial 长表" value="TrialLongTable" />
						<el-option label="训练 Session 汇总" value="TrainingSession" />
						<el-option label="量表响应长表" value="ScaleResponse" />
						<el-option label="被试档案" value="ParticipantInfo" />
						<el-option label="数据完整率摘要" value="DataIntegrity" />
					</el-select>
				</el-form-item>
				<el-form-item label="申请原因"><el-input v-model="form.applyReason" type="textarea" /></el-form-item>
				<el-button v-auth="'xinyi:research:export'" type="primary" @click="submit">提交导出申请</el-button>
			</el-form>
			<el-divider />
			<el-table :data="rows" border>
				<el-table-column prop="projectId" label="项目" width="110" />
				<el-table-column prop="datasetType" label="数据集" min-width="150" />
				<el-table-column prop="applyReason" label="用途" min-width="220" show-overflow-tooltip />
				<el-table-column label="状态" width="110">
					<template #default="{ row }">
						<el-tag :type="statusTag(row.status)">{{ statusText(row.status) }}</el-tag>
					</template>
				</el-table-column>
				<el-table-column prop="expireTime" label="过期时间" min-width="170" />
				<el-table-column label="文件" min-width="220" show-overflow-tooltip>
					<template #default="{ row }">{{ row.fileUrl ? '文件已生成' : '-' }}</template>
				</el-table-column>
				<el-table-column label="操作" width="150" fixed="right">
					<template #default="{ row }">
						<el-button link type="primary" :disabled="!canDownload(row)" @click="download(row)">下载</el-button>
					</template>
				</el-table-column>
			</el-table>
		</XinyiSection>
	</ResearchLayout>
</template>
<script lang="ts" setup name="xinyiResearchExport">
import { onMounted, reactive, ref } from 'vue';
import { ElMessage } from 'element-plus';
import { useXinyiResearch } from '/@/stores/xinyiResearch';
import ResearchLayout from '/@/layouts/ResearchLayout.vue';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import XinyiIdInput from '/@/components/xinyi/XinyiIdInput.vue';
import { researchApi, type XinyiRecord } from '/@/api/xinyi';
import { requireLosslessXinyiId, tryLosslessXinyiId } from '/@/utils/xinyi-id';
import { downloadStreamFile } from '/@/utils/download';
const researchStore = useXinyiResearch();
const form = reactive({ projectId: researchStore.projectId, datasetType: 'TrialLongTable', applyReason: '' });
const rows = ref<XinyiRecord[]>([]);
const load = async () => {
	rows.value = (await researchApi.exportPage({ page: 1, pageSize: 50, projectId: form.projectId || null }))?.items ?? [];
};
const submit = async () => {
	const projectId = tryLosslessXinyiId(form.projectId);
	if (!projectId) {
		ElMessage.warning('请先输入有效的项目ID');
		return;
	}
	await researchApi.exportApply({ ...form, projectId });
	ElMessage.success('导出申请已提交');
	await load();
};
const isCompleted = (status: unknown) => Number(status) === 4 || status === 'Completed';
// 审阅报告 P1-5：优先消费服务端权威 canDownload（完成态+文件就绪+未过期），缺失时回退本地判定
const canDownload = (row: XinyiRecord) => (row.canDownload !== undefined ? !!row.canDownload : isCompleted(row.status) && !!row.fileUrl);
const statusText = (status: unknown) =>
	({ 0: '待审核', 1: '已通过', 2: '已拒绝', 3: '生成中', 4: '已完成', 5: '已关闭' })[Number(status)] ?? status;
const statusTag = (status: unknown) => {
	if (Number(status) === 4) return 'success';
	if (Number(status) === 2 || Number(status) === 5) return 'danger';
	if (Number(status) === 3) return 'warning';
	return 'info';
};
const download = async (row: XinyiRecord) => {
	const res = await researchApi.downloadExport(requireLosslessXinyiId(row.id, 'exportJobId'));
	downloadStreamFile(res, `xinyi-export-${row.id}.csv`);
};
onMounted(load);
</script>

<style scoped>
.xy-export-form {
	max-width: 720px;
}
</style>
