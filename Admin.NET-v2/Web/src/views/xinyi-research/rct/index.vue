<template>
	<ResearchLayout>
		<div class="xinyi-rct">
			<XinyiSection title="RCT 分组" subtitle="配置组别比例、执行随机分组，并查看分组平衡与追溯记录。">
				<el-form :inline="true" :model="query" class="xinyi-rct__query">
					<el-form-item label="项目ID">
						<XinyiIdInput v-model="query.projectId" placeholder="项目ID" />
					</el-form-item>
					<el-form-item label="随机种子">
						<el-input v-model="query.randomSeed" maxlength="64" />
					</el-form-item>
					<el-form-item label="分层变量">
						<el-select v-model="query.stratifyVariables" multiple collapse-tags collapse-tags-tooltip placeholder="不选则简单随机" style="width: 240px">
							<el-option label="性别" value="gender" />
							<el-option label="年龄段" value="ageRange" />
							<el-option label="年级" value="gradeName" />
						</el-select>
					</el-form-item>
					<el-form-item>
						<el-button type="primary" @click="loadAll">查询</el-button>
						<el-button v-auth="'xinyi:research:rct:randomize'" type="success" @click="randomize">执行随机分组</el-button>
						<el-button v-auth="'xinyi:research:rct:lock'" type="warning" @click="lock">锁定分组</el-button>
					</el-form-item>
				</el-form>
			</XinyiSection>

			<XinyiSection title="组别配置" subtitle="比例用于后续随机序列生成，锁定后不可调整。">
				<template #actions>
					<el-button v-auth="'xinyi:research:rct'" type="primary" @click="openGroup()">新增组别</el-button>
				</template>
				<el-table :data="groups" border>
					<el-table-column prop="groupCode" label="组别编码" width="120" />
					<el-table-column prop="blindLabel" label="盲态标签" />
					<el-table-column prop="ratio" label="比例" width="100" />
					<el-table-column prop="assignedCount" label="已分配" width="100" />
					<el-table-column prop="isLocked" label="锁定" width="100">
						<template #default="{ row }">
							<el-tag :type="row.isLocked ? 'danger' : 'success'">{{ row.isLocked ? '已锁定' : '可调整' }}</el-tag>
						</template>
					</el-table-column>
					<el-table-column label="操作" width="150" fixed="right">
						<template #default="{ row }">
							<el-button text type="primary" :disabled="row.isLocked" @click="openGroup(row)">编辑</el-button>
							<el-button text type="danger" :disabled="row.isLocked || row.assignedCount > 0" @click="removeGroup(row)">删除</el-button>
						</template>
					</el-table-column>
				</el-table>
			</XinyiSection>

			<XinyiSection title="分组平衡报告" subtitle="用于试点前检查组别人数、未分配人数和最近随机种子。">
				<div class="xinyi-rct__summary">
					<div>
						<span>总被试</span>
						<strong>{{ balance?.totalParticipants ?? 0 }}</strong>
					</div>
					<div>
						<span>已分配</span>
						<strong>{{ balance?.assignedParticipants ?? 0 }}</strong>
					</div>
					<div>
						<span>未分配</span>
						<strong>{{ balance?.unassignedParticipants ?? 0 }}</strong>
					</div>
					<div>
						<span>最近种子</span>
						<strong>{{ balance?.lastRandomSeed || '-' }}</strong>
					</div>
				</div>
				<el-table :data="balance?.groups ?? []" border>
					<el-table-column prop="groupCode" label="组别编码" width="120" />
					<el-table-column prop="blindLabel" label="盲态标签" />
					<el-table-column prop="ratio" label="配置比例" width="120" />
					<el-table-column prop="assignedCount" label="分配人数" width="120" />
					<el-table-column label="分配占比" width="120">
						<template #default="{ row }">{{ formatRate(row.assignedRate) }}</template>
					</el-table-column>
				</el-table>
			</XinyiSection>

			<XinyiSection title="随机记录" subtitle="记录每次被试分配的种子、组别和时间，用于科研追溯。">
				<el-table :data="records" border>
					<el-table-column prop="participantNo" label="被试编号" />
					<el-table-column prop="groupCode" label="组别编码" width="120" />
					<el-table-column prop="blindLabel" label="盲态标签" width="120" />
					<el-table-column prop="randomSeed" label="随机种子" />
					<el-table-column prop="stratifyJson" label="分层快照" show-overflow-tooltip>
						<template #default="{ row }">
							<span v-if="row.stratifyJson" class="xinyi-rct__stratify">{{ row.stratifyJson }}</span>
							<span v-else>-</span>
						</template>
					</el-table-column>
					<el-table-column prop="createTime" label="分配时间" width="180" />
				</el-table>
			</XinyiSection>
		</div>

		<el-dialog v-model="groupDialog.visible" title="RCT 组别" width="420px">
			<el-form :model="groupForm" label-width="92px">
				<el-form-item label="组别编码">
					<el-input v-model="groupForm.groupCode" maxlength="32" />
				</el-form-item>
				<el-form-item label="盲态标签">
					<el-input v-model="groupForm.blindLabel" maxlength="32" />
				</el-form-item>
				<el-form-item label="分组比例">
					<el-input-number v-model="groupForm.ratio" :min="1" :max="100" />
				</el-form-item>
			</el-form>
			<template #footer>
				<el-button @click="groupDialog.visible = false">取消</el-button>
				<el-button v-auth="'xinyi:research:rct'" type="primary" @click="saveGroup">保存</el-button>
			</template>
		</el-dialog>
	</ResearchLayout>
</template>

<script lang="ts" setup name="xinyiResearchRct">
import { onMounted, reactive, ref } from 'vue';
import { ElMessage, ElMessageBox } from 'element-plus';
import { useXinyiResearch } from '/@/stores/xinyiResearch';
import ResearchLayout from '/@/layouts/ResearchLayout.vue';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import XinyiIdInput from '/@/components/xinyi/XinyiIdInput.vue';
import { researchApi, type XinyiId, type XinyiRctGroup, type XinyiRecord } from '/@/api/xinyi';

const researchStore = useXinyiResearch();
const query = reactive({ projectId: researchStore.projectId as XinyiId | undefined, randomSeed: 'xinyi-seed', stratifyVariables: [] as string[] });
const groups = ref<XinyiRctGroup[]>([]);
const records = ref<XinyiRecord[]>([]);
const balance = ref<XinyiRecord>();
const groupDialog = reactive({ visible: false });
const groupForm = reactive<XinyiRctGroup>({ id: 0, projectId: query.projectId ?? 0, groupCode: '', blindLabel: '', ratio: 1 });

const requireProjectId = (): XinyiId | undefined => {
	if (!query.projectId && researchStore.projectId) query.projectId = researchStore.projectId;
	const projectId = query.projectId;
	if (!projectId) {
		ElMessage.warning('请先在研究项目页选择项目，或填写项目ID');
		return undefined;
	}
	researchStore.setProject(projectId);
	return projectId;
};

const loadAll = async () => {
	const projectId = requireProjectId();
	if (!projectId) return;
	const [groupRows, balanceReport, recordPage] = await Promise.all([
		researchApi.rctGroupList(projectId),
		researchApi.balanceReport(projectId),
		researchApi.randomizationPage({ projectId, page: 1, pageSize: 50 }),
	]);
	groups.value = groupRows ?? [];
	balance.value = balanceReport;
	records.value = recordPage?.items ?? [];
};

const openGroup = (row?: XinyiRctGroup) => {
	const projectId = requireProjectId();
	if (!projectId) return;
	groupForm.id = row?.id ?? 0;
	groupForm.projectId = projectId;
	groupForm.groupCode = row?.groupCode ?? '';
	groupForm.blindLabel = row?.blindLabel ?? '';
	groupForm.ratio = row?.ratio ?? 1;
	groupDialog.visible = true;
};

const saveGroup = async () => {
	if (!groupForm.projectId || !groupForm.groupCode || !groupForm.blindLabel) {
		ElMessage.warning('请填写项目、组别编码和盲态标签');
		return;
	}
	await researchApi.saveRctGroup(groupForm);
	groupDialog.visible = false;
	ElMessage.success('组别已保存');
	await loadAll();
};

const removeGroup = async (row: XinyiRctGroup) => {
	await ElMessageBox.confirm(`确认删除组别 ${row.groupCode}？`, '删除确认', { type: 'warning' });
	if (row.id) await researchApi.deleteRctGroup(row.id);
	ElMessage.success('组别已删除');
	await loadAll();
};

const randomize = async () => {
	const projectId = requireProjectId();
	if (!projectId || !query.randomSeed) {
		ElMessage.warning('请填写项目ID和随机种子');
		return;
	}
	balance.value = await researchApi.randomize({ ...query, projectId });
	ElMessage.success('随机分组已执行');
	await loadAll();
};

const lock = async () => {
	const projectId = requireProjectId();
	if (!projectId) return;
	await ElMessageBox.confirm('锁定后将不能重新随机或调整组别，确认继续？', '锁定确认', { type: 'warning' });
	await researchApi.lockRct(projectId);
	ElMessage.success('分组已锁定');
	await loadAll();
};

const formatRate = (value?: number) => `${Math.round((value ?? 0) * 10000) / 100}%`;

onMounted(loadAll);
</script>

<style scoped lang="scss">
.xinyi-rct {
	display: flex;
	flex-direction: column;
	gap: 12px;
}

.xinyi-rct__query {
	display: flex;
	flex-wrap: wrap;
	align-items: center;
}

.xinyi-rct__summary {
	display: grid;
	grid-template-columns: repeat(4, minmax(120px, 1fr));
	gap: 10px;
	margin-bottom: 12px;

	div {
		display: flex;
		flex-direction: column;
		gap: 4px;
		padding: 10px 12px;
		border: 1px solid var(--el-border-color-light);
		border-radius: 6px;
		background: var(--el-fill-color-lighter);
	}

	span {
		color: var(--el-text-color-secondary);
		font-size: 13px;
	}

	strong {
		color: var(--el-text-color-primary);
		font-size: 18px;
		font-weight: 600;
	}
}

.xinyi-rct__stratify {
	font-family: monospace;
	font-size: 12px;
	color: var(--el-text-color-secondary);
}

@media (max-width: 768px) {
	.xinyi-rct__summary {
		grid-template-columns: repeat(2, minmax(0, 1fr));
	}
}
</style>
