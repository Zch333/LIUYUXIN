<template>
	<XinyiSection title="学校管理" subtitle="管理学校中心与数据权限归属。">
		<template #actions>
			<el-button v-auth="'xinyi:admin:school'" type="primary" icon="ele-Plus" @click="openDialog()">新增学校</el-button>
		</template>

		<el-form :inline="true" :model="query" class="xy-search">
			<el-form-item label="学校名称">
				<el-input v-model="query.keyword" placeholder="名称/编码" clearable @keyup.enter="reload" />
			</el-form-item>
			<el-form-item>
				<el-button type="primary" icon="ele-Search" @click="reload">查询</el-button>
			</el-form-item>
		</el-form>

		<el-table v-loading="loading" :data="rows" border stripe>
			<el-table-column prop="name" label="学校名称" min-width="160" />
			<el-table-column prop="code" label="编码" width="140" />
			<el-table-column prop="contactName" label="联系人" width="120" />
			<el-table-column prop="contactPhone" label="联系电话" width="140" />
			<el-table-column prop="classCount" label="班级数" width="90" align="center" />
			<el-table-column prop="remark" label="备注" min-width="160" show-overflow-tooltip />
			<el-table-column label="操作" width="160" fixed="right">
				<template #default="{ row }">
					<el-button v-auth="'xinyi:admin:school'" link type="primary" @click="openDialog(row)">编辑</el-button>
					<el-button v-auth="'xinyi:admin:school'" link type="danger" @click="remove(row)">删除</el-button>
				</template>
			</el-table-column>
		</el-table>

		<el-pagination
			class="xy-pager"
			background
			layout="total, prev, pager, next, sizes"
			:total="total"
			:current-page="query.page"
			:page-size="query.pageSize"
			:page-sizes="[10, 20, 50]"
			@current-change="onPage"
			@size-change="onSize"
		/>

		<el-dialog v-model="visible" :title="form.id ? '编辑学校' : '新增学校'" width="520px">
			<el-form ref="formRef" :model="form" :rules="rules" label-width="92px">
				<el-form-item label="学校名称" prop="name"><el-input v-model="form.name" maxlength="128" /></el-form-item>
				<el-form-item label="学校编码" prop="code"><el-input v-model="form.code" maxlength="64" :disabled="!!form.id" /></el-form-item>
				<el-form-item label="联系人"><el-input v-model="form.contactName" maxlength="64" /></el-form-item>
				<el-form-item label="联系电话"><el-input v-model="form.contactPhone" maxlength="32" /></el-form-item>
				<el-form-item label="备注"><el-input v-model="form.remark" type="textarea" :rows="2" maxlength="256" /></el-form-item>
			</el-form>
			<template #footer>
				<el-button @click="visible = false">取消</el-button>
				<el-button v-auth="'xinyi:admin:school'" type="primary" :loading="saving" @click="save">保存</el-button>
			</template>
		</el-dialog>
	</XinyiSection>
</template>

<script lang="ts" setup name="xinyiAdminSchool">
import { onMounted, reactive, ref } from 'vue';
import { ElMessage, ElMessageBox, type FormInstance, type FormRules } from 'element-plus';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import { xinyiApi, type XinyiSchool } from '/@/api/xinyi';

const loading = ref(false);
const saving = ref(false);
const rows = ref<XinyiSchool[]>([]);
const total = ref(0);
const visible = ref(false);
const formRef = ref<FormInstance>();
const query = reactive({ page: 1, pageSize: 20, keyword: '' });
const form = reactive<XinyiSchool>({ id: 0, name: '', code: '', contactName: '', contactPhone: '', remark: '' });
const rules: FormRules = {
	name: [{ required: true, message: '请输入学校名称', trigger: 'blur' }],
	code: [{ required: true, message: '请输入学校编码', trigger: 'blur' }],
};

const load = async () => {
	loading.value = true;
	try {
		const res = await xinyiApi.schoolPage({ page: query.page, pageSize: query.pageSize, keyword: query.keyword });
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
const onSize = (s: number) => {
	query.pageSize = s;
	query.page = 1;
	load();
};

const openDialog = (row?: XinyiSchool) => {
	Object.assign(form, { id: 0, name: '', code: '', contactName: '', contactPhone: '', remark: '' }, row ?? {});
	visible.value = true;
};

const save = async () => {
	await formRef.value?.validate();
	saving.value = true;
	try {
		await xinyiApi.saveSchool(form);
		ElMessage.success('保存成功');
		visible.value = false;
		await load();
	} finally {
		saving.value = false;
	}
};

const remove = async (row: XinyiSchool) => {
	await ElMessageBox.confirm(`确认删除学校「${row.name}」？`, '提示', { type: 'warning' });
	await xinyiApi.deleteSchool(row.id);
	ElMessage.success('删除成功');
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
