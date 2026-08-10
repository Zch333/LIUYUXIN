<template>
	<XinyiSection title="训练任务" subtitle="任务参数与难度规则使用 JSON 配置，避免硬编码。">
		<template #actions>
			<el-button v-auth="'xinyi:admin:task'" type="primary" icon="ele-Plus" @click="openDialog()">新增任务</el-button>
		</template>

		<el-form :inline="true" :model="query" class="xy-search">
			<el-form-item label="任务">
				<el-input v-model="query.keyword" placeholder="任务名称" clearable @keyup.enter="reload" />
			</el-form-item>
			<el-form-item>
				<el-button type="primary" icon="ele-Search" @click="reload">查询</el-button>
			</el-form-item>
		</el-form>

		<el-table v-loading="loading" :data="rows" border stripe>
			<el-table-column prop="name" label="任务名称" min-width="160" />
			<el-table-column label="类型" width="120">
				<template #default="{ row }">{{ taskTypeText(row.taskType) }}</template>
			</el-table-column>
			<el-table-column prop="version" label="版本" width="100" />
			<el-table-column label="启用" width="90" align="center">
				<template #default="{ row }"
					><el-tag :type="row.isEnabled ? 'success' : 'info'">{{ row.isEnabled ? '启用' : '停用' }}</el-tag></template
				>
			</el-table-column>
			<el-table-column label="操作" width="150" fixed="right">
				<template #default="{ row }">
					<el-button v-auth="'xinyi:admin:task'" link type="primary" @click="openDialog(row)">编辑</el-button>
					<el-button v-auth="'xinyi:admin:task'" link type="danger" @click="remove(row)">删除</el-button>
				</template>
			</el-table-column>
		</el-table>

		<el-pagination class="xy-pager" background layout="total, prev, pager, next" :total="total" :current-page="query.page" :page-size="query.pageSize" @current-change="onPage" />

		<el-dialog v-model="visible" :title="form.id ? '编辑训练任务' : '新增训练任务'" width="640px">
			<el-form ref="formRef" :model="form" :rules="rules" label-width="100px">
				<el-form-item label="任务名称" prop="name"><el-input v-model="form.name" maxlength="128" /></el-form-item>
				<el-form-item label="任务类型" prop="taskType">
					<el-select v-model="form.taskType" style="width: 100%">
						<el-option v-for="t in taskTypes" :key="t.value" :label="t.label" :value="t.value" />
					</el-select>
				</el-form-item>
				<el-form-item label="版本号"><el-input v-model="form.version" maxlength="32" placeholder="如 v1.0" /></el-form-item>
				<el-form-item label="任务参数JSON">
					<el-input v-model="form.paramsJson" type="textarea" :rows="4" placeholder='{"totalTrials":20,"stimulusMs":500,"responseWindowMs":2000}' />
				</el-form-item>
				<el-form-item label="难度规则JSON">
					<el-input v-model="form.difficultyRuleJson" type="textarea" :rows="4" placeholder='{"upRate":0.8,"downRate":0.5,"min":1,"max":3}' />
				</el-form-item>
				<el-form-item label="是否启用"><el-switch v-model="form.isEnabled" /></el-form-item>
			</el-form>
			<template #footer>
				<el-button @click="visible = false">取消</el-button>
				<el-button v-auth="'xinyi:admin:task'" type="primary" :loading="saving" @click="save">保存</el-button>
			</template>
		</el-dialog>
	</XinyiSection>
</template>

<script lang="ts" setup name="xinyiAdminTask">
import { onMounted, reactive, ref } from 'vue';
import { ElMessage, ElMessageBox, type FormInstance, type FormRules } from 'element-plus';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import { xinyiApi, type XinyiTask } from '/@/api/xinyi';

// 任务类型与后端 XyTaskTypeEnum 对齐
const taskTypes = [
	{ label: 'N-back', value: 1 },
	{ label: '情绪Stroop', value: 2 },
	{ label: '空间导航', value: 3 },
	{ label: '数字倒背', value: 4 },
	{ label: '情绪日志', value: 5 },
	{ label: '主动对照阅读', value: 6 },
];
const taskTypeText = (v: number) => taskTypes.find((t) => t.value === v)?.label ?? v;

const loading = ref(false);
const saving = ref(false);
const rows = ref<XinyiTask[]>([]);
const total = ref(0);
const visible = ref(false);
const formRef = ref<FormInstance>();
const query = reactive({ page: 1, pageSize: 20, keyword: '' });
const form = reactive<XinyiTask>({ id: 0, name: '', taskType: 1, version: 'v1.0', paramsJson: '{"totalTrials":20}', difficultyRuleJson: '{}', isEnabled: true });
const rules: FormRules = {
	name: [{ required: true, message: '请输入任务名称', trigger: 'blur' }],
	taskType: [{ required: true, message: '请选择任务类型', trigger: 'change' }],
};

const load = async () => {
	loading.value = true;
	try {
		const res = await xinyiApi.taskPage({ page: query.page, pageSize: query.pageSize, keyword: query.keyword });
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

const openDialog = (row?: XinyiTask) => {
	Object.assign(form, { id: 0, name: '', taskType: 1, version: 'v1.0', paramsJson: '{"totalTrials":20}', difficultyRuleJson: '{}', isEnabled: true }, row ?? {});
	visible.value = true;
};

const remove = async (row: XinyiTask) => {
	if (!row.id) return;
	await ElMessageBox.confirm(`确认删除训练任务「${row.name}」？已有训练数据或计划引用时系统会拒绝删除。`, '删除任务', { type: 'warning' });
	await xinyiApi.deleteTask(row.id);
	ElMessage.success('任务已删除');
	await load();
};

const validateJson = (text: string, label: string) => {
	if (!text) return;
	try {
		JSON.parse(text);
	} catch {
		throw new Error(`${label} 不是合法 JSON`);
	}
};
const save = async () => {
	await formRef.value?.validate();
	try {
		validateJson(form.paramsJson, '任务参数JSON');
		validateJson(form.difficultyRuleJson, '难度规则JSON');
	} catch (error: unknown) {
		ElMessage.error(error instanceof Error ? error.message : 'JSON 配置校验失败');
		return;
	}
	saving.value = true;
	try {
		await xinyiApi.saveTask(form);
		ElMessage.success('任务已保存');
		visible.value = false;
		await load();
	} finally {
		saving.value = false;
	}
};

onMounted(load);
</script>

<style scoped>
.xy-pager {
	margin-top: 12px;
	justify-content: flex-end;
}
</style>
