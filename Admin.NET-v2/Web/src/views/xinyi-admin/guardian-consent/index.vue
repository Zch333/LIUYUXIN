<template>
	<XinyiSection title="家长授权" subtitle="录入和核验未成年人监护人授权记录。">
		<template #actions>
			<XinyiIdInput v-model="query.participantId" clearable placeholder="被试ID" />
			<el-input v-model="query.keyword" clearable placeholder="监护人姓名" class="query-input" @keyup.enter="reload" />
			<el-button v-auth="'xinyi:admin:guardian-consent:page'" icon="ele-Search" @click="reload">查询</el-button>
			<el-button v-auth="'xinyi:admin:guardian-consent'" type="primary" icon="ele-Plus" @click="open()">新增</el-button>
		</template>

		<el-table v-loading="loading" :data="rows" border stripe>
			<el-table-column prop="participantId" label="被试ID" width="100" />
			<el-table-column prop="participantNo" label="被试编号" min-width="140" />
			<el-table-column prop="guardianName" label="监护人" min-width="120" />
			<el-table-column label="授权状态" width="130">
				<template #default="{ row }">{{ consentStatusText(row.status) }}</template>
			</el-table-column>
			<el-table-column prop="fileId" label="文件ID" width="100" />
			<el-table-column prop="createTime" label="创建时间" width="180" />
			<el-table-column label="操作" width="150" fixed="right">
				<template #default="{ row }">
					<el-button v-auth="'xinyi:admin:guardian-consent'" link type="primary" @click="open(row)">编辑</el-button>
					<el-button v-auth="'xinyi:admin:guardian-consent'" link type="danger" @click="remove(row)">删除</el-button>
				</template>
			</el-table-column>
		</el-table>

		<el-pagination class="xy-pager" background layout="total, prev, pager, next" :total="total" :current-page="query.page" :page-size="query.pageSize" @current-change="onPage" />

		<el-dialog v-model="visible" :title="form.id ? '编辑家长授权' : '新增家长授权'" width="560px">
			<el-alert type="warning" :closable="false" show-icon title="已确认的授权属于合规证据，后端会拒绝删除；如需变更请新增或撤回记录。" class="form-alert" />
			<el-form ref="formRef" :model="form" :rules="rules" label-width="96px">
				<el-form-item label="被试ID" prop="participantId"><XinyiIdInput v-model="form.participantId" /></el-form-item>
				<el-form-item label="监护人" prop="guardianName"><el-input v-model="form.guardianName" maxlength="64" /></el-form-item>
				<el-form-item label="文件ID"><XinyiIdInput v-model="form.fileId" clearable placeholder="可选" /></el-form-item>
				<el-form-item label="状态" prop="status">
					<el-select v-model="form.status" style="width: 100%">
						<el-option v-for="item in consentStatusOptions" :key="item.value" :label="item.label" :value="item.value" />
					</el-select>
				</el-form-item>
			</el-form>
			<template #footer>
				<el-button @click="visible = false">取消</el-button>
				<el-button v-auth="'xinyi:admin:guardian-consent'" type="primary" :loading="saving" @click="save">保存</el-button>
			</template>
		</el-dialog>
	</XinyiSection>
</template>

<script lang="ts" setup name="xinyiAdminGuardianConsent">
import { onMounted, reactive, ref } from 'vue';
import { ElMessage, ElMessageBox, type FormInstance, type FormRules } from 'element-plus';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import XinyiIdInput from '/@/components/xinyi/XinyiIdInput.vue';
import { adminApi, type XinyiGuardianConsent, type XinyiId } from '/@/api/xinyi';

const consentStatusOptions = [
	{ label: '未签署', value: 0 },
	{ label: '已签署', value: 1 },
	{ label: '已撤回', value: 2 },
	{ label: '版本过期', value: 3 },
	{ label: '待家长同意', value: 4 },
	{ label: '线下授权已确认', value: 5 },
];

const loading = ref(false);
const saving = ref(false);
const visible = ref(false);
const rows = ref<XinyiGuardianConsent[]>([]);
const total = ref(0);
const formRef = ref<FormInstance>();
const query = reactive({ page: 1, pageSize: 20, participantId: null as XinyiId | null, keyword: '' });
const form = reactive<XinyiGuardianConsent>({ id: 0, participantId: '', guardianName: '', fileId: null, status: 4 });
const rules: FormRules = {
	participantId: [{ required: true, message: '请输入被试ID', trigger: 'change' }],
	guardianName: [{ required: true, message: '请输入监护人姓名', trigger: 'blur' }],
	status: [{ required: true, message: '请选择授权状态', trigger: 'change' }],
};
const consentStatusText = (value: number) => consentStatusOptions.find((item) => item.value === value)?.label ?? value;

const load = async () => {
	loading.value = true;
	try {
		const page = await adminApi.guardianConsentPage({ ...query, participantId: query.participantId ?? undefined });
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

const open = async (row?: XinyiGuardianConsent) => {
	const detail = row?.id ? await adminApi.guardianConsentDetail(row.id) : undefined;
	Object.assign(form, {
		id: detail?.id ?? 0,
		participantId: detail?.participantId ?? query.participantId ?? '',
		guardianName: detail?.guardianName ?? '',
		fileId: detail?.fileId ?? null,
		status: detail?.status ?? 4,
	});
	visible.value = true;
};

const save = async () => {
	await formRef.value?.validate();
	saving.value = true;
	try {
		await adminApi.saveGuardianConsent({ ...form, fileId: form.fileId || null });
		ElMessage.success('家长授权已保存');
		visible.value = false;
		await load();
	} finally {
		saving.value = false;
	}
};

const remove = async (row: XinyiGuardianConsent) => {
	await ElMessageBox.confirm(`确认删除被试 ${row.participantId} 的家长授权？已确认授权会被后端拒绝删除。`, '删除家长授权', { type: 'warning' });
	await adminApi.deleteGuardianConsent(row.id!);
	ElMessage.success('家长授权已删除');
	await load();
};

onMounted(load);
</script>

<style scoped>
.query-input {
	width: 180px;
}
.form-alert {
	margin-bottom: 12px;
}
.xy-pager {
	margin-top: 12px;
	justify-content: flex-end;
}
</style>
