<template>
	<XinyiSection title="数据申请" subtitle="审批个人数据导出、删除和退出研究申请。">
		<el-form :inline="true" :model="query" class="xy-search">
			<el-form-item label="关键词">
				<el-input v-model="query.keyword" placeholder="被试/原因" clearable @keyup.enter="reload" />
			</el-form-item>
			<el-form-item>
				<el-button type="primary" icon="ele-Search" @click="reload">查询</el-button>
			</el-form-item>
		</el-form>

		<el-table v-loading="loading" :data="rows" border>
			<el-table-column prop="participantId" label="被试" width="120" />
			<el-table-column prop="requestType" label="类型" width="100" />
			<el-table-column prop="reason" label="原因" show-overflow-tooltip />
			<el-table-column prop="status" label="状态" width="100" />
			<el-table-column label="操作" width="160">
				<template #default="{ row }">
					<el-button link type="primary" v-auth="'xinyi:compliance:data-request'" @click="approve(row, true)">通过</el-button>
					<el-button link type="danger" v-auth="'xinyi:compliance:data-request'" @click="approve(row, false)">拒绝</el-button>
				</template>
			</el-table-column>
		</el-table>

		<el-pagination class="xy-pager" background layout="total, prev, pager, next" :total="total" :current-page="query.page" :page-size="query.pageSize" @current-change="onPage" />
	</XinyiSection>
</template>

<script lang="ts" setup name="xinyiComplianceDataRequest">
import { onMounted, reactive, ref } from 'vue';
import { ElMessage, ElMessageBox } from 'element-plus';
import { useXinyiComplianceStore } from '/@/stores/xinyiCompliance';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import { complianceApi, type XinyiRecord } from '/@/api/xinyi';
import { requireLosslessXinyiId } from '/@/utils/xinyi-id';

const complianceStore = useXinyiComplianceStore();
const loading = ref(false);
const rows = ref<XinyiRecord[]>([]);
const total = ref(0);
const query = reactive({ page: 1, pageSize: 20, keyword: '' });

const load = async () => {
	loading.value = true;
	try {
		const res = await complianceApi.dataRequestPage({ page: query.page, pageSize: query.pageSize, keyword: query.keyword });
		rows.value = res?.items ?? [];
		total.value = res?.total ?? 0;
		await complianceStore.loadPendingRequests();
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
	const { value } = await ElMessageBox.prompt(`请输入${action}原因或审批备注`, `${action}数据申请`, {
		inputType: 'textarea',
		inputValue: approved ? '合规审批通过' : '合规审批拒绝',
		inputValidator: (val) => !!String(val ?? '').trim() || '审批备注不能为空',
		type: approved ? 'success' : 'warning',
	});
	await complianceApi.approveDataRequest({ id: requireLosslessXinyiId(row.id, 'dataRequestId'), approved, remark: value });
	ElMessage.success(`数据申请已${action}`);
	await load();
};

onMounted(load);
</script>

<style scoped>
.xy-pager {
	margin-top: 12px;
	justify-content: flex-end;
}
</style>
