<template>
	<XinyiSection title="风险规则" subtitle="维护非诊断化提醒规则和处理流程。">
		<template #actions>
			<el-input v-model="query.keyword" clearable placeholder="规则名称" class="query-input" @keyup.enter="reload" />
			<el-button v-auth="'xinyi:admin:risk-rule:page'" icon="ele-Search" @click="reload">查询</el-button>
			<el-button v-auth="'xinyi:admin:risk-rule'" type="primary" icon="ele-Plus" @click="open()">新增</el-button>
		</template>

		<el-alert type="warning" :closable="false" title="规则仅用于训练提醒、休息建议和学校心理中心转介流程，不输出诊断结论。" />
		<el-table v-loading="loading" class="mt16" :data="rows" border stripe>
			<el-table-column prop="name" label="规则名称" min-width="180" />
			<el-table-column label="关注等级" width="110">
				<template #default="{ row }">{{ riskLevelText(row.riskLevel) }}</template>
			</el-table-column>
			<el-table-column prop="ruleJson" label="规则JSON" min-width="260" show-overflow-tooltip />
			<el-table-column label="启用" width="90">
				<template #default="{ row }"
					><el-tag :type="row.isEnabled ? 'success' : 'info'">{{ row.isEnabled ? '启用' : '停用' }}</el-tag></template
				>
			</el-table-column>
			<el-table-column label="操作" width="150" fixed="right">
				<template #default="{ row }">
					<el-button v-auth="'xinyi:admin:risk-rule'" link type="primary" @click="open(row)">编辑</el-button>
					<el-button v-auth="'xinyi:admin:risk-rule'" link type="danger" @click="remove(row)">删除</el-button>
				</template>
			</el-table-column>
		</el-table>
		<el-pagination class="xy-pager" background layout="total, prev, pager, next" :total="total" :current-page="query.page" :page-size="query.pageSize" @current-change="onPage" />

		<el-dialog v-model="visible" :title="form.id ? '编辑风险规则' : '新增风险规则'" width="680px">
			<el-form ref="formRef" :model="form" :rules="rules" label-width="92px">
				<el-form-item label="规则名称" prop="name"><el-input v-model="form.name" maxlength="128" /></el-form-item>
				<el-form-item label="关注等级" prop="riskLevel">
					<el-select v-model="form.riskLevel" style="width: 100%">
						<el-option label="绿色" :value="0" />
						<el-option label="黄色" :value="1" />
						<el-option label="橙色" :value="2" />
						<el-option label="红色" :value="3" />
					</el-select>
				</el-form-item>
				<el-form-item label="规则JSON" prop="ruleJson"><el-input v-model="form.ruleJson" type="textarea" :rows="8" /></el-form-item>
				<el-form-item label="启用"><el-switch v-model="form.isEnabled" /></el-form-item>
			</el-form>
			<template #footer>
				<el-button @click="visible = false">取消</el-button>
				<el-button v-auth="'xinyi:admin:risk-rule'" type="primary" :loading="saving" @click="save">保存</el-button>
			</template>
		</el-dialog>
	</XinyiSection>
</template>

<script lang="ts" setup name="xinyiAdminRiskRule">
import { onMounted, reactive, ref } from 'vue';
import { ElMessage, ElMessageBox, type FormInstance, type FormRules } from 'element-plus';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import { adminApi, type XinyiRiskRule } from '/@/api/xinyi';

const loading = ref(false);
const saving = ref(false);
const visible = ref(false);
const rows = ref<XinyiRiskRule[]>([]);
const total = ref(0);
const formRef = ref<FormInstance>();
const query = reactive({ page: 1, pageSize: 20, keyword: '' });
const form = reactive<XinyiRiskRule>({ id: 0, name: '', riskLevel: 1, ruleJson: '{}', isEnabled: true });
const rules: FormRules = {
	name: [{ required: true, message: '请输入规则名称', trigger: 'blur' }],
	riskLevel: [{ required: true, message: '请选择关注等级', trigger: 'change' }],
	ruleJson: [{ required: true, message: '请输入规则JSON', trigger: 'blur' }],
};
const riskLevelText = (value: number) => ({ 0: '绿色', 1: '黄色', 2: '橙色', 3: '红色' })[value] ?? value;

const load = async () => {
	loading.value = true;
	try {
		const page = await adminApi.riskRulePage(query);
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

const open = (row?: XinyiRiskRule) => {
	Object.assign(form, { id: 0, name: '', riskLevel: 1, ruleJson: '{}', isEnabled: true }, row ?? {});
	visible.value = true;
};

const save = async () => {
	await formRef.value?.validate();
	try {
		JSON.parse(form.ruleJson || '{}');
	} catch {
		ElMessage.warning('规则JSON格式不正确');
		return;
	}
	saving.value = true;
	try {
		await adminApi.saveRiskRule({ ...form });
		ElMessage.success('风险规则已保存');
		visible.value = false;
		await load();
	} finally {
		saving.value = false;
	}
};

const remove = async (row: XinyiRiskRule) => {
	await ElMessageBox.confirm(`确认删除规则「${row.name}」？已有预警引用时后端会拒绝删除。`, '删除风险规则', { type: 'warning' });
	await adminApi.deleteRiskRule(row.id!);
	ElMessage.success('风险规则已删除');
	await load();
};

onMounted(load);
</script>

<style scoped>
.query-input {
	width: 200px;
}
.mt16 {
	margin-top: 16px;
}
.xy-pager {
	margin-top: 12px;
	justify-content: flex-end;
}
</style>
