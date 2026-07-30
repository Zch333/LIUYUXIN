<template>
	<XinyiSection title="刺激材料" subtitle="维护训练任务使用的词、图、句子等刺激材料，材料内容不写死在训练页面。">
		<template #actions>
			<XinyiIdInput v-model="query.taskId" clearable placeholder="任务ID" class="task-filter" @change="reload" />
			<el-input v-model="query.keyword" clearable placeholder="内容/类型" class="query-input" @keyup.enter="reload" />
			<el-button v-auth="'xinyi:admin:stimulus:page'" icon="ele-Search" @click="reload">查询</el-button>
			<el-button v-auth="'xinyi:admin:stimulus'" type="primary" icon="ele-Plus" @click="open()">新增材料</el-button>
		</template>

		<el-table v-loading="loading" :data="rows" border stripe>
			<el-table-column prop="taskId" label="任务ID" width="100" />
			<el-table-column prop="materialType" label="类型" width="130" />
			<el-table-column prop="content" label="刺激内容" min-width="260" show-overflow-tooltip />
			<el-table-column prop="valence" label="效价" width="120" />
			<el-table-column label="启用" width="90">
				<template #default="{ row }">
					<el-tag :type="row.isEnabled ? 'success' : 'info'">{{ row.isEnabled ? '启用' : '停用' }}</el-tag>
				</template>
			</el-table-column>
			<el-table-column label="操作" width="150" fixed="right">
				<template #default="{ row }">
					<el-button v-auth="'xinyi:admin:stimulus'" link type="primary" @click="open(row)">编辑</el-button>
					<el-button v-auth="'xinyi:admin:stimulus'" link type="danger" @click="remove(row)">删除</el-button>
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

		<el-dialog v-model="visible" :title="form.id ? '编辑材料' : '新增材料'" width="680px" :close-on-click-modal="false">
			<el-form ref="formRef" :model="form" :rules="rules" label-width="88px">
				<el-form-item label="任务ID" prop="taskId"><XinyiIdInput v-model="form.taskId" /></el-form-item>
				<el-form-item label="类型" prop="materialType">
					<el-select v-model="form.materialType" filterable allow-create default-first-option>
						<el-option label="词语 word" value="word" />
						<el-option label="图片 image" value="image" />
						<el-option label="句子 sentence" value="sentence" />
						<el-option label="位置 position" value="position" />
					</el-select>
				</el-form-item>
				<el-form-item label="效价" prop="valence">
					<el-select v-model="form.valence" filterable allow-create default-first-option>
						<el-option label="积极 positive" value="positive" />
						<el-option label="中性 neutral" value="neutral" />
						<el-option label="消极 negative" value="negative" />
					</el-select>
				</el-form-item>
				<el-form-item label="内容" prop="content"><el-input v-model="form.content" type="textarea" :rows="5" maxlength="1000" show-word-limit /></el-form-item>
				<el-form-item label="启用"><el-switch v-model="form.isEnabled" /></el-form-item>
			</el-form>
			<template #footer>
				<el-button @click="visible = false">取消</el-button>
				<el-button v-auth="'xinyi:admin:stimulus'" type="primary" :loading="saving" @click="save">保存</el-button>
			</template>
		</el-dialog>
	</XinyiSection>
</template>

<script lang="ts" setup name="xinyiAdminStimulus">
import { onMounted, reactive, ref } from 'vue';
import { ElMessage, ElMessageBox, type FormInstance, type FormRules } from 'element-plus';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import XinyiIdInput from '/@/components/xinyi/XinyiIdInput.vue';
import { adminApi, type XinyiId, type XinyiStimulus } from '/@/api/xinyi';
import { requireLosslessXinyiId } from '/@/utils/xinyi-id';

const loading = ref(false);
const saving = ref(false);
const visible = ref(false);
const rows = ref<XinyiStimulus[]>([]);
const total = ref(0);
const formRef = ref<FormInstance>();
const query = reactive({ page: 1, pageSize: 20, taskId: undefined as XinyiId | undefined, keyword: '' });
type StimulusForm = Omit<XinyiStimulus, 'taskId'> & { taskId?: XinyiId };
const form = reactive<StimulusForm>({ id: 0, taskId: undefined, materialType: 'word', content: '', valence: 'neutral', isEnabled: true });
const rules: FormRules = {
	taskId: [{ required: true, message: '请选择训练任务', trigger: 'change' }],
	materialType: [{ required: true, message: '请选择材料类型', trigger: 'change' }],
	content: [{ required: true, message: '请输入刺激内容', trigger: 'blur' }],
};

const resetForm = (row?: XinyiStimulus) => {
	Object.assign(form, row ?? { id: 0, taskId: query.taskId, materialType: 'word', content: '', valence: 'neutral', isEnabled: true });
};

const load = async () => {
	loading.value = true;
	try {
		const page = await adminApi.stimulusPage({ ...query, taskId: query.taskId ?? null });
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

const open = (row?: XinyiStimulus) => {
	resetForm(row);
	visible.value = true;
};

const save = async () => {
	await formRef.value?.validate();
	const taskId = requireLosslessXinyiId(form.taskId, 'taskId');
	saving.value = true;
	try {
		await adminApi.saveStimulus({ ...form, taskId });
		ElMessage.success('刺激材料已保存');
		visible.value = false;
		await load();
	} finally {
		saving.value = false;
	}
};

const remove = async (row: XinyiStimulus) => {
	if (!row.id) return;
	await ElMessageBox.confirm(`确认删除刺激材料「${row.content}」？已产生训练试次的材料后端会拒绝删除。`, '删除确认', { type: 'warning' });
	await adminApi.deleteStimulus(row.id);
	ElMessage.success('已删除刺激材料');
	await load();
};

onMounted(load);
</script>

<style scoped>
.query-input {
	width: 180px;
}

.task-filter {
	width: 120px;
}

.xy-pager {
	margin-top: 12px;
	justify-content: flex-end;
}
</style>
