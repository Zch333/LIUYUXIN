<template>
	<XinyiSection title="年级班级" subtitle="维护学校、年级、班级与教师归属。">
		<template #actions>
			<el-button v-auth="'xinyi:admin:class'" type="primary" icon="ele-Plus" @click="openDialog()">新增班级</el-button>
		</template>

		<el-form :inline="true" :model="query" class="xy-search">
			<el-form-item label="学校">
				<el-select v-model="query.schoolId" placeholder="全部学校" clearable filterable style="width: 200px" @change="reload">
					<el-option v-for="s in schools" :key="s.id" :label="s.name" :value="s.id" />
				</el-select>
			</el-form-item>
			<el-form-item label="班级">
				<el-input v-model="query.keyword" placeholder="班级名称" clearable @keyup.enter="reload" />
			</el-form-item>
			<el-form-item>
				<el-button v-auth="'xinyi:admin:class:page'" type="primary" icon="ele-Search" @click="reload">查询</el-button>
			</el-form-item>
		</el-form>

		<el-table v-loading="loading" :data="rows" border stripe>
			<el-table-column label="学校" min-width="140">
				<template #default="{ row }">{{ schoolName(row.schoolId) }}</template>
			</el-table-column>
			<el-table-column prop="name" label="班级" min-width="120" />
			<el-table-column prop="teacherName" label="心理教师" width="120" />
			<el-table-column prop="advisorName" label="班主任" width="120" />
			<el-table-column prop="participantCount" label="学生数" width="90" align="center" />
			<el-table-column label="操作" width="160" fixed="right">
				<template #default="{ row }">
					<el-button v-auth="'xinyi:admin:class'" link type="primary" @click="openDialog(row)">编辑</el-button>
					<el-button v-auth="'xinyi:admin:class'" link type="danger" @click="remove(row)">删除</el-button>
				</template>
			</el-table-column>
		</el-table>

		<el-pagination class="xy-pager" background layout="total, prev, pager, next" :total="total" :current-page="query.page" :page-size="query.pageSize" @current-change="onPage" />

		<el-dialog v-model="visible" :title="form.id ? '编辑班级' : '新增班级'" width="520px">
			<el-form ref="formRef" :model="form" :rules="rules" label-width="92px">
				<el-form-item label="所属学校" prop="schoolId">
					<el-select v-model="form.schoolId" placeholder="请选择学校" filterable style="width: 100%">
						<el-option v-for="s in schools" :key="s.id" :label="s.name" :value="s.id" />
					</el-select>
				</el-form-item>
				<el-form-item label="班级名称" prop="name"><el-input v-model="form.name" maxlength="64" /></el-form-item>
				<el-form-item label="心理教师">
					<el-select v-model="form.teacherUserId" clearable filterable remote reserve-keyword placeholder="输入姓名/账号搜索" :remote-method="searchUsers" style="width: 100%">
						<el-option v-for="u in userOptions" :key="u.id" :label="u.displayName" :value="u.id" />
					</el-select>
				</el-form-item>
				<el-form-item label="班主任">
					<el-select v-model="form.advisorUserId" clearable filterable remote reserve-keyword placeholder="输入姓名/账号搜索" :remote-method="searchUsers" style="width: 100%">
						<el-option v-for="u in userOptions" :key="u.id" :label="u.displayName" :value="u.id" />
					</el-select>
				</el-form-item>
			</el-form>
			<template #footer>
				<el-button @click="visible = false">取消</el-button>
				<el-button v-auth="'xinyi:admin:class'" type="primary" :loading="saving" @click="save">保存</el-button>
			</template>
		</el-dialog>
	</XinyiSection>
</template>

<script lang="ts" setup name="xinyiAdminGradeClass">
import { onMounted, reactive, ref } from 'vue';
import { storeToRefs } from 'pinia';
import { ElMessage, ElMessageBox, type FormInstance, type FormRules } from 'element-plus';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import { adminApi, type XinyiClass, type XinyiId } from '/@/api/xinyi';
import { useXinyiAdminStore } from '/@/stores/xinyiAdmin';
import { sameLosslessXinyiId } from '/@/utils/xinyi-id';

const adminStore = useXinyiAdminStore();
const { schools, userOptions } = storeToRefs(adminStore);
const loading = ref(false);
const saving = ref(false);
const rows = ref<XinyiClass[]>([]);
const total = ref(0);
const visible = ref(false);
const formRef = ref<FormInstance>();
const query = reactive({ page: 1, pageSize: 20, schoolId: null as XinyiId | null, keyword: '' });
const form = reactive<XinyiClass>({ id: 0, schoolId: 0, name: '', teacherUserId: null, advisorUserId: null });
const rules: FormRules = {
	schoolId: [{ required: true, message: '请选择学校', trigger: 'change' }],
	name: [{ required: true, message: '请输入班级名称', trigger: 'blur' }],
};

const schoolName = (id: XinyiId) => schools.value.find((school) => sameLosslessXinyiId(school.id, id))?.name ?? id;

const load = async () => {
	loading.value = true;
	try {
		const res = await adminApi.classPage({ page: query.page, pageSize: query.pageSize, schoolId: query.schoolId ?? null, keyword: query.keyword });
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

const searchUsers = (keyword: string) => adminStore.loadUserOptions(keyword);

const openDialog = async (row?: XinyiClass) => {
	await adminStore.loadUserOptions();
	Object.assign(form, { id: 0, schoolId: query.schoolId ?? schools.value[0]?.id ?? 0, name: '', teacherUserId: null, advisorUserId: null }, row ?? {});
	visible.value = true;
};

const save = async () => {
	await formRef.value?.validate();
	saving.value = true;
	try {
		await adminApi.saveClass({
			...form,
			teacherUserId: form.teacherUserId ?? null,
			advisorUserId: form.advisorUserId ?? null,
		});
		ElMessage.success('班级已保存');
		visible.value = false;
		await load();
	} finally {
		saving.value = false;
	}
};

const remove = async (row: XinyiClass) => {
	await ElMessageBox.confirm(`确认删除班级「${row.name}」？已有学生关联时系统会拒绝删除。`, '删除班级', { type: 'warning' });
	await adminApi.deleteClass(row.id);
	ElMessage.success('班级已删除');
	await load();
};

onMounted(async () => {
	await adminStore.loadSchools();
	await load();
});
</script>

<style scoped>
.xy-pager {
	margin-top: 12px;
	justify-content: flex-end;
}
</style>
