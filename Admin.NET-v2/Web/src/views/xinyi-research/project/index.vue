<template>
	<ResearchLayout>
		<XinyiSection title="研究项目" subtitle="维护项目编号、PI、周期、样本目标和归档状态。">
			<template #actions>
				<el-input v-model="query.keyword" clearable placeholder="项目名称/编号" class="query-input" @keyup.enter="loadProjects" />
				<el-button @click="loadProjects">查询</el-button>
				<el-button v-auth="'xinyi:research:project'" type="primary" @click="openProject()">新增</el-button>
			</template>

			<el-table :data="projects" border highlight-current-row @current-change="selectProject">
				<el-table-column prop="projectName" label="项目名称" min-width="180" />
				<el-table-column prop="projectCode" label="项目编号" width="150" />
				<el-table-column prop="piUserId" label="PI用户ID" width="110" />
				<el-table-column prop="sampleTarget" label="样本目标" width="100" />
				<el-table-column prop="participantCount" label="被试数" width="90" />
				<el-table-column prop="memberCount" label="成员数" width="90" />
				<el-table-column label="周期" min-width="210">
					<template #default="{ row }">{{ formatDate(row.startDate) }} 至 {{ formatDate(row.endDate) }}</template>
				</el-table-column>
				<el-table-column prop="status" label="状态" width="90">
					<template #default="{ row }">
						<el-tag :type="row.status === 5 ? 'info' : 'success'">{{ statusText(row.status) }}</el-tag>
					</template>
				</el-table-column>
				<el-table-column label="操作" width="160" fixed="right">
					<template #default="{ row }">
						<el-button v-auth="'xinyi:research:project'" link type="primary" @click.stop="openProject(row)">编辑</el-button>
						<el-button v-auth="'xinyi:research:project'" link type="warning" :disabled="row.status === 5" @click.stop="archive(row)">归档</el-button>
					</template>
				</el-table-column>
			</el-table>
		</XinyiSection>

		<XinyiSection title="项目成员" :subtitle="selectedProject ? `${selectedProject.projectCode} / ${selectedProject.projectName}` : '请选择一个研究项目'">
			<template #actions>
				<el-button v-auth="'xinyi:research:project'" type="primary" :disabled="!selectedProject" @click="openMember()">新增成员</el-button>
			</template>
			<el-table :data="members" border>
				<el-table-column prop="userId" label="用户ID" width="110" />
				<el-table-column prop="account" label="账号" min-width="140" />
				<el-table-column prop="realName" label="姓名" min-width="140" />
				<el-table-column prop="roleCode" label="项目角色" min-width="170">
					<template #default="{ row }">{{ roleText(row.roleCode) }}</template>
				</el-table-column>
				<el-table-column label="操作" width="150" fixed="right">
					<template #default="{ row }">
						<el-button v-auth="'xinyi:research:project'" link type="primary" @click="openMember(row)">编辑</el-button>
						<el-button v-auth="'xinyi:research:project'" link type="danger" @click="removeMember(row)">删除</el-button>
					</template>
				</el-table-column>
			</el-table>
		</XinyiSection>

		<el-dialog v-model="projectDialog" :title="projectForm.id ? '编辑研究项目' : '新增研究项目'" width="640px">
			<el-form :model="projectForm" label-width="110px">
				<el-form-item label="项目名称" required><el-input v-model="projectForm.projectName" maxlength="128" /></el-form-item>
				<el-form-item label="项目编号" required><el-input v-model="projectForm.projectCode" maxlength="64" /></el-form-item>
				<el-form-item label="PI用户ID"><XinyiIdInput v-model="projectForm.piUserId" clearable /></el-form-item>
				<el-form-item label="学校ID"><XinyiIdInput v-model="projectForm.schoolId" clearable /></el-form-item>
				<el-form-item label="项目周期">
					<el-date-picker v-model="projectDates" type="daterange" value-format="YYYY-MM-DD" start-placeholder="开始日期" end-placeholder="结束日期" />
				</el-form-item>
				<el-form-item label="样本目标"><el-input-number v-model="projectForm.sampleTarget" :min="0" controls-position="right" /></el-form-item>
				<el-form-item label="时点配置JSON"><el-input v-model="projectForm.timePointConfigJson" type="textarea" :rows="3" maxlength="2000" /></el-form-item>
			</el-form>
			<template #footer>
				<el-button @click="projectDialog = false">取消</el-button>
				<el-button v-auth="'xinyi:research:project'" type="primary" @click="saveProject">保存</el-button>
			</template>
		</el-dialog>

		<el-dialog v-model="memberDialog" :title="memberForm.id ? '编辑项目成员' : '新增项目成员'" width="460px">
			<el-form :model="memberForm" label-width="100px">
				<el-form-item label="用户ID" required><XinyiIdInput v-model="memberForm.userId" /></el-form-item>
				<el-form-item label="项目角色" required>
					<el-select v-model="memberForm.roleCode">
						<el-option v-for="item in roleOptions" :key="item.value" :label="item.label" :value="item.value" />
					</el-select>
				</el-form-item>
			</el-form>
			<template #footer>
				<el-button @click="memberDialog = false">取消</el-button>
				<el-button v-auth="'xinyi:research:project'" type="primary" :disabled="!selectedProject" @click="saveMember">保存</el-button>
			</template>
		</el-dialog>
	</ResearchLayout>
</template>

<script lang="ts" setup name="xinyiResearchProject">
/**
 * 科研端研究项目管理页面。
 *
 * 🧠 页面职责：
 * - 维护研究项目的全生命周期：创建、编辑、归档、成员管理
 * - 项目列表展示：项目名称、编号、PI、样本目标、周期、状态
 * - 项目成员管理：添加/删除成员、分配角色（项目负责人/PI/数据分析员/脱敏演示账号）
 *
 * 🎯 权限控制：
 * - 仅科研管理角色（XyRole.ResearchManager）可访问
 * - 成员角色控制数据访问范围（如数据分析员只能看脱敏数据）
 *
 * 🎯 项目状态机：
 * 0=待审核 → 1=已通过 → 3=处理中 → 4=已完成 → 5=已关闭
 * 归档（archive）是将项目状态置为 5（已关闭），不可逆操作。
 *
 * 📘 Vue 3 语法：
 * - `Object.assign(target, source)` 用于表单重置，将对象属性批量复制
 * - `??` 空值合并：当左侧为 null/undefined 时取右侧默认值
 * - `?.` 可选链：安全访问嵌套属性，避免 undefined 报错
 */
import { onMounted, reactive, ref } from 'vue';
import { ElMessage, ElMessageBox } from 'element-plus';
import { useXinyiResearch } from '/@/stores/xinyiResearch';
import ResearchLayout from '/@/layouts/ResearchLayout.vue';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import XinyiIdInput from '/@/components/xinyi/XinyiIdInput.vue';
import { researchApi, type XinyiProject, type XinyiProjectMember, type XinyiRecord } from '/@/api/xinyi';
import { requireLosslessXinyiId } from '/@/utils/xinyi-id';

/** 项目成员行数据类型（扩展 XinyiRecord，补充业务字段类型） */
type ProjectMemberRow = XinyiProjectMember & XinyiRecord;

const researchStore = useXinyiResearch();
/** 查询表单：分页参数 + 关键字搜索 */
const query = reactive({ page: 1, pageSize: 50, keyword: '' });
/** 项目列表数据 */
const projects = ref<XinyiProject[]>([]);
/** 选中项目的成员列表 */
const members = ref<ProjectMemberRow[]>([]);
/** 当前选中的项目 */
const selectedProject = ref<XinyiProject>();
/** 项目编辑弹窗显示标记 */
const projectDialog = ref(false);
/** 成员编辑弹窗显示标记 */
const memberDialog = ref(false);
/** 项目周期日期范围（用于 el-date-picker 绑定） */
const projectDates = ref<string[]>([]);
/** 项目表单：项目名称、编号、PI、学校、样本目标、时点配置 JSON */
const projectForm = reactive<XinyiProject>({ projectName: '', projectCode: '' });
/** 成员表单：用户 ID、项目角色 */
const memberForm = reactive<XinyiProjectMember>({ roleCode: 'xinyi_data_analyst', userId: '' });

/** 项目角色选项：对应后端角色编码 */
const roleOptions = [
	{ label: '项目负责人', value: 'xinyi_project_owner' },
	{ label: 'PI', value: 'xinyi_pi' },
	{ label: '数据分析员', value: 'xinyi_data_analyst' },
	{ label: '脱敏演示账号', value: 'xinyi_demo_viewer' },
];

/** 项目状态文本映射：0=待审核 1=已通过 2=已拒绝 3=处理中 4=已完成 5=已关闭 */
const statusText = (status: number) => ({ 0: '待审核', 1: '已通过', 2: '已拒绝', 3: '处理中', 4: '已完成', 5: '已关闭' })[status] ?? status;
/** 角色编码转中文标签 */
const roleText = (role: string) => roleOptions.find((item) => item.value === role)?.label ?? role;
/** 日期格式化：截取 YYYY-MM-DD 部分 */
const formatDate = (value?: string) => (value ? value.slice(0, 10) : '-');

/** 重置项目表单：编辑时填充现有数据，新增时清空 */
const resetProjectForm = (row?: XinyiProject) => {
	Object.assign(projectForm, {
		id: row?.id ?? 0,
		projectName: row?.projectName ?? '',
		projectCode: row?.projectCode ?? '',
		piUserId: row?.piUserId ?? 0,
		schoolId: row?.schoolId ?? 0,
		sampleTarget: row?.sampleTarget ?? 60,
		timePointConfigJson: row?.timePointConfigJson ?? '',
	});
	projectDates.value = row?.startDate && row?.endDate ? [formatDate(row.startDate), formatDate(row.endDate)] : [];
};

/** 加载项目列表（分页 + 关键字搜索） */
const loadProjects = async () => {
	const page = await researchApi.projectPage(query);
	projects.value = page?.items ?? [];
	// 若未选中项目且列表非空，默认选中第一个
	if (!selectedProject.value && projects.value.length > 0) selectProject(projects.value[0]);
};

/** 加载选中项目的成员列表 */
const loadMembers = async () => {
	members.value = selectedProject.value?.id ? ((await researchApi.projectMemberList(selectedProject.value.id)) as ProjectMemberRow[]) : [];
};

/** 选中项目：更新选中状态、同步到 store、加载成员列表 */
const selectProject = async (row: XinyiProject) => {
	selectedProject.value = row;
	if (row.id) researchStore.setProject(row.id);
	await loadMembers();
};

const openProject = (row?: XinyiProject) => {
	resetProjectForm(row);
	projectDialog.value = true;
};

const saveProject = async () => {
	projectForm.startDate = projectDates.value?.[0] || null;
	projectForm.endDate = projectDates.value?.[1] || null;
	const payload = { ...projectForm, piUserId: projectForm.piUserId ?? null, schoolId: projectForm.schoolId ?? null };
	if (payload.id) await researchApi.updateProject(payload);
	else await researchApi.addProject(payload);
	projectDialog.value = false;
	ElMessage.success('研究项目已保存');
	await loadProjects();
};

const archive = async (row: XinyiProject) => {
	await ElMessageBox.confirm(`确认归档项目 ${row.projectCode}？`, '归档确认', { type: 'warning' });
	if (row.id) await researchApi.archiveProject(row.id);
	ElMessage.success('研究项目已归档');
	await loadProjects();
};

const openMember = (row?: ProjectMemberRow) => {
	Object.assign(memberForm, { id: row?.id ?? 0, userId: row?.userId ?? 0, roleCode: String(row?.roleCode ?? 'xinyi_data_analyst') });
	memberDialog.value = true;
};

const saveMember = async () => {
	if (!selectedProject.value?.id) return;
	await researchApi.saveProjectMember({ ...memberForm, projectId: selectedProject.value.id });
	memberDialog.value = false;
	ElMessage.success('项目成员已保存');
	await loadMembers();
	await loadProjects();
};

const removeMember = async (row: ProjectMemberRow) => {
	await ElMessageBox.confirm(`确认删除成员 ${row.account || row.userId}？`, '删除确认', { type: 'warning' });
	await researchApi.deleteProjectMember(requireLosslessXinyiId(row.id, 'projectMemberId'));
	ElMessage.success('项目成员已删除');
	await loadMembers();
	await loadProjects();
};

onMounted(loadProjects);
</script>

<style scoped lang="scss">
.query-input {
	width: 220px;
}
</style>
