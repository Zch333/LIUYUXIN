<template>
	<XinyiSection title="导出审批" subtitle="所有科研导出必须审批并设置过期时间。">
		<el-form :inline="true" :model="query" class="xy-search">
			<el-form-item label="关键词">
				<el-input v-model="query.keyword" placeholder="项目/数据集/用途" clearable @keyup.enter="reload" />
			</el-form-item>
			<el-form-item>
				<el-button type="primary" icon="ele-Search" @click="reload">查询</el-button>
			</el-form-item>
		</el-form>

		<el-table v-loading="loading" :data="rows" border>
			<el-table-column prop="projectId" label="项目" width="120" />
			<el-table-column prop="datasetType" label="数据集" width="140" />
			<el-table-column prop="applyReason" label="用途" show-overflow-tooltip />
			<el-table-column label="状态" width="110">
				<template #default="{ row }">
					<el-tag :type="statusTag(row.status)">{{ statusText(row.status) }}</el-tag>
				</template>
			</el-table-column>
			<el-table-column prop="expireTime" label="过期时间" min-width="170" />
			<el-table-column label="文件" min-width="220" show-overflow-tooltip>
				<template #default="{ row }">{{ row.fileUrl ? '文件已生成' : '-' }}</template>
			</el-table-column>
			<el-table-column prop="reviewTime" label="审批时间" min-width="170" />
			<el-table-column prop="reviewRemark" label="审批意见" min-width="180" show-overflow-tooltip />
			<el-table-column label="操作" width="220" fixed="right">
				<template #default="{ row }">
					<el-button link type="primary" v-auth="'xinyi:compliance:export-approve'" @click="approve(row, true)">通过</el-button>
					<el-button link type="danger" v-auth="'xinyi:compliance:export-approve'" @click="approve(row, false)">拒绝</el-button>
					<el-button link type="success" :disabled="!canDownload(row)" @click="download(row)">下载</el-button>
				</template>
			</el-table-column>
		</el-table>

		<el-pagination class="xy-pager" background layout="total, prev, pager, next" :total="total" :current-page="query.page" :page-size="query.pageSize" @current-change="onPage" />
	</XinyiSection>
</template>

<script lang="ts" setup name="xinyiComplianceExportApprove">
import { onMounted, reactive, ref } from 'vue';
import { ElMessage, ElMessageBox } from 'element-plus';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import { complianceApi, type XinyiRecord } from '/@/api/xinyi';
import { requireLosslessXinyiId } from '/@/utils/xinyi-id';
import { downloadStreamFile } from '/@/utils/download';

const loading = ref(false);
const rows = ref<XinyiRecord[]>([]);
const total = ref(0);
const query = reactive({ page: 1, pageSize: 20, keyword: '' });

const load = async () => {
	loading.value = true;
	try {
		const res = await complianceApi.exportPage({ page: query.page, pageSize: query.pageSize, keyword: query.keyword });
		rows.value = res?.items ?? [];
		total.value = res?.total ?? 0;
	} finally {
		loading.value = false;
	}
};
const reload = () => {
	query.page = 1;
	load();
};
const onPage = (p: number) => {
	query.page = p;
	load();
};

const approve = async (row: XinyiRecord, approved: boolean) => {
	const action = approved ? '通过' : '拒绝';
	const { value } = await ElMessageBox.prompt(`请输入${action}原因或审批备注`, `${action}导出申请`, {
		inputType: 'textarea',
		inputValue: approved ? '导出用途已确认' : '导出用途不充分',
		inputValidator: (val) => !!String(val ?? '').trim() || '审批备注不能为空',
		type: approved ? 'success' : 'warning',
	});
	await complianceApi.approveExport({ id: requireLosslessXinyiId(row.id, 'exportJobId'), approved, remark: value });
	ElMessage.success(`导出申请已${action}`);
	await load();
};
const isCompleted = (status: unknown) => Number(status) === 4 || status === 'Completed';
// 审阅报告 P1-5：优先消费服务端权威 canDownload（完成态+文件就绪+未过期），缺失时回退本地判定
const canDownload = (row: XinyiRecord) => (row.canDownload !== undefined ? !!row.canDownload : isCompleted(row.status) && !!row.fileUrl);
const statusText = (status: unknown) => ({ 0: '待审核', 1: '已通过', 2: '已拒绝', 3: '生成中', 4: '已完成', 5: '已关闭' })[Number(status)] ?? status;
const statusTag = (status: unknown) => {
	if (Number(status) === 4) return 'success';
	if (Number(status) === 2 || Number(status) === 5) return 'danger';
	if (Number(status) === 3) return 'warning';
	return 'info';
};
const download = async (row: XinyiRecord) => {
	await ElMessageBox.confirm('下载将写入合规审计日志，确认继续？', '导出下载确认', { type: 'warning' });
	const res = await complianceApi.downloadExport(requireLosslessXinyiId(row.id, 'exportJobId'));
	downloadStreamFile(res, `xinyi-export-${row.id}.csv`);
};

onMounted(load);
</script>

<style scoped>
.xy-pager {
	margin-top: 12px;
	justify-content: flex-end;
}
</style>
