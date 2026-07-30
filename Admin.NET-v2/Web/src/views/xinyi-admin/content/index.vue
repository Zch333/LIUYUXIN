<template>
	<XinyiSection title="内容管理" subtitle="维护对照组科普内容、项目说明和温和提示文案，避免把内容散落在页面里。">
		<template #actions>
			<XinyiIdInput v-model="query.projectId" clearable placeholder="项目ID" />
			<el-input v-model="query.keyword" clearable placeholder="标题/正文" class="query-input" @keyup.enter="reload" />
			<el-button v-auth="'xinyi:admin:content:page'" icon="ele-Search" @click="reload">查询</el-button>
			<el-button v-auth="'xinyi:admin:content'" type="primary" icon="ele-Plus" @click="open()">新增内容</el-button>
		</template>

		<el-table v-loading="loading" :data="rows" border stripe>
			<el-table-column prop="projectId" label="项目ID" width="100" />
			<el-table-column prop="title" label="标题" min-width="180" />
			<el-table-column prop="content" label="内容" min-width="300" show-overflow-tooltip />
			<el-table-column label="启用" width="90">
				<template #default="{ row }">
					<el-tag :type="row.isEnabled ? 'success' : 'info'">{{ row.isEnabled ? '启用' : '停用' }}</el-tag>
				</template>
			</el-table-column>
			<el-table-column label="操作" width="150" fixed="right">
				<template #default="{ row }">
					<el-button v-auth="'xinyi:admin:content'" link type="primary" @click="open(row)">编辑</el-button>
					<el-button v-auth="'xinyi:admin:content'" link type="danger" @click="remove(row)">删除</el-button>
				</template>
			</el-table-column>
		</el-table>

		<el-pagination class="xy-pager" background layout="total, prev, pager, next" :total="total" :current-page="query.page" :page-size="query.pageSize" @current-change="onPage" />

		<el-dialog v-model="visible" :title="form.id ? '编辑内容' : '新增内容'" width="720px">
			<el-form ref="formRef" :model="form" :rules="rules" label-width="86px">
				<el-form-item label="项目ID" prop="projectId"><XinyiIdInput v-model="form.projectId" /></el-form-item>
				<el-form-item label="标题" prop="title"><el-input v-model="form.title" maxlength="128" /></el-form-item>
				<el-form-item label="内容" prop="content"><el-input v-model="form.content" type="textarea" :rows="10" /></el-form-item>
				<el-form-item label="启用"><el-switch v-model="form.isEnabled" /></el-form-item>
			</el-form>
			<template #footer>
				<el-button @click="visible = false">取消</el-button>
				<el-button v-auth="'xinyi:admin:content'" type="primary" :loading="saving" @click="save">保存</el-button>
			</template>
		</el-dialog>
	</XinyiSection>
</template>

<script lang="ts" setup name="xinyiAdminContent">
import { onMounted, reactive, ref } from 'vue';
import { ElMessage, ElMessageBox, type FormInstance, type FormRules } from 'element-plus';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import XinyiIdInput from '/@/components/xinyi/XinyiIdInput.vue';
import { adminApi, type XinyiControlContent, type XinyiId } from '/@/api/xinyi';

const loading = ref(false);
const saving = ref(false);
const visible = ref(false);
const rows = ref<XinyiControlContent[]>([]);
const total = ref(0);
const formRef = ref<FormInstance>();
const query = reactive({ page: 1, pageSize: 20, projectId: null as XinyiId | null, keyword: '' });
const form = reactive<XinyiControlContent>({ id: 0, projectId: null, title: '', content: '', isEnabled: true });
const rules: FormRules = {
	projectId: [{ required: true, message: '请输入项目ID', trigger: 'change' }],
	title: [{ required: true, message: '请输入标题', trigger: 'blur' }],
	content: [{ required: true, message: '请输入内容', trigger: 'blur' }],
};

const load = async () => {
	loading.value = true;
	try {
		const page = await adminApi.controlContentPage({ ...query, projectId: query.projectId ?? undefined });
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

const open = (row?: XinyiControlContent) => {
	Object.assign(form, { id: 0, projectId: query.projectId ?? null, title: '', content: '', isEnabled: true }, row ?? {});
	visible.value = true;
};

const save = async () => {
	await formRef.value?.validate();
	saving.value = true;
	try {
		await adminApi.saveControlContent({ ...form });
		ElMessage.success('内容已保存');
		visible.value = false;
		await load();
	} finally {
		saving.value = false;
	}
};

const remove = async (row: XinyiControlContent) => {
	await ElMessageBox.confirm(`确认删除内容「${row.title}」？`, '删除内容', { type: 'warning' });
	await adminApi.deleteControlContent(row.id!);
	ElMessage.success('内容已删除');
	await load();
};

onMounted(load);
</script>

<style scoped>
.query-input {
	width: 220px;
}
.xy-pager {
	margin-top: 12px;
	justify-content: flex-end;
}
</style>
