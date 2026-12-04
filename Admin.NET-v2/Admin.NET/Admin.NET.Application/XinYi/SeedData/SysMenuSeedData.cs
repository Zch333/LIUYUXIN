namespace Admin.NET.Application;

/// <summary>
/// 心忆轻训菜单种子数据。
/// </summary>
public class SysMenuSeedData : ISqlSugarEntitySeedData<SysMenu>
{
    private static readonly DateTime SeedTime = DateTime.Parse("2026-06-24 00:00:00");

    public IEnumerable<SysMenu> HasData()
    {
        var menus = new List<SysMenu>
        {
            new SysMenu { Id = 1320100000101, Pid = 0, Title = "心忆轻训", Path = "/xinyi", Name = "xinyi", Component = "Layout", Icon = "ele-Sunrise", Type = MenuTypeEnum.Dir, CreateTime = SeedTime, OrderNo = 200 },

            new SysMenu { Id = 1320100010101, Pid = 1320100000101, Title = "学生端", Path = "/xinyi/client", Name = "xinyiClient", Component = "Layout", Icon = "ele-Reading", Type = MenuTypeEnum.Dir, CreateTime = SeedTime, OrderNo = 100 },
            new SysMenu { Id = 1320100010201, Pid = 1320100010101, Title = "今日任务", Path = "/xinyi/client/today", Name = "xinyiClientToday", Component = "/xinyi-client/today/index", Permission = "xinyi:client:view", Icon = "ele-Calendar", Type = MenuTypeEnum.Menu, CreateTime = SeedTime, OrderNo = 100 },
            new SysMenu { Id = 1320100010301, Pid = 1320100010101, Title = "训练中心", Path = "/xinyi/client/training-center", Name = "xinyiClientTrainingCenter", Component = "/xinyi-client/training-center/index", Permission = "xinyi:client:training", Icon = "ele-Aim", Type = MenuTypeEnum.Menu, CreateTime = SeedTime, OrderNo = 110 },
            new SysMenu { Id = 1320100010401, Pid = 1320100010101, Title = "测评中心", Path = "/xinyi/client/scale-center", Name = "xinyiClientScaleCenter", Component = "/xinyi-client/scale-center/index", Permission = "xinyi:client:scale", Icon = "ele-DocumentChecked", Type = MenuTypeEnum.Menu, CreateTime = SeedTime, OrderNo = 120 },
            new SysMenu { Id = 1320100010501, Pid = 1320100010101, Title = "我的成长", Path = "/xinyi/client/growth", Name = "xinyiClientGrowth", Component = "/xinyi-client/growth/index", Permission = "xinyi:client:view", Icon = "ele-TrendCharts", Type = MenuTypeEnum.Menu, CreateTime = SeedTime, OrderNo = 130 },
            new SysMenu { Id = 1320100010601, Pid = 1320100010101, Title = "个人报告", Path = "/xinyi/client/report", Name = "xinyiClientReport", Component = "/xinyi-client/report/index", Permission = "xinyi:client:report", Icon = "ele-DataAnalysis", Type = MenuTypeEnum.Menu, CreateTime = SeedTime, OrderNo = 140 },
            new SysMenu { Id = 1320100010701, Pid = 1320100010101, Title = "知情同意", Path = "/xinyi/client/consent", Name = "xinyiClientConsent", Component = "/xinyi-client/consent/index", Permission = "xinyi:client:view", Icon = "ele-Document", Type = MenuTypeEnum.Menu, CreateTime = SeedTime, OrderNo = 150 },
            new SysMenu { Id = 1320100010801, Pid = 1320100010101, Title = "个人数据", Path = "/xinyi/client/data", Name = "xinyiClientData", Component = "/xinyi-client/data/index", Permission = "xinyi:client:data-request", Icon = "ele-FolderChecked", Type = MenuTypeEnum.Menu, CreateTime = SeedTime, OrderNo = 160 },
            new SysMenu { Id = 1320100010901, Pid = 1320100010101, Title = "设备检测", Path = "/xinyi/client/device-check", Name = "xinyiClientDeviceCheck", Component = "/xinyi-client/device-check/index", Permission = "xinyi:client:training", Icon = "ele-SetUp", Type = MenuTypeEnum.Menu, CreateTime = SeedTime, OrderNo = 170 },
            new SysMenu { Id = 1320100011001, Pid = 1320100010101, Title = "帮助与支持", Path = "/xinyi/client/help", Name = "xinyiClientHelp", Component = "/xinyi-client/help/index", Permission = "xinyi:client:view", Icon = "ele-Service", Type = MenuTypeEnum.Menu, CreateTime = SeedTime, OrderNo = 180 },
            new SysMenu { Id = 1320100011101, Pid = 1320100010101, Title = "消息中心", Path = "/xinyi/client/message-center", Name = "xinyiClientMessageCenter", Component = "/xinyi-client/message-center/index", Permission = "xinyi:client:view", Icon = "ele-Bell", Type = MenuTypeEnum.Menu, CreateTime = SeedTime, OrderNo = 190 },

            new SysMenu { Id = 1320100020101, Pid = 1320100000101, Title = "训练任务", Path = "/xinyi/training", Name = "xinyiTraining", Component = "Layout", Icon = "ele-Timer", Type = MenuTypeEnum.Dir, CreateTime = SeedTime, OrderNo = 200 },
            new SysMenu { Id = 1320100020201, Pid = 1320100020101, Title = "N-back", Path = "/xinyi/training/nback", Name = "xinyiTrainingNback", Component = "/xinyi-training/nback/index", Permission = "xinyi:client:training", Icon = "ele-Grid", Type = MenuTypeEnum.Menu, CreateTime = SeedTime, OrderNo = 100 },
            new SysMenu { Id = 1320100020301, Pid = 1320100020101, Title = "情绪 Stroop", Path = "/xinyi/training/stroop", Name = "xinyiTrainingStroop", Component = "/xinyi-training/stroop/index", Permission = "xinyi:client:training", Icon = "ele-Operation", Type = MenuTypeEnum.Menu, CreateTime = SeedTime, OrderNo = 110 },
            new SysMenu { Id = 1320100020401, Pid = 1320100020101, Title = "情绪记录", Path = "/xinyi/training/emotion-log", Name = "xinyiTrainingEmotionLog", Component = "/xinyi-training/emotion-log/index", Permission = "xinyi:client:training", Icon = "ele-EditPen", Type = MenuTypeEnum.Menu, CreateTime = SeedTime, OrderNo = 120 },
            new SysMenu { Id = 1320100020501, Pid = 1320100020101, Title = "空间广度", Path = "/xinyi/training/spatial-span", Name = "xinyiTrainingSpatialSpan", Component = "/xinyi-training/spatial-span/index", Permission = "xinyi:client:training", Icon = "ele-Coordinate", Type = MenuTypeEnum.Menu, CreateTime = SeedTime, OrderNo = 130 },
            new SysMenu { Id = 1320100020601, Pid = 1320100020101, Title = "数字倒背", Path = "/xinyi/training/digit-backward", Name = "xinyiTrainingDigitBackward", Component = "/xinyi-training/digit-backward/index", Permission = "xinyi:client:training", Icon = "ele-Sort", Type = MenuTypeEnum.Menu, CreateTime = SeedTime, OrderNo = 140 },
            new SysMenu { Id = 1320100020701, Pid = 1320100020101, Title = "对照阅读", Path = "/xinyi/training/control-reading", Name = "xinyiTrainingControlReading", Component = "/xinyi-training/control-reading/index", Permission = "xinyi:client:training", Icon = "ele-Reading", Type = MenuTypeEnum.Menu, CreateTime = SeedTime, OrderNo = 150 },
            new SysMenu { Id = 1320100020801, Pid = 1320100020101, Title = "点探测", Path = "/xinyi/training/dot-probe", Name = "xinyiTrainingDotProbe", Component = "/xinyi-training/dot-probe/index", Permission = "xinyi:client:training", Icon = "ele-Aim", Type = MenuTypeEnum.Menu, CreateTime = SeedTime, OrderNo = 160 },

            new SysMenu { Id = 1320100030101, Pid = 1320100000101, Title = "教师端", Path = "/xinyi/teacher", Name = "xinyiTeacher", Component = "Layout", Icon = "ele-School", Type = MenuTypeEnum.Dir, CreateTime = SeedTime, OrderNo = 300 },
            new SysMenu { Id = 1320100030201, Pid = 1320100030101, Title = "教师首页", Path = "/xinyi/teacher/dashboard", Name = "xinyiTeacherDashboard", Component = "/xinyi-teacher/dashboard/index", Permission = "xinyi:teacher:dashboard", Icon = "ele-Monitor", Type = MenuTypeEnum.Menu, CreateTime = SeedTime, OrderNo = 100 },
            new SysMenu { Id = 1320100030301, Pid = 1320100030101, Title = "学校总览", Path = "/xinyi/teacher/school-overview", Name = "xinyiTeacherSchoolOverview", Component = "/xinyi-teacher/school-overview/index", Permission = "xinyi:teacher:dashboard", Icon = "ele-School", Type = MenuTypeEnum.Menu, CreateTime = SeedTime, OrderNo = 105 },
            new SysMenu { Id = 1320100030401, Pid = 1320100030101, Title = "班级看板", Path = "/xinyi/teacher/class-board", Name = "xinyiTeacherClassBoard", Component = "/xinyi-teacher/class-board/index", Permission = "xinyi:teacher:class-view", Icon = "ele-Menu", Type = MenuTypeEnum.Menu, CreateTime = SeedTime, OrderNo = 110 },
            new SysMenu { Id = 1320100030501, Pid = 1320100030101, Title = "关注名单", Path = "/xinyi/teacher/risk-list", Name = "xinyiTeacherRiskList", Component = "/xinyi-teacher/risk-list/index", Permission = "xinyi:teacher:risk-view", Icon = "ele-Warning", Type = MenuTypeEnum.Menu, CreateTime = SeedTime, OrderNo = 120 },
            new SysMenu { Id = 1320100030601, Pid = 1320100030101, Title = "风险处理", Path = "/xinyi/teacher/risk-handle", Name = "xinyiTeacherRiskHandle", Component = "/xinyi-teacher/risk-handle/index", Permission = "xinyi:teacher:risk-handle", Icon = "ele-FirstAidKit", Type = MenuTypeEnum.Menu, CreateTime = SeedTime, OrderNo = 130 },
            new SysMenu { Id = 1320100030701, Pid = 1320100030101, Title = "转介记录", Path = "/xinyi/teacher/referral-record", Name = "xinyiTeacherReferralRecord", Component = "/xinyi-teacher/referral-record/index", Permission = "xinyi:teacher:referral", Icon = "ele-Connection", Type = MenuTypeEnum.Menu, CreateTime = SeedTime, OrderNo = 140 },
            new SysMenu { Id = 1320100030801, Pid = 1320100030101, Title = "教师周报", Path = "/xinyi/teacher/weekly-report", Name = "xinyiTeacherWeeklyReport", Component = "/xinyi-teacher/weekly-report/index", Permission = "xinyi:teacher:dashboard", Icon = "ele-Document", Type = MenuTypeEnum.Menu, CreateTime = SeedTime, OrderNo = 150 },

            new SysMenu { Id = 1320100040101, Pid = 1320100000101, Title = "科研端", Path = "/xinyi/research", Name = "xinyiResearch", Component = "Layout", Icon = "ele-Cpu", Type = MenuTypeEnum.Dir, CreateTime = SeedTime, OrderNo = 400 },
            new SysMenu { Id = 1320100040201, Pid = 1320100040101, Title = "研究项目", Path = "/xinyi/research/project", Name = "xinyiResearchProject", Component = "/xinyi-research/project/index", Permission = "xinyi:research:project", Icon = "ele-Files", Type = MenuTypeEnum.Menu, CreateTime = SeedTime, OrderNo = 100 },
            new SysMenu { Id = 1320100040301, Pid = 1320100040101, Title = "被试管理", Path = "/xinyi/research/participant", Name = "xinyiResearchParticipant", Component = "/xinyi-research/participant/index", Permission = "xinyi:research:participant", Icon = "ele-UserFilled", Type = MenuTypeEnum.Menu, CreateTime = SeedTime, OrderNo = 110 },
            new SysMenu { Id = 1320100040401, Pid = 1320100040101, Title = "RCT 分组", Path = "/xinyi/research/rct", Name = "xinyiResearchRct", Component = "/xinyi-research/rct/index", Permission = "xinyi:research:rct", Icon = "ele-Share", Type = MenuTypeEnum.Menu, CreateTime = SeedTime, OrderNo = 120 },
            new SysMenu { Id = 1320100040501, Pid = 1320100040101, Title = "对照组内容", Path = "/xinyi/research/control-content", Name = "xinyiResearchControlContent", Component = "/xinyi-research/control-content/index", Permission = "xinyi:research:rct", Icon = "ele-Notebook", Type = MenuTypeEnum.Menu, CreateTime = SeedTime, OrderNo = 125 },
            new SysMenu { Id = 1320100040601, Pid = 1320100040101, Title = "训练数据", Path = "/xinyi/research/training-data", Name = "xinyiResearchTrainingData", Component = "/xinyi-research/training-data/index", Permission = "xinyi:research:report", Icon = "ele-Histogram", Type = MenuTypeEnum.Menu, CreateTime = SeedTime, OrderNo = 130 },
            new SysMenu { Id = 1320100040701, Pid = 1320100040101, Title = "Trial 数据", Path = "/xinyi/research/trial-data", Name = "xinyiResearchTrialData", Component = "/xinyi-research/trial-data/index", Permission = "xinyi:research:report", Icon = "ele-DataLine", Type = MenuTypeEnum.Menu, CreateTime = SeedTime, OrderNo = 135 },
            new SysMenu { Id = 1320100040801, Pid = 1320100040101, Title = "测评数据", Path = "/xinyi/research/scale-data", Name = "xinyiResearchScaleData", Component = "/xinyi-research/scale-data/index", Permission = "xinyi:research:report", Icon = "ele-Tickets", Type = MenuTypeEnum.Menu, CreateTime = SeedTime, OrderNo = 140 },
            new SysMenu { Id = 1320100040901, Pid = 1320100040101, Title = "数据锁库", Path = "/xinyi/research/data-lock", Name = "xinyiResearchDataLock", Component = "/xinyi-research/data-lock/index", Permission = "xinyi:research:data-lock", Icon = "ele-Lock", Type = MenuTypeEnum.Menu, CreateTime = SeedTime, OrderNo = 150 },
            new SysMenu { Id = 1320100041001, Pid = 1320100040101, Title = "科研导出", Path = "/xinyi/research/export", Name = "xinyiResearchExport", Component = "/xinyi-research/export/index", Permission = "xinyi:research:export", Icon = "ele-Download", Type = MenuTypeEnum.Menu, CreateTime = SeedTime, OrderNo = 160 },
            new SysMenu { Id = 1320100041101, Pid = 1320100040101, Title = "HRV 记录", Path = "/xinyi/research/hrv", Name = "xinyiResearchHrv", Component = "/xinyi-research/hrv/index", Permission = "xinyi:research:report", Icon = "ele-Odometer", Type = MenuTypeEnum.Menu, CreateTime = SeedTime, OrderNo = 145 },

            new SysMenu { Id = 1320100050101, Pid = 1320100000101, Title = "管理配置", Path = "/xinyi/admin", Name = "xinyiAdmin", Component = "Layout", Icon = "ele-Setting", Type = MenuTypeEnum.Dir, CreateTime = SeedTime, OrderNo = 500 },
            new SysMenu { Id = 1320100050201, Pid = 1320100050101, Title = "学校管理", Path = "/xinyi/admin/school", Name = "xinyiAdminSchool", Component = "/xinyi-admin/school/index", Permission = "xinyi:admin:school", Icon = "ele-OfficeBuilding", Type = MenuTypeEnum.Menu, CreateTime = SeedTime, OrderNo = 100 },
            new SysMenu { Id = 1320100050301, Pid = 1320100050101, Title = "年级班级", Path = "/xinyi/admin/grade-class", Name = "xinyiAdminGradeClass", Component = "/xinyi-admin/grade-class/index", Permission = "xinyi:admin:school", Icon = "ele-Collection", Type = MenuTypeEnum.Menu, CreateTime = SeedTime, OrderNo = 110 },
            new SysMenu { Id = 1320100050401, Pid = 1320100050101, Title = "账号分配", Path = "/xinyi/admin/account", Name = "xinyiAdminAccount", Component = "/xinyi-admin/account/index", Permission = "xinyi:admin:account", Icon = "ele-User", Type = MenuTypeEnum.Menu, CreateTime = SeedTime, OrderNo = 120 },
            new SysMenu { Id = 1320100050501, Pid = 1320100050101, Title = "训练任务", Path = "/xinyi/admin/task", Name = "xinyiAdminTask", Component = "/xinyi-admin/task/index", Permission = "xinyi:admin:task", Icon = "ele-List", Type = MenuTypeEnum.Menu, CreateTime = SeedTime, OrderNo = 130 },
            new SysMenu { Id = 1320100050601, Pid = 1320100050101, Title = "训练计划", Path = "/xinyi/admin/training-plan", Name = "xinyiAdminTrainingPlan", Component = "/xinyi-admin/training-plan/index", Permission = "xinyi:admin:task", Icon = "ele-Calendar", Type = MenuTypeEnum.Menu, CreateTime = SeedTime, OrderNo = 135 },
            new SysMenu { Id = 1320100050701, Pid = 1320100050101, Title = "刺激材料", Path = "/xinyi/admin/stimulus", Name = "xinyiAdminStimulus", Component = "/xinyi-admin/stimulus/index", Permission = "xinyi:admin:task", Icon = "ele-Picture", Type = MenuTypeEnum.Menu, CreateTime = SeedTime, OrderNo = 140 },
            new SysMenu { Id = 1320100050801, Pid = 1320100050101, Title = "量表配置", Path = "/xinyi/admin/scale", Name = "xinyiAdminScale", Component = "/xinyi-admin/scale/index", Permission = "xinyi:admin:scale", Icon = "ele-Memo", Type = MenuTypeEnum.Menu, CreateTime = SeedTime, OrderNo = 150 },
            new SysMenu { Id = 1320100050901, Pid = 1320100050101, Title = "知情同意模板", Path = "/xinyi/admin/consent-template", Name = "xinyiAdminConsentTemplate", Component = "/xinyi-admin/consent-template/index", Permission = "xinyi:admin:content", Icon = "ele-DocumentCopy", Type = MenuTypeEnum.Menu, CreateTime = SeedTime, OrderNo = 160 },
            new SysMenu { Id = 1320100051001, Pid = 1320100050101, Title = "家长授权", Path = "/xinyi/admin/guardian-consent", Name = "xinyiAdminGuardianConsent", Component = "/xinyi-admin/guardian-consent/index", Permission = "xinyi:admin:account", Icon = "ele-Checked", Type = MenuTypeEnum.Menu, CreateTime = SeedTime, OrderNo = 165 },
            new SysMenu { Id = 1320100051101, Pid = 1320100050101, Title = "内容管理", Path = "/xinyi/admin/content", Name = "xinyiAdminContent", Component = "/xinyi-admin/content/index", Permission = "xinyi:admin:content", Icon = "ele-Notebook", Type = MenuTypeEnum.Menu, CreateTime = SeedTime, OrderNo = 170 },
            new SysMenu { Id = 1320100051201, Pid = 1320100050101, Title = "风险规则", Path = "/xinyi/admin/risk-rule", Name = "xinyiAdminRiskRule", Component = "/xinyi-admin/risk-rule/index", Permission = "xinyi:admin:audit", Icon = "ele-Warning", Type = MenuTypeEnum.Menu, CreateTime = SeedTime, OrderNo = 175 },
            new SysMenu { Id = 1320100051301, Pid = 1320100050101, Title = "审计查询", Path = "/xinyi/admin/audit", Name = "xinyiAdminAudit", Component = "/xinyi-admin/audit/index", Permission = "xinyi:admin:audit", Icon = "ele-View", Type = MenuTypeEnum.Menu, CreateTime = SeedTime, OrderNo = 180 },

            new SysMenu { Id = 1320100060101, Pid = 1320100000101, Title = "运营分析", Path = "/xinyi/operation", Name = "xinyiOperation", Component = "Layout", Icon = "ele-DataLine", Type = MenuTypeEnum.Dir, CreateTime = SeedTime, OrderNo = 600 },
            new SysMenu { Id = 1320100060201, Pid = 1320100060101, Title = "运营看板", Path = "/xinyi/operation/dashboard", Name = "xinyiOperationDashboard", Component = "/xinyi-operation/dashboard/index", Permission = "xinyi:operation:dashboard", Icon = "ele-Odometer", Type = MenuTypeEnum.Menu, CreateTime = SeedTime, OrderNo = 100 },
            new SysMenu { Id = 1320100060301, Pid = 1320100060101, Title = "星尘积分", Path = "/xinyi/operation/points", Name = "xinyiOperationPoints", Component = "/xinyi-operation/points/index", Permission = "xinyi:operation:growth", Icon = "ele-Star", Type = MenuTypeEnum.Menu, CreateTime = SeedTime, OrderNo = 110 },
            new SysMenu { Id = 1320100060401, Pid = 1320100060101, Title = "勋章管理", Path = "/xinyi/operation/badge", Name = "xinyiOperationBadge", Component = "/xinyi-operation/badge/index", Permission = "xinyi:operation:growth", Icon = "ele-Medal", Type = MenuTypeEnum.Menu, CreateTime = SeedTime, OrderNo = 120 },
            new SysMenu { Id = 1320100060501, Pid = 1320100060101, Title = "排行榜", Path = "/xinyi/operation/ranking", Name = "xinyiOperationRanking", Component = "/xinyi-operation/ranking/index", Permission = "xinyi:operation:ranking", Icon = "ele-Trophy", Type = MenuTypeEnum.Menu, CreateTime = SeedTime, OrderNo = 130 },
            new SysMenu { Id = 1320100060601, Pid = 1320100060101, Title = "留存分析", Path = "/xinyi/operation/retention", Name = "xinyiOperationRetention", Component = "/xinyi-operation/retention/index", Permission = "xinyi:operation:dashboard", Icon = "ele-RefreshRight", Type = MenuTypeEnum.Menu, CreateTime = SeedTime, OrderNo = 140 },

            new SysMenu { Id = 1320100070101, Pid = 1320100000101, Title = "合规审计", Path = "/xinyi/compliance", Name = "xinyiCompliance", Component = "Layout", Icon = "ele-Shield", Type = MenuTypeEnum.Dir, CreateTime = SeedTime, OrderNo = 700 },
            new SysMenu { Id = 1320100070201, Pid = 1320100070101, Title = "数据申请", Path = "/xinyi/compliance/data-request", Name = "xinyiComplianceDataRequest", Component = "/xinyi-compliance/data-request/index", Permission = "xinyi:compliance:data-request", Icon = "ele-Tickets", Type = MenuTypeEnum.Menu, CreateTime = SeedTime, OrderNo = 100 },
            new SysMenu { Id = 1320100070301, Pid = 1320100070101, Title = "导出审批", Path = "/xinyi/compliance/export-approve", Name = "xinyiComplianceExportApprove", Component = "/xinyi-compliance/export-approve/index", Permission = "xinyi:compliance:export-approve", Icon = "ele-Finished", Type = MenuTypeEnum.Menu, CreateTime = SeedTime, OrderNo = 110 },
            new SysMenu { Id = 1320100070401, Pid = 1320100070101, Title = "下载日志", Path = "/xinyi/compliance/download-log", Name = "xinyiComplianceDownloadLog", Component = "/xinyi-compliance/download-log/index", Permission = "xinyi:compliance:audit", Icon = "ele-Download", Type = MenuTypeEnum.Menu, CreateTime = SeedTime, OrderNo = 120 },
            new SysMenu { Id = 1320100070501, Pid = 1320100070101, Title = "操作审计", Path = "/xinyi/compliance/audit", Name = "xinyiComplianceAudit", Component = "/xinyi-compliance/audit/index", Permission = "xinyi:compliance:audit", Icon = "ele-View", Type = MenuTypeEnum.Menu, CreateTime = SeedTime, OrderNo = 130 },
            new SysMenu { Id = 1320100070601, Pid = 1320100070101, Title = "风险规则", Path = "/xinyi/compliance/risk-rule", Name = "xinyiComplianceRiskRule", Component = "/xinyi-compliance/risk-rule/index", Permission = "xinyi:compliance:audit", Icon = "ele-Warning", Type = MenuTypeEnum.Menu, CreateTime = SeedTime, OrderNo = 140 },
        };

        AddApiButtons(menus);
        return menus;
    }

    private static void AddApiButtons(List<SysMenu> menus)
    {
        var buttons = new (long Pid, string Title, string Permission)[]
        {
            (1320100050201, "查询", "xinyi:admin:school:page"),
            (1320100050201, "保存", "xinyi:admin:school"),
            (1320100050301, "查询", "xinyi:admin:class:page"),
            (1320100050301, "保存", "xinyi:admin:class"),
            (1320100050401, "创建账号", "xinyi:admin:account:create"),
            (1320100050401, "批量导入", "xinyi:admin:account:import"),
            (1320100050401, "重置密码", "xinyi:admin:account:reset-password"),
            (1320100050401, "启用账号", "xinyi:admin:account:enable"),
            (1320100050401, "禁用账号", "xinyi:admin:account:disable"),
            (1320100050401, "被试查询", "xinyi:admin:participant:page"),
            (1320100050501, "查询", "xinyi:admin:task:page"),
            (1320100050501, "保存", "xinyi:admin:task"),
            (1320100050601, "查询", "xinyi:admin:training-plan:page"),
            (1320100050601, "保存", "xinyi:admin:training-plan"),
            (1320100050701, "查询", "xinyi:admin:stimulus:page"),
            (1320100050701, "保存", "xinyi:admin:stimulus"),
            (1320100050801, "查询", "xinyi:admin:scale:page"),
            (1320100050801, "保存", "xinyi:admin:scale"),
            (1320100050901, "查询", "xinyi:admin:consent-template:page"),
            (1320100050901, "保存", "xinyi:admin:consent-template"),
            (1320100051001, "查询", "xinyi:admin:guardian-consent:page"),
            (1320100051001, "保存", "xinyi:admin:guardian-consent"),
            (1320100051101, "查询", "xinyi:admin:content:page"),
            (1320100051101, "保存", "xinyi:admin:content"),
            (1320100051201, "查询", "xinyi:admin:risk-rule:page"),
            (1320100051201, "保存", "xinyi:admin:risk-rule"),
            (1320100051301, "查询", "xinyi:admin:audit:page"),
            (1320100051301, "审计查询访问", "xinyi:admin:audit"),

            (1320100010201, "学生基础访问", "xinyi:client:view"),
            (1320100010201, "当前学生", "xinyi:client:me"),
            (1320100010201, "今日任务", "xinyi:client:today"),
            (1320100010701, "当前同意", "xinyi:client:consent:current"),
            (1320100010701, "签署同意", "xinyi:client:consent:sign"),
            (1320100010901, "检测配置", "xinyi:client:device:check-config"),
            (1320100010901, "提交检测", "xinyi:client:device:check-result"),
            (1320100010301, "今日计划", "xinyi:client:training:today-plan"),
            (1320100010301, "任务配置", "xinyi:client:training:task"),
            (1320100010301, "开始Session", "xinyi:client:training:session:start"),
            (1320100010301, "上传Session", "xinyi:client:training:session:upload"),
            (1320100010301, "完成Session", "xinyi:client:training:session:finish"),
            (1320100010401, "量表测评访问", "xinyi:client:scale"),
            (1320100010401, "待测评", "xinyi:client:scale:todo"),
            (1320100010401, "提交测评", "xinyi:client:scale:submit"),
            (1320100010501, "成长摘要", "xinyi:client:growth:summary"),
            (1320100010601, "我的报告", "xinyi:client:report:my"),
            (1320100010801, "提交申请", "xinyi:client:data-request"),

            (1320100030201, "教师首页", "xinyi:teacher:dashboard"),
            (1320100030401, "班级查看", "xinyi:teacher:class-view"),
            (1320100030401, "班级概览", "xinyi:teacher:class:summary"),
            (1320100030501, "关注名单查看", "xinyi:teacher:risk-view"),
            (1320100030501, "关注名单", "xinyi:teacher:class:risk-list"),
            (1320100030501, "被试摘要", "xinyi:teacher:participant:summary"),
            (1320100030601, "风险处置", "xinyi:teacher:risk-handle"),
            (1320100030601, "风险处理", "xinyi:teacher:risk:handle"),
            (1320100030701, "危机转介", "xinyi:teacher:referral"),
            (1320100030701, "转介查询", "xinyi:teacher:referral:page"),

            (1320100040201, "查询", "xinyi:research:project:page"),
            (1320100040201, "保存", "xinyi:research:project"),
            (1320100040301, "被试查看", "xinyi:research:participant"),
            (1320100040301, "查询", "xinyi:research:participant:page"),
            (1320100040401, "RCT管理", "xinyi:research:rct"),
            (1320100040401, "随机分组", "xinyi:research:rct:randomize"),
            (1320100040401, "锁定分组", "xinyi:research:rct:lock"),
            (1320100040601, "科研报表查询", "xinyi:research:report"),
            (1320100040601, "Session查询", "xinyi:research:training:session:page"),
            (1320100040701, "Trial查询", "xinyi:research:training:session:trials"),
            (1320100040801, "响应查询", "xinyi:research:scale:response:page"),
            (1320100040801, "答案查询", "xinyi:research:scale:response:answers"),
            (1320100040901, "锁库", "xinyi:research:data-lock"),
            (1320100041001, "科研导出操作", "xinyi:research:export"),
            (1320100041001, "导出申请", "xinyi:research:export:apply"),

            (1320100060201, "运营看板", "xinyi:operation:dashboard"),
            (1320100060601, "留存分析", "xinyi:operation:retention"),
            (1320100060401, "勋章查询", "xinyi:operation:badge:page"),
            (1320100060401, "勋章保存", "xinyi:operation:badge"),
            (1320100060501, "排行榜", "xinyi:operation:ranking"),
            (1320100060301, "积分成长", "xinyi:operation:growth"),

            (1320100070201, "数据申请处理", "xinyi:compliance:data-request"),
            (1320100070201, "数据申请查询", "xinyi:compliance:data-request:page"),
            (1320100070201, "数据申请审批", "xinyi:compliance:data-request:approve"),
            (1320100070301, "导出审批处理", "xinyi:compliance:export-approve"),
            (1320100070301, "导出查询", "xinyi:compliance:export:page"),
            (1320100070301, "导出审批", "xinyi:compliance:export:approve"),
            (1320100070401, "下载日志", "xinyi:compliance:download-log:page"),
            (1320100070501, "操作审计", "xinyi:compliance:audit:page"),
            (1320100070501, "知情同意记录", "xinyi:compliance:consent:page"),
            (1320100070501, "家长授权记录", "xinyi:compliance:guardian-consent:page"),
            (1320100070501, "风险审计", "xinyi:compliance:risk-audit:page"),
            (1320100070501, "锁库审计", "xinyi:compliance:data-lock:page"),
        };

        menus.AddRange(buttons.Select((button, index) => new SysMenu
        {
            Id = CommonUtil.GetFixedHashCode($"xinyi-api:{button.Permission}", 1300000000000),
            Pid = button.Pid,
            Title = button.Title,
            Permission = button.Permission,
            Type = MenuTypeEnum.Btn,
            CreateTime = SeedTime,
            OrderNo = 1000 + index
        }));
    }
}
