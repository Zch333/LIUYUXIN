<template>
	<ResearchLayout>
		<XinyiSection title="被试管理" subtitle="查看被试入组、同意、分组、风险和研究状态。">
			<template #actions>
				<XinyiIdInput v-model="query.projectId" clearable placeholder="项目ID" />
				<el-select v-model="query.status" clearable placeholder="被试状态" class="status-select">
					<el-option v-for="item in statusOptions" :key="item.value" :label="item.label" :value="item.value" />
				</el-select>
				<el-input v-model="query.keyword" clearable placeholder="被试编号" class="keyword-input" @keyup.enter="load" />
				<el-button @click="load">查询</el-button>
			</template>

			<el-table :data="rows" border>
				<el-table-column prop="participantNo" label="被试编号" min-width="150" />
				<el-table-column prop="projectId" label="项目ID" width="95" />
				<el-table-column prop="schoolId" label="学校ID" width="95" />
				<el-table-column prop="classId" label="班级ID" width="95" />
				<el-table-column prop="consentStatus" label="知情同意" width="100">
					<template #default="{ row }">{{ consentText(row.consentStatus) }}</template>
				</el-table-column>
				<el-table-column prop="guardianConsentStatus" label="监护授权" width="100">
					<template #default="{ row }">{{ consentText(row.guardianConsentStatus) }}</template>
				</el-table-column>
				<el-table-column label="RCT组" min-width="150">
					<template #default="{ row }">
						<span v-if="row.rctGroupCode">{{ row.rctGroupCode }} / {{ row.rctBlindLabel }}</span>
						<span v-else>-</span>
					</template>
				</el-table-column>
				<el-table-column prop="riskLevel" label="风险等级" width="100">
					<template #default="{ row }">{{ riskText(row.riskLevel) }}</template>
				</el-table-column>
				<el-table-column prop="status" label="被试状态" width="110">
					<template #default="{ row }">
						<el-tag :type="statusTag(row.status)">{{ statusText(row.status) }}</el-tag>
					</template>
				</el-table-column>
				<el-table-column label="操作" width="190" fixed="right">
					<template #default="{ row }">
						<el-button v-auth="'xinyi:research:participant'" link type="primary" @click="openStatus(row, 1)">标记入组</el-button>
						<el-dropdown trigger="click" @command="(status: number) => openStatus(row, status)">
							<el-button v-auth="'xinyi:research:participant'" link type="primary">更多</el-button>
							<template #dropdown>
								<el-dropdown-menu>
									<el-dropdown-item v-for="item in actionStatusOptions" :key="item.value" :command="item.value">{{ item.label }}</el-dropdown-item>
								</el-dropdown-menu>
							</template>
						</el-dropdown>
					</template>
				</el-table-column>
			</el-table>
		</XinyiSection>

		<el-dialog v-model="statusDialog" title="更新被试状态" width="520px">
			<el-form :model="statusForm" label-width="100px">
				<el-form-item label="被试编号"><el-input :model-value="currentRow?.participantNo" disabled /></el-form-item>
				<el-form-item label="目标状态" required>
					<el-select v-model="statusForm.status">
						<el-option v-for="item in actionStatusOptions" :key="item.value" :label="item.label" :value="item.value" />
					</el-select>
				</el-form-item>
				<el-form-item label="原因备注"><el-input v-model="statusForm.remark" type="textarea" :rows="3" maxlength="512" /></el-form-item>
			</el-form>
			<template #footer>
				<el-button @click="statusDialog = false">取消</el-button>
				<el-button v-auth="'xinyi:research:participant'" type="primary" @click="saveStatus">保存</el-button>
			</template>
		</el-dialog>
	</ResearchLayout>
</template>

<script lang="ts" setup name="xinyiResearchParticipant">
import { onMounted, reactive, ref } from 'vue';
import { ElMessage } from 'element-plus';
import ResearchLayout from '/@/layouts/ResearchLayout.vue';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import XinyiIdInput from '/@/components/xinyi/XinyiIdInput.vue';
import { researchApi, type XinyiPageQuery, type XinyiRecord } from '/@/api/xinyi';
import {
	requireLosslessXinyiId,
	tryLosslessXinyiId,
	type LosslessXinyiId,
} from '/@/utils/xinyi-id';

const query = reactive<XinyiPageQuery>({ page: 1, pageSize: 50, projectId: undefined, status: undefined, keyword: '' });
const rows = ref<XinyiRecord[]>([]);
const statusDialog = ref(false);
const currentRow = ref<XinyiRecord>();
const statusForm = reactive({ id: undefined as LosslessXinyiId | undefined, status: 1, remark: '' });

const statusOptions = [
	{ label: '待首次登录', value: 0 },
	{ label: '待知情同意', value: 1 },
	{ label: '待基线测评', value: 2 },
	{ label: '训练中', value: 3 },
	{ label: '暂停训练', value: 4 },
	{ label: '已退出', value: 5 },
	{ label: '已失访', value: 6 },
	{ label: '已完成', value: 7 },
	{ label: '已冻结', value: 8 },
];

const actionStatusOptions = statusOptions.filter((item) => item.value !== 0);
const statusText = (status: number) => statusOptions.find((item) => item.value === status)?.label ?? status;
const consentText = (status: number) => ({ 0: '未签署', 1: '已签署', 2: '已撤回', 3: '版本过期', 4: '待监护授权' }[status] ?? status);
const riskText = (risk: number) => ({ 0: '绿色', 1: '黄色', 2: '橙色', 3: '红色' }[risk] ?? risk);
const statusTag = (status: number) => {
	if ([5, 6, 8].includes(status)) return 'danger';
	if (status === 7) return 'success';
	if (status === 4) return 'warning';
	return 'primary';
};

const load = async () => {
	const payload = { ...query, projectId: query.projectId || undefined, status: query.status ?? undefined };
	rows.value = (await researchApi.participantPage(payload))?.items ?? [];
};

const openStatus = (row: XinyiRecord, status: number) => {
	const participantId = tryLosslessXinyiId(row.id);
	if (!participantId) {
		ElMessage.warning('当前记录缺少有效的被试ID');
		return;
	}
	currentRow.value = row;
	Object.assign(statusForm, { id: participantId, status, remark: '' });
	statusDialog.value = true;
};

const saveStatus = async () => {
	const participantId = requireLosslessXinyiId(statusForm.id, 'participantId');
	await researchApi.updateParticipantStatus({ ...statusForm, id: participantId });
	statusDialog.value = false;
	ElMessage.success('被试状态已更新');
	await load();
};

onMounted(load);
</script>

<style scoped lang="scss">
.keyword-input {
	width: 180px;
}

.status-select {
	width: 150px;
}
</style>
