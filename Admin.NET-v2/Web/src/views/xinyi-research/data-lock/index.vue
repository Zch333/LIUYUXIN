<template>
	<ResearchLayout>
		<XinyiSection title="数据锁库" subtitle="锁库前先核验完整率，锁库后原始数据不可直接修改。">
			<el-form :model="form" inline>
				<el-form-item label="项目ID">
					<XinyiIdInput v-model="form.projectId" placeholder="项目ID" />
				</el-form-item>
				<el-form-item>
					<el-button type="primary" @click="loadAll">查询</el-button>
				</el-form-item>
			</el-form>

			<XinyiMetricGrid :items="metrics" />

			<el-alert v-if="integrity.issues?.length" class="mt16" type="warning" :closable="false">
				<template #title>
					<span v-for="item in integrity.issues" :key="item" class="issue-item">{{ item }}</span>
				</template>
			</el-alert>

			<el-form class="mt16" :model="form" label-width="120px">
				<el-form-item label="锁库原因">
					<el-input v-model="form.lockReason" type="textarea" />
				</el-form-item>
				<el-form-item>
					<el-button v-auth="'xinyi:research:data-lock'" type="primary" @click="submit">锁库</el-button>
				</el-form-item>
			</el-form>

			<el-table class="mt16" :data="locks" border>
				<el-table-column prop="lockVersion" label="锁库版本" min-width="140" />
				<el-table-column prop="hashSha256" label="SHA256摘要" min-width="220" show-overflow-tooltip />
				<el-table-column prop="lockReason" label="原因" min-width="180" show-overflow-tooltip />
				<el-table-column prop="isLocked" label="状态" width="100">
					<template #default="{ row }">
						<el-tag :type="row.isLocked ? 'danger' : 'info'">{{ row.isLocked ? '已锁定' : '已解锁' }}</el-tag>
					</template>
				</el-table-column>
				<el-table-column prop="createTime" label="创建时间" min-width="170" />
				<el-table-column label="操作" width="120">
					<template #default="{ row }">
						<el-button v-if="row.isLocked" v-auth="'xinyi:research:data-lock'" link type="warning" @click="release(row)">解锁</el-button>
					</template>
				</el-table-column>
			</el-table>
		</XinyiSection>
	</ResearchLayout>
</template>

<script lang="ts" setup name="xinyiResearchDataLock">
import { computed, reactive, ref } from 'vue';
import { ElMessage, ElMessageBox } from 'element-plus';
import ResearchLayout from '/@/layouts/ResearchLayout.vue';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import XinyiMetricGrid from '/@/components/xinyi/XinyiMetricGrid.vue';
import XinyiIdInput from '/@/components/xinyi/XinyiIdInput.vue';
import { researchApi, type XinyiId, type XinyiRecord, type XinyiResearchDataIntegrity } from '/@/api/xinyi';
import { tryLosslessXinyiId } from '/@/utils/xinyi-id';

const form = reactive({ projectId: undefined as XinyiId | undefined, lockReason: '' });
const integrity = ref<Partial<XinyiResearchDataIntegrity>>({});
const locks = ref<XinyiRecord[]>([]);

const percent = (value: number) => `${Math.round((value ?? 0) * 100)}%`;
const metrics = computed(() => [
	{ label: '数据完整率', value: percent(integrity.value.dataCompletenessRate) },
	{ label: '被试数', value: integrity.value.participantCount ?? 0 },
	{ label: 'T0完成', value: integrity.value.t0CompletedCount ?? 0 },
	{ label: '有效Trial', value: integrity.value.validTrialCount ?? 0 },
	{ label: '锁库就绪', value: integrity.value.isLockReady ? '是' : '否' },
]);

const loadAll = async () => {
	const projectId = tryLosslessXinyiId(form.projectId);
	if (!projectId) return ElMessage.warning('请填写有效的项目ID');
	const [integrityData, lockPage] = await Promise.all([researchApi.dataIntegrity(projectId), researchApi.dataLockPage({ page: 1, pageSize: 20, projectId })]);
	integrity.value = integrityData ?? {};
	locks.value = lockPage?.items ?? [];
};

const submit = async () => {
	const projectId = tryLosslessXinyiId(form.projectId);
	if (!projectId) return ElMessage.warning('请填写有效的项目ID');
	if (!form.lockReason.trim()) return ElMessage.warning('请填写锁库原因');
	await researchApi.dataLock({ ...form, projectId });
	ElMessage.success('数据锁库已提交');
	await loadAll();
};

const release = async (row: XinyiRecord) => {
	const dataLockId = tryLosslessXinyiId(row.id);
	if (!dataLockId) return ElMessage.warning('当前锁库记录缺少有效ID');
	const remark = await ElMessageBox.prompt('请输入解锁原因', '数据锁库解锁', { inputType: 'textarea' });
	await researchApi.releaseDataLock({ id: dataLockId, remark: remark.value });
	ElMessage.success('锁库版本已解锁');
	await loadAll();
};
</script>

<style scoped>
.mt16 {
	margin-top: 16px;
}

.issue-item {
	display: block;
	line-height: 22px;
}
</style>
