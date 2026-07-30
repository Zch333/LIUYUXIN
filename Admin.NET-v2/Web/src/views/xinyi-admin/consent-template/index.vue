<template>
	<XinyiSection title="知情同意模板" subtitle="模板必须说明项目目的、数据范围、退出和删除权利、非医疗诊断声明。">
		<template #actions>
			<el-input v-model="query.keyword" clearable placeholder="标题/版本" class="query-input" @keyup.enter="reload" />
			<el-button v-auth="'xinyi:admin:consent-template:page'" icon="ele-Search" @click="reload">查询</el-button>
			<el-button v-auth="'xinyi:admin:consent-template'" type="primary" icon="ele-Plus" @click="open()">新增模板</el-button>
		</template>

		<el-table v-loading="loading" :data="rows" border stripe>
			<el-table-column prop="title" label="标题" min-width="180" />
			<el-table-column prop="version" label="版本" width="120" />
			<el-table-column prop="contentSummary" label="正文摘要" min-width="260" show-overflow-tooltip />
			<el-table-column label="启用" width="90">
				<template #default="{ row }">
					<el-tag :type="row.isEnabled ? 'success' : 'info'">{{ row.isEnabled ? '启用' : '停用' }}</el-tag>
				</template>
			</el-table-column>
			<el-table-column prop="createTime" label="创建时间" width="180" />
			<el-table-column label="操作" width="150" fixed="right">
				<template #default="{ row }">
					<el-button v-auth="'xinyi:admin:consent-template'" link type="primary" @click="open(row)">编辑</el-button>
					<el-button v-auth="'xinyi:admin:consent-template'" link type="danger" @click="remove(row)">删除</el-button>
				</template>
			</el-table-column>
		</el-table>

		<el-pagination class="xy-pager" background layout="total, prev, pager, next" :total="total" :current-page="query.page" :page-size="query.pageSize" @current-change="onPage" />

		<el-dialog v-model="visible" :title="form.id ? '编辑模板' : '新增模板'" width="760px" :close-on-click-modal="false">
			<el-alert type="info" :closable="false" show-icon title="正文或标题变更时，后端会自动归档旧版本并创建新版本，已签署记录仍指向原版本。" class="form-alert" />
			<el-form ref="formRef" :model="form" :rules="rules" label-width="86px">
				<el-form-item label="标题" prop="title"><el-input v-model="form.title" maxlength="128" /></el-form-item>
				<el-form-item label="版本" prop="version"><el-input v-model="form.version" maxlength="32" placeholder="v1.0" /></el-form-item>
				<el-form-item label="内容" prop="content"><el-input v-model="form.content" type="textarea" :rows="12" /></el-form-item>
				<el-form-item label="启用"><el-switch v-model="form.isEnabled" /></el-form-item>
			</el-form>
			<template #footer>
				<el-button @click="visible = false">取消</el-button>
				<el-button v-auth="'xinyi:admin:consent-template'" type="primary" :loading="saving" @click="save">保存</el-button>
			</template>
		</el-dialog>
	</XinyiSection>
</template>

<script lang="ts" setup name="xinyiAdminConsentTemplate">
import { onMounted, reactive, ref } from 'vue';
import { ElMessage, ElMessageBox, type FormInstance, type FormRules } from 'element-plus';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import { adminApi, type XinyiConsentTemplate } from '/@/api/xinyi';

const loading = ref(false);
const saving = ref(false);
const visible = ref(false);
const rows = ref<XinyiConsentTemplate[]>([]);
const total = ref(0);
const formRef = ref<FormInstance>();
const query = reactive({ page: 1, pageSize: 20, keyword: '' });
const form = reactive<XinyiConsentTemplate>({ id: 0, title: '', version: 'v1.0', content: '', isEnabled: true });
const rules: FormRules = {
	title: [{ required: true, message: '请输入模板标题', trigger: 'blur' }],
	version: [{ required: true, message: '请输入版本号', trigger: 'blur' }],
	content: [{ required: true, message: '请输入模板正文', trigger: 'blur' }],
};

const load = async () => {
	loading.value = true;
	try {
		const page = await adminApi.consentTemplatePage(query);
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

const open = async (row?: XinyiConsentTemplate) => {
	const detail = row?.id ? await adminApi.consentTemplateDetail(row.id) : undefined;
	Object.assign(form, {
		id: detail?.id ?? 0,
		title: detail?.title ?? '',
		version: detail?.version ?? 'v1.0',
		content: detail?.content ?? '',
		isEnabled: detail?.isEnabled ?? true,
	});
	visible.value = true;
};

const save = async () => {
	await formRef.value?.validate();
	saving.value = true;
	try {
		await adminApi.saveConsentTemplate({ ...form });
		ElMessage.success('知情同意模板已保存');
		visible.value = false;
		await load();
	} finally {
		saving.value = false;
	}
};

const remove = async (row: XinyiConsentTemplate) => {
	await ElMessageBox.confirm(`确认删除模板「${row.title}」？已有签署记录时后端会拒绝删除。`, '删除模板', { type: 'warning' });
	await adminApi.deleteConsentTemplate(row.id!);
	ElMessage.success('模板已删除');
	await load();
};

onMounted(load);
</script>

<style scoped>
.query-input {
	width: 220px;
}
.form-alert {
	margin-bottom: 12px;
}
.xy-pager {
	margin-top: 12px;
	justify-content: flex-end;
}
</style>
