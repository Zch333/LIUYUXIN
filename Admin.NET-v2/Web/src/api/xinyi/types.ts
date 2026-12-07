/**
 * 心忆轻训 API 类型定义。
 * =====================
 * 集中存放所有与后端 API 交互的 TypeScript 类型/接口。
 * 与后端的 DTO（Data Transfer Object）保持一致。
 *
 * 🧠 设计原则：
 * - 所有类型都以 "Xinyi" 前缀开头，避免与项目其他模块的类型冲突
 * - 使用 interface 定义对象结构（而非 type），面向扩展开放
 * - 可选字段（?）反映后端可能返回 null 或省略的字段
 *
 * 📘 TypeScript 核心语法：
 * - `type`：类型别名，适合联合类型、交叉类型、基本类型别名
 * - `interface`：接口，适合定义对象形状，可被 extend 和 implements
 * - `?` 可选属性标记
 * - `T[]` / `Array<T>`：数组类型
 * - `|`：联合类型
 */
import type { LosslessXinyiId } from '/@/utils/xinyi-id';

/** 通用 ID 类型——真实 Int64 主键只允许无损十进制字符串；0 仅用于既有“自动选择”哨兵协议。 */
export type XinyiId = LosslessXinyiId | 0;

/** 通用记录类型（用于后端返回的动态对象） */
export type XinyiRecord = Record<string, unknown>;

/**
 * 通用分页查询参数。
 * 列表查询 API 统一使用此结构提交分页和过滤条件。
 *
 * 📘 TypeScript 语法：
 *   所有字段都使用 `?:` 可选标记，因为分页查询的参数可以部分省略，
 *   不传的字段后端会使用默认值（如 page=1, pageSize=20）。
 *   `| null` 表示可以显式传 null（区别于 undefined），
 *   后端据此判断"用户明确清空了过滤条件"与"用户未设置过滤条件"。
 */
export interface XinyiPageQuery {
	page: number;
	pageSize: number;
	keyword?: string;
	projectId?: XinyiId | null;
	schoolId?: XinyiId | null;
	classId?: XinyiId | null;
	taskId?: XinyiId | null;
	participantId?: XinyiId | null;
	scaleId?: XinyiId | null;
	status?: number | null;
	startDate?: string | null;
	endDate?: string | null;
}

/** 通用分页返回体——后端列表接口的统一信封格式 */
export interface XinyiPageResult<T> {
	items: T[];
	total: number;
	page?: number;
	pageSize?: number;
}

/** 用户下拉选项——用于搜索选择器的通用格式 */
export interface XinyiUserOption {
	id: XinyiId;
	account: string;
	realName: string;
	displayName: string;
}

/** 学校信息 */
export interface XinyiSchool {
	id: XinyiId;
	name: string;
	code?: string;
	contactName?: string;
	contactPhone?: string;
	remark?: string;
	classCount?: number;
}

/** 班级信息（含教师/辅导员关联） */
export interface XinyiClass {
	id: XinyiId;
	schoolId: XinyiId;
	name: string;
	teacherUserId?: XinyiId | null;
	advisorUserId?: XinyiId | null;
	teacherName?: string;
	advisorName?: string;
	participantCount?: number;
}

/** 训练任务配置 */
export interface XinyiTask {
	id?: XinyiId;
	name: string;
	taskType: number;
	version?: string;
	paramsJson?: string;
	difficultyRuleJson?: string;
	isEnabled: boolean;
}

/** 训练计划（给特定被试/项目指派的任务计划） */
export interface XinyiTrainingPlan {
	id?: XinyiId;
	name: string;
	projectId: XinyiId | null;
	participantId?: XinyiId | null;
	startDate?: string | null;
	endDate?: string | null;
	isEnabled: boolean;
}

/** 量表模板 */
export interface XinyiScale {
	id?: XinyiId;
	name: string;
	code: string;
	version?: string;
	scoringRuleJson?: string;
	isEnabled: boolean;
	questionCount?: number;
}

/** 量表题目 */
export interface XinyiScaleQuestion {
	id?: XinyiId;
	scaleId: XinyiId;
	sortNo: number;
	questionText: string;
	dimension?: string;
	isReverseScored: boolean;
	optionCount?: number;
}

/** 量表选项 */
export interface XinyiScaleOption {
	id?: XinyiId;
	questionId: XinyiId;
	optionText: string;
	score: number;
	sortNo: number;
}

/** 知情同意模板（科研伦理要求） */
export interface XinyiConsentTemplate {
	id?: XinyiId;
	title: string;
	version?: string;
	content?: string;
	contentSummary?: string;
	isEnabled: boolean;
	createTime?: string;
}

/** 学生端看到的知情同意（含版本过期检测） */
export interface XinyiClientConsent {
	templateId: XinyiId;
	title: string;
	version?: string;
	content?: string;
	isEnabled: boolean;
	createTime?: string;
	isExpired?: boolean;
	versionWarning?: string | null;
}

/** 家长知情同意记录（未成年人需要监护人签署） */
export interface XinyiGuardianConsent {
	id?: XinyiId;
	participantId: XinyiId;
	participantNo?: string;
	guardianName: string;
	fileId?: XinyiId | null;
	status: number;
}

/** 刺激材料（用于情绪 Stroop 等任务的情绪词/中性词） */
export interface XinyiStimulus {
	id?: XinyiId;
	taskId: XinyiId;
	materialType: string;
	content: string;
	valence?: string;
	isEnabled: boolean;
}

/** 对照组阅读内容（主动对照阅读 RCT） */
export interface XinyiControlContent {
	id?: XinyiId;
	projectId: XinyiId | null;
	title: string;
	content: string;
	isEnabled: boolean;
}

/** 风险规则配置（阈值可配置，不硬编码） */
export interface XinyiRiskRule {
	id?: XinyiId;
	name: string;
	riskLevel: number;
	ruleJson?: string;
	isEnabled: boolean;
}

/** 账号创建输入（管理员批量创建被试账号） */
export interface XinyiAccountCreateInput {
	account?: string;
	realName?: string;
	password?: string;
	participantNo?: string;
	projectId: XinyiId | null;
	schoolId: XinyiId | null;
	classId: XinyiId | null;
	gradeName?: string;
	gender?: string;
	ageRange?: string;
	isMinor: boolean;
}

/** Excel 导入数据行（继承账号创建字段 + 行号用于错误定位） */
export interface XinyiAccountImportRow extends XinyiAccountCreateInput {
	rowNo?: number;
}

/** Excel 批量导入输入 */
export interface XinyiAccountImportInput {
	rows: XinyiAccountImportRow[];
}

/** Excel 导入结果——成功/失败行数 + 详情 */
export interface XinyiAccountImportResult {
	successCount: number;
	failedCount: number;
	successRows: XinyiRecord[];
	failedRows: XinyiRecord[];
}

/** 开户表单的项目/学校/班级精简选项。 */
export interface XinyiAccountOption {
	id: XinyiId;
	name: string;
	code?: string | null;
	parentId?: XinyiId | null;
}

/** 普通系统用户管理中已具备学生角色、但尚未关联被试档案的候选账号。 */
export interface XinyiStudentAccountCandidate {
	userId: XinyiId;
	account: string;
	realName: string;
}

export interface XinyiAccountReadinessItem {
	code: string;
	status: 'Blocked' | 'Pending' | string;
	message: string;
	managementRoute?: string | null;
}

export interface XinyiAccountReadiness {
	participantId?: XinyiId | null;
	isReady: boolean;
	blockingItems: XinyiAccountReadinessItem[];
	workflowItems: XinyiAccountReadinessItem[];
}

export interface XinyiAccountFormInit {
	projects: XinyiAccountOption[];
	schools: XinyiAccountOption[];
	classes: XinyiAccountOption[];
	systemReadiness: XinyiAccountReadiness;
}

export interface XinyiLinkStudentAccountInput {
	userId: XinyiId | null;
	projectId: XinyiId | null;
	schoolId: XinyiId | null;
	classId: XinyiId | null;
	participantNo?: string;
	gradeName: string;
	gender: string;
	ageRange: string;
	isMinor: boolean;
}

export interface XinyiAccountProvisionOutput {
	rowNo?: number;
	account: string;
	realName: string;
	userId: XinyiId;
	participantId: XinyiId;
	participantNo: string;
	initialPassword?: string | null;
	status: string;
}

export interface XinyiLinkedAccountOutput {
	account: XinyiAccountProvisionOutput;
	readiness: XinyiAccountReadiness;
}

/** 被试生命周期操作输入（启用/禁用/重置密码等批量操作） */
export interface XinyiParticipantLifecycleInput {
	participantIds: XinyiId[];
}

/**
 * 开始训练会话输入。
 * taskId=0 表示由后端推荐任务（根据被试当前阶段推荐合适任务）。
 * taskType 可选指定任务类型（如需要特定任务时）。
 */
export interface XinyiStartSessionInput {
	taskId?: XinyiId | null;
	taskType?: number;
}

/** 后端返回的今日训练任务配置（含参数和难度规则 JSON） */
export interface XinyiTrainingTaskConfig {
	taskId: XinyiId;
	taskName?: string;
	taskType: number;
	version?: string;
	paramsJson?: string;
	difficultyRuleJson?: string;
}

/**
 * 学生端"今日"面板输出。
 * 包含：知情同意状态、设备检查状态、T0 量表、训练完成状态、
 * 当前阶段（门控步骤）、今日训练任务等。
 */
export interface XinyiTodayOutput {
	todayDate?: string;
	consentStatus: number;
	deviceChecked: boolean;
	hasT0ScaleTodo: boolean;
	todayTrainingFinished: boolean;
	currentStage: string;
	gatingStep: string;
	trainingTask?: XinyiTrainingTaskConfig | null;
	gentleReminder?: string | null;
	/** 是否已有 HRV 记录（仅布尔态，不展示指标） */
	hrvRecorded?: boolean;
	/** 训练负荷动态安全阀：是否建议今日休整充能 */
	restDayRecommended?: boolean;
	/** 安全阀触发原因（非诊断化） */
	restDayReason?: string;
	/** 安全阀温和提醒文案 */
	restDayMessage?: string;
}

/** 学生端匿名排行榜行（同班/同项目，不暴露真实姓名） */
export interface XinyiClientRankingRow {
	rank: number;
	displayName: string;
	points: number;
	finishedSessions?: number;
	isCurrent?: boolean;
}

/** 学生端消息 */
export interface XinyiNotificationItem {
	id: XinyiId;
	title: string;
	content: string;
	isRead: boolean;
	createTime?: string;
}

/** 量表提交输入（题目答案数组） */
export interface XinyiScaleSubmitInput {
	scaleId: XinyiId;
	timePoint: number;
	answers: Array<{ questionId: XinyiId; optionId?: XinyiId; score?: number }>;
}

/** 通知分页返回体（含未读计数） */
export interface XinyiNotificationPage {
	items: XinyiNotificationItem[];
	total: number;
	unreadCount: number;
}

/** 科研项目信息 */
export interface XinyiProject {
	id?: XinyiId;
	projectName: string;
	projectCode: string;
	piUserId?: XinyiId | null;
	schoolId?: XinyiId | null;
	startDate?: string | null;
	endDate?: string | null;
	sampleTarget?: number;
	timePointConfigJson?: string;
	status?: number;
}

/** 科研项目成员 */
export interface XinyiProjectMember {
	id?: XinyiId;
	projectId?: XinyiId;
	userId: XinyiId;
	roleCode: string;
}

/** RCT 分组定义（含盲标签和分配比例） */
export interface XinyiRctGroup {
	id?: XinyiId;
	projectId: XinyiId;
	groupCode: string;
	blindLabel: string;
	ratio: number;
	isLocked?: boolean;
	assignedCount?: number;
}

/** RCT 随机化输入（分层变量需与后端协商） */
export interface XinyiRctRandomizeInput {
	projectId: XinyiId;
	randomSeed: string;
	stratifyVariables: string[];
}

/** 数据请求/导出审批输入 */
export interface XinyiDataRequestInput {
	requestType: number;
	reason: string;
}

/** 审批操作输入 */
export interface XinyiApprovalInput {
	id: XinyiId;
	approved: boolean;
	remark: string;
}

/** 徽章定义（运营激励体系） */
export interface XinyiBadge {
	id?: XinyiId;
	name: string;
	ruleJson?: string;
	isEnabled: boolean;
}

/** 教师端班级下拉选项（含被试计数） */
export interface XinyiTeacherClassOption {
	classId: XinyiId;
	className: string;
	schoolId: XinyiId;
	participantCount: number;
}

export interface XinyiTeacherDashboard {
	schoolParticipants: number;
	classParticipants: number;
	weeklyActiveRate: number;
	averageCompletionRate: number;
	attentionCount: number;
	inactiveCount: number;
	weeklyScaleCompletionRate: number;
	pendingRisk: number;
}

export interface XinyiTeacherAttentionRow {
	participantId: XinyiId;
	participantNo: string;
	riskLevel: number;
	attentionReason: string;
	inactiveDays: number;
	lastTrainingDate?: string | null;
}

export interface XinyiTeacherWeeklyReport {
	weekStart: string;
	weekEnd: string;
	totalParticipants: number;
	trainedParticipants: number;
	trainingCompletionRate: number;
	riskHandledCount: number;
	referralCount: number;
	pendingRiskCount: number;
	suggestion?: string;
}

export interface XinyiTeacherReferral {
	id: XinyiId;
	participantId: XinyiId;
	participantNo: string;
	alertId?: XinyiId | null;
	referralTo: string;
	remark?: string;
	createTime: string;
}

export interface XinyiResearchScaleResponse {
	id: XinyiId;
	participantId: XinyiId;
	scaleId: XinyiId;
	timePoint: number;
	totalScore: number;
	feedback?: string;
	submittedTime: string;
}

export interface XinyiResearchScaleAnswer {
	id: XinyiId;
	responseId: XinyiId;
	questionId: XinyiId;
	optionId?: XinyiId | null;
	score: number;
}

export interface XinyiResearchDataIntegrity {
	participantCount: number;
	t0CompletedCount: number;
	validTrialCount: number;
	dataCompletenessRate: number;
	isLockReady: boolean;
	issues: string[];
}

export interface XinyiComplianceAuditEvent {
	id: XinyiId;
	action: string;
	summary: string;
	eventTime: string;
}

export interface XinyiComplianceDownloadLog {
	id: XinyiId;
	exportJobId: XinyiId;
	downloadUserId: XinyiId;
	downloadTime: string;
	ipAddress?: string;
	status: number;
	completedTime?: string | null;
	transferredBytes: number;
}

export interface XinyiComplianceRiskAudit {
	id: XinyiId;
	participantId: XinyiId;
	riskLevel: number;
	triggerReason: string;
	status: number;
}
