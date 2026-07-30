<template>
	<div>
		<el-alert
			type="info"
			:closable="false"
			show-icon
			title="普通系统用户管理只创建候选账号；必须在此补齐项目、学校、班级和被试档案后才能进入学生端。"
		/>
		<div class="candidate-toolbar">
			<el-input v-model="query.keyword" clearable placeholder="账号或姓名" @keyup.enter="loadCandidates" />
			<el-button icon="ele-Search" @click="loadCandidates">查询候选账号</el-button>
		</div>
		<el-table v-loading="loading" :data="candidates" border highlight-current-row @current-change="selectCandidate">
			<el-table-column type="index" label="序号" width="70" />
			<el-table-column prop="account" label="账号" min-width="160" />
			<el-table-column prop="realName" label="姓名" min-width="120" />
			<el-table-column label="操作" width="90">
				<template #default="{ row }">
					<el-button link type="primary" @click="selectCandidate(row)">选择</el-button>
				</template>
			</el-table-column>
		</el-table>
		<el-pagination
			class="candidate-pager"
			background
			layout="total, prev, pager, next"
			:total="total"
			:current-page="query.page"
			:page-size="query.pageSize"
			@current-change="changePage"
		/>

		<el-form ref="formRef" :model="form" :rules="rules" label-width="110px" class="candidate-form">
			<el-form-item label="候选账号" prop="userId">
				<el-input :model-value="selectedLabel" readonly placeholder="请从上表选择候选账号" />
			</el-form-item>
			<el-form-item label="研究项目" prop="projectId">
				<el-select v-model="form.projectId" filterable placeholder="选择研究项目" @change="onProjectChange">
					<el-option v-for="item in projects" :key="item.id" :label="`${item.name}（${item.code ?? '-'}）`" :value="item.id" />
				</el-select>
			</el-form-item>
			<el-form-item label="学校/班级" required>
				<el-form-item prop="schoolId">
					<el-select v-model="form.schoolId" filterable placeholder="选择学校" @change="onSchoolChange">
						<el-option v-for="item in schools" :key="item.id" :label="item.name" :value="item.id" />
					</el-select>
				</el-form-item>
				<el-form-item prop="classId">
					<el-select v-model="form.classId" filterable placeholder="选择班级">
						<el-option v-for="item in filteredClasses" :key="item.id" :label="item.name" :value="item.id" />
					</el-select>
				</el-form-item>
			</el-form-item>
			<el-form-item label="被试编号"><el-input v-model="form.participantNo" maxlength="64" placeholder="留空则自动生成" /></el-form-item>
			<el-form-item label="年级" prop="gradeName">
				<el-select v-model="form.gradeName" filterable placeholder="选择年级">
					<el-option v-for="item in gradeOptions" :key="item" :label="item" :value="item" />
				</el-select>
			</el-form-item>
			<el-form-item label="性别" prop="gender">
				<el-select v-model="form.gender" placeholder="选择性别">
					<el-option label="男" value="男" />
					<el-option label="女" value="女" />
					<el-option label="未采集" value="未采集" />
				</el-select>
			</el-form-item>
			<el-form-item label="年龄段" prop="ageRange">
				<el-select v-model="form.ageRange" placeholder="选择年龄段">
					<el-option v-for="item in ageRangeOptions" :key="item" :label="item" :value="item" />
				</el-select>
			</el-form-item>
			<el-form-item label="未成年人"><el-switch v-model="form.isMinor" /></el-form-item>
			<el-button type="primary" v-auth="'xinyi:admin:account:create'" @click="submit">关联账号并检查就绪状态</el-button>
		</el-form>
	</div>
</template>

<script lang="ts" setup>
import { computed, onMounted, reactive, ref } from 'vue';
import { ElMessage, type FormInstance, type FormRules } from 'element-plus';
import {
	adminApi,
	type XinyiAccountOption,
	type XinyiAccountReadiness,
	type XinyiId,
	type XinyiLinkStudentAccountInput,
	type XinyiStudentAccountCandidate,
} from '/@/api/xinyi';
import { sameLosslessXinyiId } from '/@/utils/xinyi-id';

const props = defineProps<{ projects: XinyiAccountOption[]; schools: XinyiAccountOption[]; classes: XinyiAccountOption[] }>();
const emit = defineEmits<{ linked: [readiness: XinyiAccountReadiness] }>();
const formRef = ref<FormInstance>();
const candidates = ref<XinyiStudentAccountCandidate[]>([]);
const selected = ref<XinyiStudentAccountCandidate | null>(null);
const loading = ref(false);
const total = ref(0);
const query = reactive({ page: 1, pageSize: 10, keyword: '' });
const form = reactive<XinyiLinkStudentAccountInput>({
	userId: null,
	projectId: null,
	schoolId: null,
	classId: null,
	participantNo: '',
	gradeName: '',
	gender: '',
	ageRange: '',
	isMinor: true,
});
const rules: FormRules<XinyiLinkStudentAccountInput> = {
	userId: [{ required: true, message: '请选择候选账号', trigger: 'change' }],
	projectId: [{ required: true, message: '请选择研究项目', trigger: 'change' }],
	schoolId: [{ required: true, message: '请选择学校', trigger: 'change' }],
	classId: [{ required: true, message: '请选择班级', trigger: 'change' }],
	gradeName: [{ required: true, message: '请选择年级', trigger: 'change' }],
	gender: [{ required: true, message: '请选择性别', trigger: 'change' }],
	ageRange: [{ required: true, message: '请选择年龄段', trigger: 'change' }],
};
const gradeOptions = ['七年级', '八年级', '九年级', '高一', '高二', '高三'];
const ageRangeOptions = ['12-13岁', '14-15岁', '16-17岁', '18岁及以上'];
const selectedLabel = computed(() => (selected.value ? `${selected.value.account} / ${selected.value.realName}` : ''));
const filteredClasses = computed(() =>
	form.schoolId ? props.classes.filter((item) => sameLosslessXinyiId(item.parentId, form.schoolId)) : [],
);

const loadCandidates = async () => {
	loading.value = true;
	try {
		const result = await adminApi.candidateAccountPage(query);
		candidates.value = result?.items ?? [];
		total.value = result?.total ?? 0;
	} finally {
		loading.value = false;
	}
};
const changePage = (page: number) => {
	query.page = page;
	loadCandidates();
};
const selectCandidate = (row: XinyiStudentAccountCandidate) => {
	selected.value = row;
	form.userId = row.userId;
};
const onProjectChange = (projectId: XinyiId) => {
	const project = props.projects.find((item) => sameLosslessXinyiId(item.id, projectId));
	form.classId = null;
	form.schoolId = project?.parentId ?? null;
};
const onSchoolChange = () => {
	form.classId = null;
};
const submit = async () => {
	if (!(await formRef.value?.validate())) return;
	const result = await adminApi.linkAccount(form);
	ElMessage.success('候选账号已关联被试档案');
	emit('linked', result.readiness);
	selected.value = null;
	form.userId = null;
	await loadCandidates();
};

onMounted(loadCandidates);
</script>

<style scoped>
.candidate-toolbar {
	display: flex;
	gap: 8px;
	margin: 12px 0;
}
.candidate-toolbar .el-input {
	max-width: 320px;
}
.candidate-pager {
	margin: 12px 0 20px;
	justify-content: flex-end;
}
.candidate-form {
	max-width: 760px;
}
.candidate-form :deep(.el-select),
.candidate-form :deep(.el-input) {
	width: 280px;
}
</style>
