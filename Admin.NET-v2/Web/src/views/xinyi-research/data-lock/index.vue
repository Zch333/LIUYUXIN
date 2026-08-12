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
/**
 * 科研端数据锁库页面。
 *
 * 🧠 数据锁库（Data Lock）是科研数据管理的关键控制点：
 * - 锁库前：必须完成数据完整性核验（完整率、T0 完成数、有效 Trial 数等）
 * - 锁库后：原始数据不可直接修改，所有导出必须关联锁库版本
 * - 解锁：需要审批并记录原因，保证数据可追溯性
 *
 * 🎯 锁库不变量（BLUE.MD）：
 * - xy_data_lock 锁定后原始数据不可改
 * - 解锁需审批并记录原因
 * - 所有导出必须关联锁库版本
 *
 * 📘 Vue 3 语法：
 * - `Promise.all` 并行加载多个独立请求，减少等待时间
 * - `tryLosslessXinyiId` 将输入归一化为无损 ID 字符串，防止 JS number 精度截断
 */
import { computed, reactive, ref } from 'vue';
import { ElMessage, ElMessageBox } from 'element-plus';
import ResearchLayout from '/@/layouts/ResearchLayout.vue';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import XinyiMetricGrid from '/@/components/xinyi/XinyiMetricGrid.vue';
import XinyiIdInput from '/@/components/xinyi/XinyiIdInput.vue';
import { researchApi, type XinyiId, type XinyiRecord, type XinyiResearchDataIntegrity } from '/@/api/xinyi';
import { tryLosslessXinyiId } from '/@/utils/xinyi-id';

/** 查询表单：项目 ID + 锁库原因（解锁/锁库时填写） */
const form = reactive({ projectId: undefined as XinyiId | undefined, lockReason: '' });
/** 数据完整性核验结果（完整率、被试数、T0 完成数、有效 Trial 数、锁库就绪状态） */
const integrity = ref<Partial<XinyiResearchDataIntegrity>>({});
/** 锁库历史记录列表 */
const locks = ref<XinyiRecord[]>([]);

/** 百分比格式化辅助函数 */
const percent = (value: number) => `${Math.round((value ?? 0) * 100)}%`;
/** 顶部指标卡片：展示数据完整率、被试数、T0 完成数、有效 Trial 数、锁库就绪状态 */
const metrics = computed(() => [
	{ label: '数据完整率', value: percent(integrity.value.dataCompletenessRate) },
	{ label: '被试数', value: integrity.value.participantCount ?? 0 },
	{ label: 'T0完成', value: integrity.value.t0CompletedCount ?? 0 },
	{ label: '有效Trial', value: integrity.value.validTrialCount ?? 0 },
	{ label: '锁库就绪', value: integrity.value.isLockReady ? '是' : '否' },
]);

/** 加载数据完整性核验结果和锁库历史记录 */
const loadAll = async () => {
	const projectId = tryLosslessXinyiId(form.projectId);
	if (!projectId) return ElMessage.warning('请填写有效的项目ID');
	// Promise.all 并行加载两个独立请求，减少总等待时间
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
