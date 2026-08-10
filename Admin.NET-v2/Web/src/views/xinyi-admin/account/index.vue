<template>
	<XinyiSection title="账号分配" subtitle="普通系统用户中的学生账号是候选账号，必须在此完成被试档案关联。">
		<template #actions>
			<el-button v-auth="'xinyi:admin:participant:page'" icon="ele-Refresh" @click="loadParticipants">刷新</el-button>
			<el-button v-auth="'xinyi:admin:account:reset-password'" icon="ele-Key" :disabled="selectedIds.length === 0" @click="resetPassword">重置密码</el-button>
			<el-button v-auth="'xinyi:admin:account:enable'" icon="ele-Unlock" :disabled="selectedIds.length === 0" @click="enableSelected">启用</el-button>
			<el-button v-auth="'xinyi:admin:account:disable'" icon="ele-Lock" :disabled="selectedIds.length === 0" @click="disableSelected">禁用</el-button>
		</template>

		<el-tabs v-model="activeTab">
			<el-tab-pane label="单个创建" name="single">
				<el-form ref="singleFormRef" :model="form" :rules="singleRules" label-width="110px" class="xinyi-account-form">
					<el-form-item label="账号" prop="account"><el-input v-model="form.account" maxlength="32" /></el-form-item>
					<el-form-item label="姓名" prop="realName"><el-input v-model="form.realName" maxlength="32" /></el-form-item>
					<el-form-item label="初始密码"><el-input v-model="form.password" maxlength="32" show-password placeholder="留空则自动生成" /></el-form-item>
					<el-form-item label="被试编号"><el-input v-model="form.participantNo" maxlength="64" placeholder="留空则自动生成" /></el-form-item>
					<el-form-item label="研究项目" prop="projectId">
						<el-select v-model="form.projectId" filterable clearable placeholder="选择研究项目" style="width: 320px" @change="onProjectChange">
							<el-option v-for="p in projects" :key="p.id" :label="`${p.name}（${p.code ?? '-'}）`" :value="p.id" />
						</el-select>
					</el-form-item>
					<el-form-item label="学校/班级" required>
						<el-form-item prop="schoolId">
							<el-select v-model="form.schoolId" filterable clearable placeholder="选择学校" style="width: 200px" @change="onSchoolChange">
								<el-option v-for="s in schools" :key="s.id" :label="s.name" :value="s.id" />
							</el-select>
						</el-form-item>
						<el-form-item prop="classId">
							<el-select v-model="form.classId" filterable clearable placeholder="选择班级" style="width: 200px">
								<el-option v-for="c in classOptions" :key="c.id" :label="c.name" :value="c.id" />
							</el-select>
						</el-form-item>
					</el-form-item>
					<el-form-item label="年级/性别/年龄" required>
						<el-form-item prop="gradeName">
							<el-select v-model="form.gradeName" clearable filterable placeholder="年级" style="width: 140px">
								<el-option v-for="item in gradeOptions" :key="item" :label="item" :value="item" />
							</el-select>
						</el-form-item>
						<el-form-item prop="gender">
							<el-select v-model="form.gender" clearable placeholder="性别" style="width: 120px">
								<el-option label="男" value="男" />
								<el-option label="女" value="女" />
								<el-option label="未采集" value="未采集" />
							</el-select>
						</el-form-item>
						<el-form-item prop="ageRange">
							<el-select v-model="form.ageRange" clearable filterable placeholder="年龄段" style="width: 140px">
								<el-option v-for="item in ageRangeOptions" :key="item" :label="item" :value="item" />
							</el-select>
						</el-form-item>
					</el-form-item>
					<el-form-item label="未成年人"><el-switch v-model="form.isMinor" /></el-form-item>
					<el-button type="primary" v-auth="'xinyi:admin:account:create'" @click="submit">创建并关联被试</el-button>
				</el-form>
			</el-tab-pane>

			<el-tab-pane label="关联候选账号" name="candidate">
				<CandidateAccountLinkPanel :projects="projects" :schools="schools" :classes="classes" @linked="onCandidateLinked" />
			</el-tab-pane>

			<el-tab-pane label="批量导入" name="batch">
				<div class="xinyi-account-toolbar">
					<el-button v-auth="'xinyi:admin:account:import'" icon="ele-Plus" @click="appendImportRow">添加行</el-button>
					<el-upload :auto-upload="false" :show-file-list="false" accept=".xlsx,.xls" :on-change="loadExcelFile">
						<el-button v-auth="'xinyi:admin:account:import'" icon="ele-UploadFilled">读取 Excel</el-button>
					</el-upload>
					<el-button v-auth="'xinyi:admin:account:import'" type="primary" icon="ele-Upload" @click="submitImport">导入账号</el-button>
				</div>
				<el-input v-model="importJson" type="textarea" :rows="4" placeholder="可粘贴 JSON 数组；项目/学校/班级 ID 必须是带引号的十进制字符串" />
				<div class="xinyi-account-toolbar">
					<el-button v-auth="'xinyi:admin:account:import'" icon="ele-DocumentCopy" @click="parseImportJson">从 JSON 填充</el-button>
				</div>
				<el-table :data="importRows" border>
					<el-table-column label="账号" min-width="140"
						><template #default="{ row }"><el-input v-model="row.account" /></template
					></el-table-column>
					<el-table-column label="姓名" min-width="120"
						><template #default="{ row }"><el-input v-model="row.realName" /></template
					></el-table-column>
					<el-table-column label="被试编号" min-width="160"
						><template #default="{ row }"><el-input v-model="row.participantNo" placeholder="自动生成" /></template
					></el-table-column>
					<el-table-column label="项目" min-width="190">
						<template #default="{ row }">
							<el-select v-model="row.projectId" filterable placeholder="选择项目" @change="onImportProjectChange(row, $event)">
								<el-option v-for="p in projects" :key="p.id" :label="p.name" :value="p.id" />
							</el-select>
						</template>
					</el-table-column>
					<el-table-column label="学校" min-width="170">
						<template #default="{ row }">
							<el-select v-model="row.schoolId" filterable placeholder="选择学校" @change="row.classId = null">
								<el-option v-for="s in schools" :key="s.id" :label="s.name" :value="s.id" />
							</el-select>
						</template>
					</el-table-column>
					<el-table-column label="班级" min-width="170">
						<template #default="{ row }">
							<el-select v-model="row.classId" filterable placeholder="选择班级">
								<el-option v-for="c in classesFor(row.schoolId)" :key="c.id" :label="c.name" :value="c.id" />
							</el-select>
						</template>
					</el-table-column>
					<el-table-column label="年级" min-width="140">
						<template #default="{ row }">
							<el-select v-model="row.gradeName" filterable placeholder="选择年级">
								<el-option v-for="item in gradeOptions" :key="item" :label="item" :value="item" />
							</el-select>
						</template>
					</el-table-column>
					<el-table-column label="性别" min-width="120">
						<template #default="{ row }">
							<el-select v-model="row.gender" placeholder="选择性别">
								<el-option label="男" value="男" />
								<el-option label="女" value="女" />
								<el-option label="未采集" value="未采集" />
							</el-select>
						</template>
					</el-table-column>
					<el-table-column label="年龄段" min-width="150">
						<template #default="{ row }">
							<el-select v-model="row.ageRange" placeholder="选择年龄段">
								<el-option v-for="item in ageRangeOptions" :key="item" :label="item" :value="item" />
							</el-select>
						</template>
					</el-table-column>
					<el-table-column label="未成年人" width="100"
						><template #default="{ row }"><el-switch v-model="row.isMinor" /></template
					></el-table-column>
				</el-table>
			</el-tab-pane>

			<el-tab-pane label="被试账号" name="participants">
				<el-form :inline="true" :model="query">
					<el-form-item label="关键词"><el-input v-model="query.keyword" clearable placeholder="账号/姓名/被试编号" /></el-form-item>
					<el-form-item label="项目">
						<el-select v-model="query.projectId" filterable clearable placeholder="全部项目" style="width: 260px">
							<el-option v-for="p in projects" :key="p.id" :label="p.name" :value="p.id" />
						</el-select>
					</el-form-item>
					<el-form-item><el-button v-auth="'xinyi:admin:participant:page'" icon="ele-Search" @click="loadParticipants">查询</el-button></el-form-item>
				</el-form>
				<el-table v-loading="loadingParticipants" :data="participants" border @selection-change="onSelectionChange">
					<el-table-column type="selection" width="45" />
					<el-table-column prop="account" label="账号" min-width="130" />
					<el-table-column prop="realName" label="姓名" min-width="100" />
					<el-table-column prop="participantNo" label="被试编号" min-width="180" />
					<el-table-column prop="projectId" label="项目" width="90" />
					<el-table-column prop="classId" label="班级" width="90" />
					<el-table-column label="账号状态" width="100"
						><template #default="{ row }">{{ statusText(row.accountStatus) }}</template></el-table-column
					>
					<el-table-column label="被试状态" width="110"
						><template #default="{ row }">{{ participantStatusText(row.status) }}</template></el-table-column
					>
					<el-table-column label="操作" width="260" fixed="right">
						<template #default="{ row }">
							<el-button link type="primary" @click="checkReadiness(row.id)">检查</el-button>
							<el-button v-auth="'xinyi:admin:account:reset-password'" link type="primary" @click="resetPassword([row.id])">重置</el-button>
							<el-button v-auth="'xinyi:admin:account:enable'" link type="success" @click="enableSelected([row.id])">启用</el-button>
							<el-button v-auth="'xinyi:admin:account:disable'" link type="danger" @click="disableSelected([row.id])">禁用</el-button>
						</template>
					</el-table-column>
				</el-table>
				<el-pagination
					class="xinyi-account-pager"
					background
					layout="total, prev, pager, next"
					:total="participantTotal"
					:current-page="query.page"
					:page-size="query.pageSize"
					@current-change="onParticipantPage"
				/>
			</el-tab-pane>

			<el-tab-pane label="开户就绪" name="readiness">
				<AccountReadinessPanel :readiness="readiness" />
			</el-tab-pane>
		</el-tabs>

		<el-dialog v-model="resultVisible" title="账号发放结果" width="780px">
			<el-table :data="provisionRows" border>
				<el-table-column prop="rowNo" label="行号" width="80" />
				<el-table-column prop="account" label="账号" />
				<el-table-column prop="realName" label="姓名" />
				<el-table-column prop="participantNo" label="被试编号" />
				<el-table-column prop="initialPassword" label="初始/新密码" />
			</el-table>
			<el-table v-if="failedRows.length > 0" :data="failedRows" border class="xinyi-account-failed">
				<el-table-column prop="rowNo" label="失败行" width="90" />
				<el-table-column prop="account" label="账号" width="140" />
				<el-table-column prop="participantNo" label="被试编号" width="160" />
				<el-table-column prop="errorMessage" label="原因" />
			</el-table>
		</el-dialog>
	</XinyiSection>
</template>

<script lang="ts" setup name="xinyiAdminAccount">
import { computed, onMounted, reactive, ref } from 'vue';
import { ElMessage, ElMessageBox, type FormInstance, type FormRules, type UploadFile } from 'element-plus';
import * as XLSX from 'xlsx-js-style';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import AccountReadinessPanel from './components/AccountReadinessPanel.vue';
import CandidateAccountLinkPanel from './components/CandidateAccountLinkPanel.vue';
import { useAccountProvisioningOptions } from '/@/composables/xinyi/useAccountProvisioningOptions';
import { adminApi, type XinyiAccountCreateInput, type XinyiAccountImportRow, type XinyiAccountReadiness, type XinyiId, type XinyiRecord } from '/@/api/xinyi';
import { requireLosslessXinyiId, sameLosslessXinyiId } from '/@/utils/xinyi-id';

const activeTab = ref('single');
const participants = ref<XinyiRecord[]>([]);
const participantTotal = ref(0);
const loadingParticipants = ref(false);
const selectedIds = ref<XinyiId[]>([]);
const resultVisible = ref(false);
const provisionRows = ref<XinyiRecord[]>([]);
const failedRows = ref<XinyiRecord[]>([]);
const importJson = ref('');
const singleFormRef = ref<FormInstance>();
const readiness = ref<XinyiAccountReadiness | null>(null);
const { projects, schools, classes, systemReadiness, load: loadOptions, classesFor } = useAccountProvisioningOptions();
const query = reactive({ page: 1, pageSize: 20, keyword: '', projectId: undefined as XinyiId | undefined });
const gradeOptions = ['七年级', '八年级', '九年级', '高一', '高二', '高三'];
const ageRangeOptions = ['12-13岁', '14-15岁', '16-17岁', '18岁及以上'];
const form = reactive<XinyiAccountCreateInput>({
	account: '',
	realName: '',
	password: '',
	participantNo: '',
	projectId: null,
	schoolId: null,
	classId: null,
	gradeName: '',
	gender: '',
	ageRange: '',
	isMinor: true,
});
const importRows = ref<XinyiAccountImportRow[]>([{ account: '', realName: '', participantNo: '', projectId: null, schoolId: null, classId: null, isMinor: true }]);
const classOptions = computed(() => classesFor(form.schoolId));
const singleRules: FormRules<XinyiAccountCreateInput> = {
	account: [{ required: true, message: '请输入账号', trigger: 'blur' }],
	realName: [{ required: true, message: '请输入姓名', trigger: 'blur' }],
	projectId: [{ required: true, message: '请选择研究项目', trigger: 'change' }],
	schoolId: [{ required: true, message: '请选择学校', trigger: 'change' }],
	classId: [{ required: true, message: '请选择班级', trigger: 'change' }],
	gradeName: [{ required: true, message: '请选择年级', trigger: 'change' }],
	gender: [{ required: true, message: '请选择性别', trigger: 'change' }],
	ageRange: [{ required: true, message: '请选择年龄段', trigger: 'change' }],
};

const statusText = (value: number) => ({ 1: '启用', 2: '禁用' })[value] ?? value ?? '-';
const participantStatusText = (value: number) =>
	({ 0: '待首次登录', 1: '待知情同意', 2: '待基线测评', 3: '训练中', 4: '暂停训练', 5: '已退出', 6: '已失访', 7: '已完成', 8: '已冻结' })[value] ?? value ?? '-';

const showProvisionResult = (rows: XinyiRecord[], failures: XinyiRecord[] = []) => {
	provisionRows.value = rows;
	failedRows.value = failures;
	resultVisible.value = rows.length > 0 || failures.length > 0;
};

const onProjectChange = (projectId: XinyiId | null) => {
	const project = projects.value.find((item) => sameLosslessXinyiId(item.id, projectId));
	form.classId = null;
	form.schoolId = project?.parentId ?? null;
};

const onSchoolChange = () => {
	form.classId = null;
};

const loadParticipants = async () => {
	loadingParticipants.value = true;
	try {
		const params = { ...query, projectId: query.projectId ?? null };
		const res = await adminApi.participantPage(params);
		participants.value = res?.items ?? [];
		participantTotal.value = res?.total ?? 0;
	} finally {
		loadingParticipants.value = false;
	}
};

const onParticipantPage = (page: number) => {
	query.page = page;
	loadParticipants();
};

const submit = async () => {
	if (!(await singleFormRef.value?.validate())) return;
	const result = await adminApi.createAccount(form);
	showProvisionResult([result]);
	ElMessage.success('学生账号与被试档案已创建');
	await loadParticipants();
};

const onCandidateLinked = async (result: XinyiAccountReadiness) => {
	readiness.value = result;
	activeTab.value = 'readiness';
	await loadParticipants();
};

const checkReadiness = async (participantId: XinyiId) => {
	readiness.value = await adminApi.accountReadiness(participantId);
	activeTab.value = 'readiness';
};

const appendImportRow = () => {
	importRows.value.push({
		account: '',
		realName: '',
		participantNo: '',
		projectId: form.projectId,
		schoolId: form.schoolId,
		classId: form.classId,
		gradeName: form.gradeName,
		gender: form.gender,
		ageRange: form.ageRange,
		isMinor: true,
	});
};

const onImportProjectChange = (row: XinyiAccountImportRow, projectId: XinyiId | null) => {
	const project = projects.value.find((item) => sameLosslessXinyiId(item.id, projectId));
	row.schoolId = project?.parentId ?? null;
	row.classId = null;
};

const parseImportJson = () => {
	try {
		const rows: unknown = JSON.parse(importJson.value || '[]');
		if (!Array.isArray(rows)) throw new Error('invalid import payload');
		importRows.value = rows.map((value, index) => {
			if (!value || typeof value !== 'object' || Array.isArray(value)) throw new Error('invalid import row');
			const row = value as Record<string, unknown>;
			return {
				rowNo: index + 1,
				isMinor: true,
				...row,
				projectId: idValue(row, ['projectId'], null),
				schoolId: idValue(row, ['schoolId'], null),
				classId: idValue(row, ['classId'], null),
			} as XinyiAccountImportRow;
		});
		ElMessage.success('已填充导入行');
	} catch {
		ElMessage.error('JSON 格式或主键不合法；项目、学校、班级 ID 必须使用十进制字符串');
	}
};

const stringValue = (row: Record<string, unknown>, keys: string[]) =>
	keys
		.map((key) => row[key])
		.find((value) => value !== undefined && value !== null && String(value).trim() !== '')
		?.toString()
		.trim() ?? '';
const idValue = (row: Record<string, unknown>, keys: string[], fallback: XinyiId | null) => {
	const value = keys.map((key) => row[key]).find((item) => item !== undefined && item !== null && String(item).trim() !== '');
	return value === undefined ? (fallback ?? null) : requireLosslessXinyiId(value, keys[0]);
};

const loadExcelFile = async (file: UploadFile) => {
	const buffer = await file.raw?.arrayBuffer();
	if (!buffer) return;
	const workbook = XLSX.read(buffer, { type: 'array' });
	const sheet = workbook.Sheets[workbook.SheetNames[0]];
	const rows = XLSX.utils.sheet_to_json<Record<string, unknown>>(sheet, { defval: '' });
	importRows.value = rows.map((row, index) => ({
		rowNo: index + 1,
		account: stringValue(row, ['account', '账号']),
		realName: stringValue(row, ['realName', '姓名', '学生姓名']),
		password: stringValue(row, ['password', '初始密码']),
		participantNo: stringValue(row, ['participantNo', '被试编号']),
		projectId: idValue(row, ['projectId', '项目ID'], form.projectId),
		schoolId: idValue(row, ['schoolId', '学校ID'], form.schoolId),
		classId: idValue(row, ['classId', '班级ID'], form.classId),
		gradeName: stringValue(row, ['gradeName', '年级']),
		gender: stringValue(row, ['gender', '性别']),
		ageRange: stringValue(row, ['ageRange', '年龄段']),
		isMinor: stringValue(row, ['isMinor', '未成年人']) !== '否',
	}));
	ElMessage.success(`已从 Excel 读取 ${importRows.value.length} 行`);
};

const submitImport = async () => {
	const rows = importRows.value.map((row, index) => ({ ...row, rowNo: row.rowNo || index + 1 })).filter((row) => row.account || row.realName || row.participantNo);
	if (rows.some((row) => !row.projectId || !row.schoolId || !row.classId)) {
		ElMessage.warning('导入行的项目、学校、班级必须选择有效值');
		return;
	}
	if (rows.some((row) => !row.gradeName || !row.gender || !row.ageRange)) {
		ElMessage.warning('导入行的年级、性别、年龄段必须填写完整');
		return;
	}
	let normalizedRows: XinyiAccountImportRow[];
	try {
		normalizedRows = rows.map((row) => ({
			...row,
			projectId: requireLosslessXinyiId(row.projectId, 'projectId'),
			schoolId: requireLosslessXinyiId(row.schoolId, 'schoolId'),
			classId: requireLosslessXinyiId(row.classId, 'classId'),
		}));
	} catch {
		ElMessage.warning('导入行的项目、学校、班级 ID 必须是有效十进制字符串');
		return;
	}
	const result = await adminApi.importAccounts({ rows: normalizedRows });
	showProvisionResult(result?.successRows ?? [], result?.failedRows ?? []);
	ElMessage.success(`导入完成：成功 ${result?.successCount ?? 0}，失败 ${result?.failedCount ?? 0}`);
	await loadParticipants();
};

const onSelectionChange = (rows: XinyiRecord[]) => {
	selectedIds.value = rows.map((row) => requireLosslessXinyiId(row.id, 'participantId'));
};

const lifecycleIds = (ids?: XinyiId[]) => (ids && ids.length > 0 ? ids : selectedIds.value);

const resetPassword = async (ids?: XinyiId[]) => {
	const participantIds = lifecycleIds(ids);
	await ElMessageBox.confirm('确认重置所选学生账号密码？新密码只会在本次结果弹窗展示。', '重置密码');
	const result = await adminApi.resetAccountPassword({ participantIds });
	showProvisionResult(result ?? []);
	ElMessage.success('密码已重置');
};

const enableSelected = async (ids?: XinyiId[]) => {
	const participantIds = lifecycleIds(ids);
	await adminApi.enableAccounts({ participantIds });
	ElMessage.success('账号已启用');
	await loadParticipants();
};

const disableSelected = async (ids?: XinyiId[]) => {
	const participantIds = lifecycleIds(ids);
	await ElMessageBox.confirm('确认禁用所选学生账号？已登录账号会按系统规则失效。', '禁用账号');
	await adminApi.disableAccounts({ participantIds });
	ElMessage.success('账号已禁用');
	await loadParticipants();
};

onMounted(async () => {
	await Promise.all([loadOptions(), loadParticipants()]);
	readiness.value = systemReadiness.value;
});
</script>

<style scoped>
.xinyi-account-form {
	max-width: 960px;
}

.xinyi-account-form :deep(.el-form-item__content) {
	gap: 8px;
}

.xinyi-account-toolbar {
	display: flex;
	gap: 8px;
	margin: 12px 0;
}

.xinyi-account-failed {
	margin-top: 16px;
}

.xinyi-account-pager {
	margin-top: 12px;
	justify-content: flex-end;
}
</style>
