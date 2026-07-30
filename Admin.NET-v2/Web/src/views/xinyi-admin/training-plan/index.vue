<template>
	<XinyiSection title="训练计划" subtitle="按项目维护训练节奏、任务顺序和版本追溯信息。">
		<template #actions>
			<XinyiIdInput v-model="query.projectId" clearable placeholder="项目ID" class="small-filter" @change="reload" />
			<XinyiIdInput v-model="query.participantId" clearable placeholder="受试者ID" class="small-filter" @change="reload" />
			<el-input v-model="query.keyword" clearable placeholder="计划名称" class="query-input" @keyup.enter="reload" />
			<el-button v-auth="'xinyi:admin:training-plan:page'" icon="ele-Search" @click="reload">查询</el-button>
			<el-button v-auth="'xinyi:admin:training-plan'" type="primary" icon="ele-Plus" @click="open()">新增计划</el-button>
		</template>

		<el-table v-loading="loading" class="mt16" :data="rows" border stripe>
			<el-table-column prop="name" label="计划名称" min-width="180" show-overflow-tooltip />
			<el-table-column prop="projectId" label="项目ID" width="100" />
			<el-table-column prop="participantId" label="受试者ID" width="110" />
			<el-table-column prop="startDate" label="开始日期" width="140" />
			<el-table-column prop="endDate" label="结束日期" width="140" />
			<el-table-column label="启用" width="90">
				<template #default="{ row }">
					<el-tag :type="row.isEnabled ? 'success' : 'info'">{{ row.isEnabled ? '启用' : '停用' }}</el-tag>
				</template>
			</el-table-column>
			<el-table-column label="操作" width="150" fixed="right">
				<template #default="{ row }">
					<el-button v-auth="'xinyi:admin:training-plan'" link type="primary" @click="open(row)">编辑</el-button>
					<el-button v-auth="'xinyi:admin:training-plan'" link type="danger" @click="remove(row)">删除</el-button>
				</template>
			</el-table-column>
		</el-table>

		<el-pagination
			class="xy-pager"
			background
			layout="total, prev, pager, next"
			:total="total"
			:current-page="query.page"
			:page-size="query.pageSize"
			@current-change="onPage"
		/>

		<el-dialog v-model="visible" :title="form.id ? '编辑训练计划' : '新增训练计划'" width="640px" :close-on-click-modal="false">
			<el-form ref="formRef" :model="form" :rules="rules" label-width="96px">
				<el-form-item label="计划名称" prop="name"><el-input v-model="form.name" maxlength="128" /></el-form-item>
				<el-form-item label="项目ID" prop="projectId"><XinyiIdInput v-model="form.projectId" /></el-form-item>
				<el-form-item label="受试者ID"><XinyiIdInput v-model="form.participantId" clearable /></el-form-item>
				<el-form-item label="开始日期" prop="startDate"><el-date-picker v-model="form.startDate" type="date" value-format="YYYY-MM-DD" /></el-form-item>
				<el-form-item label="结束日期" prop="endDate"><el-date-picker v-model="form.endDate" type="date" value-format="YYYY-MM-DD" /></el-form-item>
				<el-form-item label="启用"><el-switch v-model="form.isEnabled" /></el-form-item>
			</el-form>
			<template #footer>
				<el-button @click="visible = false">取消</el-button>
				<el-button v-auth="'xinyi:admin:training-plan'" type="primary" :loading="saving" @click="save">保存</el-button>
			</template>
		</el-dialog>
	</XinyiSection>
</template>

<script lang="ts" setup name="xinyiAdminTrainingPlan">
import { onMounted, reactive, ref } from 'vue';
import { ElMessage, ElMessageBox, type FormInstance, type FormRules } from 'element-plus';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import XinyiIdInput from '/@/components/xinyi/XinyiIdInput.vue';
import { adminApi, type XinyiId, type XinyiTrainingPlan } from '/@/api/xinyi';

const loading = ref(false);
const saving = ref(false);
const visible = ref(false);
const rows = ref<XinyiTrainingPlan[]>([]);
const total = ref(0);
const formRef = ref<FormInstance>();
const query = reactive({
	page: 1,
	pageSize: 20,
	projectId: undefined as XinyiId | undefined,
	participantId: undefined as XinyiId | undefined,
	keyword: '',
});
const form = reactive<XinyiTrainingPlan>({ id: 0, name: '', projectId: null, participantId: null, startDate: '', endDate: '', isEnabled: true });
const rules: FormRules = {
	name: [{ required: true, message: '请输入计划名称', trigger: 'blur' }],
	projectId: [{ required: true, message: '请输入项目ID', trigger: 'change' }],
	startDate: [{ required: true, message: '请选择开始日期', trigger: 'change' }],
	endDate: [{ required: true, message: '请选择结束日期', trigger: 'change' }],
};

const normalize = () => ({
	...query,
	projectId: query.projectId ?? null,
	participantId: query.participantId ?? null,
});

const resetForm = (row?: XinyiTrainingPlan) => {
	Object.assign(
		form,
		row ?? {
			id: 0,
			name: '',
			projectId: query.projectId ?? null,
			participantId: query.participantId ?? null,
			startDate: '',
			endDate: '',
			isEnabled: true,
		}
	);
};

const load = async () => {
	loading.value = true;
	try {
		const page = await adminApi.trainingPlanPage(normalize());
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

const open = (row?: XinyiTrainingPlan) => {
	resetForm(row);
	visible.value = true;
};

const save = async () => {
	await formRef.value?.validate();
	if (form.startDate && form.endDate && form.startDate > form.endDate) {
		ElMessage.warning('结束日期不能早于开始日期');
		return;
	}
	saving.value = true;
	try {
		await adminApi.saveTrainingPlan({ ...form, participantId: form.participantId ?? null });
		ElMessage.success('训练计划已保存');
		visible.value = false;
		await load();
	} finally {
		saving.value = false;
	}
};

const remove = async (row: XinyiTrainingPlan) => {
	if (!row.id) return;
	await ElMessageBox.confirm(`确认删除训练计划「${row.name}」？计划明细会一并删除。`, '删除确认', { type: 'warning' });
	await adminApi.deleteTrainingPlan(row.id);
	ElMessage.success('已删除训练计划');
	await load();
};

onMounted(load);
</script>

<style scoped>
.mt16 {
	margin-top: 16px;
}

.query-input {
	width: 180px;
}

.small-filter {
	width: 120px;
}

.xy-pager {
	margin-top: 12px;
	justify-content: flex-end;
}
</style>
