/**
 * 心忆轻训权限码目录（保留项 #16）。
 * 与后端 `XyPermissionCodes` / `SysMenuSeedData.Permission` 同源。
 * 前端 `v-auth` 与按钮显隐应引用本常量，禁止散落魔法字符串。
 */
export const XyPermission = {
	// 学生端
	ClientView: 'xinyi:client:view',
	ClientTraining: 'xinyi:client:training',
	ClientScale: 'xinyi:client:scale',
	ClientReport: 'xinyi:client:report',
	ClientDataRequest: 'xinyi:client:data-request',

	// 教师端
	TeacherDashboard: 'xinyi:teacher:dashboard',
	TeacherClassView: 'xinyi:teacher:class-view',
	TeacherRiskView: 'xinyi:teacher:risk-view',
	TeacherRiskHandle: 'xinyi:teacher:risk-handle',
	TeacherReferral: 'xinyi:teacher:referral',

	// 科研端
	ResearchProject: 'xinyi:research:project',
	ResearchParticipant: 'xinyi:research:participant',
	ResearchRct: 'xinyi:research:rct',
	ResearchReport: 'xinyi:research:report',
	ResearchDataLock: 'xinyi:research:data-lock',
	ResearchExport: 'xinyi:research:export',

	// 学校管理
	AdminSchool: 'xinyi:admin:school',
	AdminAccount: 'xinyi:admin:account',
	AdminTask: 'xinyi:admin:task',
	AdminScale: 'xinyi:admin:scale',
	AdminContent: 'xinyi:admin:content',
	AdminAudit: 'xinyi:admin:audit',

	// 运营
	OperationDashboard: 'xinyi:operation:dashboard',
	OperationGrowth: 'xinyi:operation:growth',
	OperationRanking: 'xinyi:operation:ranking',

	// 合规
	ComplianceDataRequest: 'xinyi:compliance:data-request',
	ComplianceExportApprove: 'xinyi:compliance:export-approve',
	ComplianceAudit: 'xinyi:compliance:audit',
} as const;

export type XyPermissionCode = (typeof XyPermission)[keyof typeof XyPermission];
