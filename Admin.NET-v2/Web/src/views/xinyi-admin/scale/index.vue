<template>
	<XinyiSection title="量表配置" subtitle="量表反馈必须保持非诊断化，题目、选项和分值通过配置维护。">
		<template #actions>
			<el-button v-auth="'xinyi:admin:scale'" type="primary" icon="ele-Plus" @click="openDialog()">新增量表</el-button>
		</template>

		<el-form :inline="true" :model="query" class="xy-search">
			<el-form-item label="量表">
				<el-input v-model="query.keyword" placeholder="名称/编码" clearable @keyup.enter="reload" />
			</el-form-item>
			<el-form-item>
				<el-button type="primary" icon="ele-Search" @click="reload">查询</el-button>
			</el-form-item>
		</el-form>

		<el-table v-loading="loading" :data="rows" border stripe>
			<el-table-column prop="name" label="量表名称" min-width="160" />
			<el-table-column prop="code" label="编码" width="140" />
			<el-table-column prop="version" label="版本" width="100" />
			<el-table-column label="题目数" width="100" align="center">
				<template #default="{ row }">
					<el-button link type="primary" @click="openQuestionDrawer(row)">{{ row.questionCount ?? 0 }}</el-button>
				</template>
			</el-table-column>
			<el-table-column label="启用" width="90" align="center">
				<template #default="{ row }"
					><el-tag :type="row.isEnabled ? 'success' : 'info'">{{ row.isEnabled ? '启用' : '停用' }}</el-tag></template
				>
			</el-table-column>
			<el-table-column label="操作" width="190" fixed="right">
				<template #default="{ row }">
					<el-button v-auth="'xinyi:admin:scale'" link type="primary" @click="openQuestionDrawer(row)">题目</el-button>
					<el-button v-auth="'xinyi:admin:scale'" link type="primary" @click="openDialog(row)">编辑</el-button>
					<el-button v-auth="'xinyi:admin:scale'" link type="danger" @click="removeScale(row)">删除</el-button>
				</template>
			</el-table-column>
		</el-table>

		<el-pagination class="xy-pager" background layout="total, prev, pager, next" :total="total" :current-page="query.page" :page-size="query.pageSize" @current-change="onPage" />

		<el-dialog v-model="visible" :title="form.id ? '编辑量表' : '新增量表'" width="580px">
			<el-form ref="formRef" :model="form" :rules="rules" label-width="100px">
				<el-form-item label="量表名称" prop="name"><el-input v-model="form.name" maxlength="128" /></el-form-item>
				<el-form-item label="量表编码" prop="code"><el-input v-model="form.code" maxlength="64" :disabled="!!form.id" /></el-form-item>
				<el-form-item label="版本号"><el-input v-model="form.version" maxlength="32" placeholder="如 v1.0" /></el-form-item>
				<el-form-item label="计分规则JSON">
					<el-input v-model="form.scoringRuleJson" type="textarea" :rows="3" placeholder='{"dimensions":["anxiety","cognitive"]}' />
				</el-form-item>
				<el-form-item label="是否启用"><el-switch v-model="form.isEnabled" /></el-form-item>
			</el-form>
			<template #footer>
				<el-button @click="visible = false">取消</el-button>
				<el-button v-auth="'xinyi:admin:scale'" type="primary" :loading="saving" @click="save">保存</el-button>
			</template>
		</el-dialog>

		<el-drawer v-model="questionDrawer" :title="`${selectedScale?.name ?? '量表'} - 题目与选项`" size="86%">
			<div class="question-toolbar">
				<el-button v-auth="'xinyi:admin:scale'" type="primary" icon="ele-Plus" :disabled="!selectedScale" @click="openQuestionDialog()">新增题目</el-button>
				<el-button icon="ele-Refresh" :loading="questionLoading" @click="loadQuestions">刷新</el-button>
			</div>

			<el-row :gutter="16">
				<el-col :xs="24" :lg="14">
					<el-table v-loading="questionLoading" :data="questions" border stripe highlight-current-row @current-change="selectQuestion">
						<el-table-column prop="sortNo" label="题号" width="80" />
						<el-table-column prop="questionText" label="题干" min-width="260" show-overflow-tooltip />
						<el-table-column prop="dimension" label="维度" width="120" />
						<el-table-column label="反向" width="80" align="center">
							<template #default="{ row }">{{ row.isReverseScored ? '是' : '否' }}</template>
						</el-table-column>
						<el-table-column prop="optionCount" label="选项" width="80" align="center" />
						<el-table-column label="操作" width="140" fixed="right">
							<template #default="{ row }">
								<el-button v-auth="'xinyi:admin:scale'" link type="primary" @click.stop="openQuestionDialog(row)">编辑</el-button>
								<el-button v-auth="'xinyi:admin:scale'" link type="danger" @click.stop="removeQuestion(row)">删除</el-button>
							</template>
						</el-table-column>
					</el-table>
				</el-col>
				<el-col :xs="24" :lg="10">
					<div class="option-header">
						<strong>{{ selectedQuestion ? `题目 ${selectedQuestion.sortNo} 选项` : '请选择题目' }}</strong>
						<el-button v-auth="'xinyi:admin:scale'" type="primary" link :disabled="!selectedQuestion" @click="openOptionDialog()">新增选项</el-button>
					</div>
					<el-table v-loading="optionLoading" :data="options" border stripe>
						<el-table-column prop="sortNo" label="序号" width="70" />
						<el-table-column prop="optionText" label="选项" min-width="160" show-overflow-tooltip />
						<el-table-column prop="score" label="分值" width="80" />
						<el-table-column label="操作" width="120" fixed="right">
							<template #default="{ row }">
								<el-button v-auth="'xinyi:admin:scale'" link type="primary" @click="openOptionDialog(row)">编辑</el-button>
								<el-button v-auth="'xinyi:admin:scale'" link type="danger" @click="removeOption(row)">删除</el-button>
							</template>
						</el-table-column>
					</el-table>
				</el-col>
			</el-row>
		</el-drawer>

		<el-dialog v-model="questionVisible" :title="questionForm.id ? '编辑题目' : '新增题目'" width="620px">
			<el-form ref="questionFormRef" :model="questionForm" :rules="questionRules" label-width="92px">
				<el-form-item label="题号" prop="sortNo"><el-input-number v-model="questionForm.sortNo" :min="1" controls-position="right" /></el-form-item>
				<el-form-item label="题干" prop="questionText"><el-input v-model="questionForm.questionText" type="textarea" :rows="3" maxlength="512" show-word-limit /></el-form-item>
				<el-form-item label="维度"><el-input v-model="questionForm.dimension" maxlength="64" placeholder="如 anxiety / attention" /></el-form-item>
				<el-form-item label="反向计分"><el-switch v-model="questionForm.isReverseScored" /></el-form-item>
			</el-form>
			<template #footer>
				<el-button @click="questionVisible = false">取消</el-button>
				<el-button v-auth="'xinyi:admin:scale'" type="primary" :loading="savingQuestion" @click="saveQuestion">保存</el-button>
			</template>
		</el-dialog>

		<el-dialog v-model="optionVisible" :title="optionForm.id ? '编辑选项' : '新增选项'" width="520px">
			<el-form ref="optionFormRef" :model="optionForm" :rules="optionRules" label-width="92px">
				<el-form-item label="序号" prop="sortNo"><el-input-number v-model="optionForm.sortNo" :min="1" controls-position="right" /></el-form-item>
				<el-form-item label="选项文本" prop="optionText"><el-input v-model="optionForm.optionText" maxlength="256" show-word-limit /></el-form-item>
				<el-form-item label="分值" prop="score"><el-input-number v-model="optionForm.score" :precision="2" :step="1" controls-position="right" /></el-form-item>
			</el-form>
			<template #footer>
				<el-button @click="optionVisible = false">取消</el-button>
				<el-button v-auth="'xinyi:admin:scale'" type="primary" :loading="savingOption" @click="saveOption">保存</el-button>
			</template>
		</el-dialog>
	</XinyiSection>
</template>

<script lang="ts" setup name="xinyiAdminScale">
import { onMounted, reactive, ref } from 'vue';
import { ElMessage, ElMessageBox, type FormInstance, type FormRules } from 'element-plus';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import { xinyiApi, type XinyiScale, type XinyiScaleOption, type XinyiScaleQuestion } from '/@/api/xinyi';

const loading = ref(false);
const saving = ref(false);
const rows = ref<XinyiScale[]>([]);
const total = ref(0);
const visible = ref(false);
const formRef = ref<FormInstance>();
const query = reactive({ page: 1, pageSize: 20, keyword: '' });
const form = reactive<XinyiScale>({ id: 0, name: '', code: '', version: 'v1.0', scoringRuleJson: '{}', isEnabled: true });
const rules: FormRules = {
	name: [{ required: true, message: '请输入量表名称', trigger: 'blur' }],
	code: [{ required: true, message: '请输入量表编码', trigger: 'blur' }],
};

const questionDrawer = ref(false);
const questionLoading = ref(false);
const optionLoading = ref(false);
const questionVisible = ref(false);
const optionVisible = ref(false);
const savingQuestion = ref(false);
const savingOption = ref(false);
const selectedScale = ref<XinyiScale>();
const selectedQuestion = ref<XinyiScaleQuestion>();
const questions = ref<XinyiScaleQuestion[]>([]);
const options = ref<XinyiScaleOption[]>([]);
const questionFormRef = ref<FormInstance>();
const optionFormRef = ref<FormInstance>();
const questionForm = reactive<XinyiScaleQuestion>({ id: 0, scaleId: 0, sortNo: 1, questionText: '', dimension: '', isReverseScored: false });
const optionForm = reactive<XinyiScaleOption>({ id: 0, questionId: 0, sortNo: 1, optionText: '', score: 0 });
const questionRules: FormRules = {
	sortNo: [{ required: true, message: '请输入题号', trigger: 'change' }],
	questionText: [{ required: true, message: '请输入题干', trigger: 'blur' }],
};
const optionRules: FormRules = {
	sortNo: [{ required: true, message: '请输入序号', trigger: 'change' }],
	optionText: [{ required: true, message: '请输入选项文本', trigger: 'blur' }],
	score: [{ required: true, message: '请输入分值', trigger: 'change' }],
};

const load = async () => {
	loading.value = true;
	try {
		const res = await xinyiApi.scalePage({ page: query.page, pageSize: query.pageSize, keyword: query.keyword });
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

const openDialog = (row?: XinyiScale) => {
	Object.assign(form, { id: 0, name: '', code: '', version: 'v1.0', scoringRuleJson: '{}', isEnabled: true }, row ?? {});
	visible.value = true;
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
		validateJson(form.scoringRuleJson, '计分规则JSON');
	} catch (error: unknown) {
		ElMessage.error(error instanceof Error ? error.message : '计分规则校验失败');
		return;
	}
	saving.value = true;
	try {
		await xinyiApi.saveScale(form);
		ElMessage.success('量表已保存');
		visible.value = false;
		await load();
	} finally {
		saving.value = false;
	}
};

const removeScale = async (row: XinyiScale) => {
	if (!row.id) return;
	await ElMessageBox.confirm(`确认删除量表「${row.name}」？已有答卷时系统会拒绝删除。`, '删除量表', { type: 'warning' });
	await xinyiApi.deleteScale(row.id);
	ElMessage.success('量表已删除');
	await load();
};

const openQuestionDrawer = async (row: XinyiScale) => {
	selectedScale.value = row;
	selectedQuestion.value = undefined;
	options.value = [];
	questionDrawer.value = true;
	await loadQuestions();
};

const loadQuestions = async () => {
	if (!selectedScale.value?.id) return;
	questionLoading.value = true;
	try {
		questions.value = await xinyiApi.scaleQuestionList(selectedScale.value.id);
		if (questions.value.length === 0) {
			selectedQuestion.value = undefined;
			options.value = [];
			return;
		}
		const current = questions.value.find((item) => item.id === selectedQuestion.value?.id) ?? questions.value[0];
		await selectQuestion(current);
	} finally {
		questionLoading.value = false;
	}
};

const selectQuestion = async (row?: XinyiScaleQuestion) => {
	selectedQuestion.value = row;
	options.value = [];
	if (!row?.id) return;
	optionLoading.value = true;
	try {
		options.value = await xinyiApi.scaleOptionList(row.id);
	} finally {
		optionLoading.value = false;
	}
};

const openQuestionDialog = (row?: XinyiScaleQuestion) => {
	if (!selectedScale.value?.id) return;
	Object.assign(
		questionForm,
		{
			id: 0,
			scaleId: selectedScale.value.id,
			sortNo: questions.value.length + 1,
			questionText: '',
			dimension: '',
			isReverseScored: false,
		},
		row ?? {}
	);
	questionVisible.value = true;
};

const saveQuestion = async () => {
	await questionFormRef.value?.validate();
	savingQuestion.value = true;
	try {
		await xinyiApi.saveScaleQuestion(questionForm);
		ElMessage.success('题目已保存');
		questionVisible.value = false;
		await loadQuestions();
		await load();
	} finally {
		savingQuestion.value = false;
	}
};

const removeQuestion = async (row: XinyiScaleQuestion) => {
	if (!row.id) return;
	await ElMessageBox.confirm(`确认删除第 ${row.sortNo} 题？已有答题数据时系统会拒绝删除。`, '删除题目', { type: 'warning' });
	await xinyiApi.deleteScaleQuestion(row.id);
	ElMessage.success('题目已删除');
	if (selectedQuestion.value?.id === row.id) selectedQuestion.value = undefined;
	await loadQuestions();
	await load();
};

const openOptionDialog = (row?: XinyiScaleOption) => {
	if (!selectedQuestion.value?.id) return;
	Object.assign(
		optionForm,
		{
			id: 0,
			questionId: selectedQuestion.value.id,
			sortNo: options.value.length + 1,
			optionText: '',
			score: 0,
		},
		row ?? {}
	);
	optionVisible.value = true;
};

const saveOption = async () => {
	await optionFormRef.value?.validate();
	savingOption.value = true;
	try {
		await xinyiApi.saveScaleOption(optionForm);
		ElMessage.success('选项已保存');
		optionVisible.value = false;
		await selectQuestion(selectedQuestion.value);
		await loadQuestions();
	} finally {
		savingOption.value = false;
	}
};

const removeOption = async (row: XinyiScaleOption) => {
	if (!row.id) return;
	await ElMessageBox.confirm(`确认删除选项「${row.optionText}」？已有答题数据时系统会拒绝删除。`, '删除选项', { type: 'warning' });
	await xinyiApi.deleteScaleOption(row.id);
	ElMessage.success('选项已删除');
	await selectQuestion(selectedQuestion.value);
	await loadQuestions();
};

onMounted(load);
</script>

<style scoped>
.xy-pager {
	margin-top: 12px;
	justify-content: flex-end;
}

.question-toolbar,
.option-header {
	display: flex;
	align-items: center;
	justify-content: space-between;
	margin-bottom: 12px;
}
</style>
