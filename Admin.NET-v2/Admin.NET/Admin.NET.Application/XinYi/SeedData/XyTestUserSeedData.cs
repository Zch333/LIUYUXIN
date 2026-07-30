namespace Admin.NET.Application;

// ============================================================================
// 心忆轻训测试账号与档案种子数据
// 幂等：所有记录使用固定 Id，重复执行不重复插入。
// 提供覆盖各角色的测试账号，其中 3 个学生被试分别处于：
//   - 已就绪（可训练）
//   - 待签署知情同意
//   - 待完成 T0 基线测评
// ============================================================================

/// <summary>
/// 心忆轻训测试账号种子。
/// </summary>
[IgnoreUpdateSeed]
public class XyTestUserSeedData : ISqlSugarEntitySeedData<SysUser>
{
    private static readonly DateTime SeedTime = DateTime.Parse("2026-06-24 00:00:00");

    public IEnumerable<SysUser> HasData()
    {
        var encryptPassword = CryptogramUtil.Encrypt(new SysConfigSeedData().HasData().First(u => u.Code == ConfigConst.SysPassword).Value);
        var posList = new SysPosSeedData().HasData().ToList();
        var defaultOrgId = SqlSugarConst.DefaultTenantId;
        var defaultTenantId = SqlSugarConst.DefaultTenantId;
        var defaultPosId = posList.First(u => u.Code == "qt").Id;

        return new[]
        {
            new SysUser{ Id=1300000000201, Account="xinyi_student_ready", Password=encryptPassword, NickName="心忆已就绪学生", RealName="心忆已就绪学生", Phone="08012340001", Birthday=DateTime.Parse("2010-01-01"), Age=16, Sex=GenderEnum.Male, AccountType=AccountTypeEnum.NormalUser, Remark="已签署知情同意、已监护人授权、已基线、可训练", CreateTime=SeedTime, OrgId=defaultOrgId, PosId=defaultPosId, TenantId=defaultTenantId },
            new SysUser{ Id=1300000000202, Account="xinyi_student_pending", Password=encryptPassword, NickName="心忆待同意学生", RealName="心忆待同意学生", Phone="08012340002", Birthday=DateTime.Parse("2010-02-01"), Age=16, Sex=GenderEnum.Female, AccountType=AccountTypeEnum.NormalUser, Remark="待签署知情同意", CreateTime=SeedTime, OrgId=defaultOrgId, PosId=defaultPosId, TenantId=defaultTenantId },
            new SysUser{ Id=1300000000203, Account="xinyi_student_baseline", Password=encryptPassword, NickName="心忆待基线学生", RealName="心忆待基线学生", Phone="08012340003", Birthday=DateTime.Parse("2010-03-01"), Age=16, Sex=GenderEnum.Male, AccountType=AccountTypeEnum.NormalUser, Remark="已签署知情同意、已监护人授权、待完成 T0 基线", CreateTime=SeedTime, OrgId=defaultOrgId, PosId=defaultPosId, TenantId=defaultTenantId },
            new SysUser{ Id=1300000000204, Account="xinyi_teacher", Password=encryptPassword, NickName="心忆教师", RealName="心忆教师", Phone="08012340004", Birthday=DateTime.Parse("1985-01-01"), Age=41, Sex=GenderEnum.Female, AccountType=AccountTypeEnum.NormalUser, Remark="心忆教师测试账号", CreateTime=SeedTime, OrgId=defaultOrgId, PosId=defaultPosId, TenantId=defaultTenantId },
            new SysUser{ Id=1300000000205, Account="xinyi_class_advisor", Password=encryptPassword, NickName="心忆班主任", RealName="心忆班主任", Phone="08012340005", Birthday=DateTime.Parse("1986-01-01"), Age=40, Sex=GenderEnum.Female, AccountType=AccountTypeEnum.NormalUser, Remark="心忆班主任测试账号", CreateTime=SeedTime, OrgId=defaultOrgId, PosId=defaultPosId, TenantId=defaultTenantId },
            new SysUser{ Id=1300000000206, Account="xinyi_psychological_commissioner", Password=encryptPassword, NickName="心忆心理委员", RealName="心忆心理委员", Phone="08012340006", Birthday=DateTime.Parse("2008-01-01"), Age=18, Sex=GenderEnum.Male, AccountType=AccountTypeEnum.NormalUser, Remark="心忆心理委员测试账号", CreateTime=SeedTime, OrgId=defaultOrgId, PosId=defaultPosId, TenantId=defaultTenantId },
            new SysUser{ Id=1300000000207, Account="xinyi_project_owner", Password=encryptPassword, NickName="心忆项目负责人", RealName="心忆项目负责人", Phone="08012340007", Birthday=DateTime.Parse("1980-01-01"), Age=46, Sex=GenderEnum.Male, AccountType=AccountTypeEnum.NormalUser, Remark="心忆项目负责人测试账号", CreateTime=SeedTime, OrgId=defaultOrgId, PosId=defaultPosId, TenantId=defaultTenantId },
            new SysUser{ Id=1300000000208, Account="xinyi_pi", Password=encryptPassword, NickName="心忆 PI", RealName="心忆 PI", Phone="08012340008", Birthday=DateTime.Parse("1978-01-01"), Age=48, Sex=GenderEnum.Female, AccountType=AccountTypeEnum.NormalUser, Remark="心忆 PI 测试账号", CreateTime=SeedTime, OrgId=defaultOrgId, PosId=defaultPosId, TenantId=defaultTenantId },
            new SysUser{ Id=1300000000209, Account="xinyi_data_analyst", Password=encryptPassword, NickName="心忆数据分析员", RealName="心忆数据分析员", Phone="08012340009", Birthday=DateTime.Parse("1988-01-01"), Age=38, Sex=GenderEnum.Male, AccountType=AccountTypeEnum.NormalUser, Remark="心忆数据分析员测试账号", CreateTime=SeedTime, OrgId=defaultOrgId, PosId=defaultPosId, TenantId=defaultTenantId },
            new SysUser{ Id=1300000000210, Account="xinyi_school_admin", Password=encryptPassword, NickName="心忆学校管理员", RealName="心忆学校管理员", Phone="08012340010", Birthday=DateTime.Parse("1982-01-01"), Age=44, Sex=GenderEnum.Female, AccountType=AccountTypeEnum.NormalUser, Remark="心忆学校管理员测试账号", CreateTime=SeedTime, OrgId=defaultOrgId, PosId=defaultPosId, TenantId=defaultTenantId },
            new SysUser{ Id=1300000000211, Account="xinyi_system_admin", Password=encryptPassword, NickName="心忆系统管理员", RealName="心忆系统管理员", Phone="08012340011", Birthday=DateTime.Parse("1980-01-01"), Age=46, Sex=GenderEnum.Male, AccountType=AccountTypeEnum.NormalUser, Remark="心忆系统管理员测试账号", CreateTime=SeedTime, OrgId=defaultOrgId, PosId=defaultPosId, TenantId=defaultTenantId },
            new SysUser{ Id=1300000000212, Account="xinyi_compliance_officer", Password=encryptPassword, NickName="心忆合规专员", RealName="心忆合规专员", Phone="08012340012", Birthday=DateTime.Parse("1984-01-01"), Age=42, Sex=GenderEnum.Female, AccountType=AccountTypeEnum.NormalUser, Remark="心忆合规专员测试账号", CreateTime=SeedTime, OrgId=defaultOrgId, PosId=defaultPosId, TenantId=defaultTenantId },
            new SysUser{ Id=1300000000213, Account="xinyi_demo_viewer", Password=encryptPassword, NickName="心忆演示访客", RealName="心忆演示访客", Phone="08012340013", Birthday=DateTime.Parse("2000-01-01"), Age=26, Sex=GenderEnum.Male, AccountType=AccountTypeEnum.NormalUser, Remark="心忆演示访客测试账号", CreateTime=SeedTime, OrgId=defaultOrgId, PosId=defaultPosId, TenantId=defaultTenantId },
            new SysUser{ Id=1300000000214, Account="xinyi_operation_manager", Password=encryptPassword, NickName="心忆运营经理", RealName="心忆运营经理", Phone="08012340014", Birthday=DateTime.Parse("1983-01-01"), Age=43, Sex=GenderEnum.Male, AccountType=AccountTypeEnum.NormalUser, Remark="心忆运营经理测试账号", CreateTime=SeedTime, OrgId=defaultOrgId, PosId=defaultPosId, TenantId=defaultTenantId },
        };
    }
}

/// <summary>
/// 心忆轻训测试账号角色绑定种子。
/// </summary>
public class XyTestUserRoleSeedData : ISqlSugarEntitySeedData<SysUserRole>
{
    public IEnumerable<SysUserRole> HasData()
    {
        var userList = new XyTestUserSeedData().HasData().ToList();
        var roleList = new XySysRoleSeedData().HasData().ToList();

        long UserId(string account) => userList.First(u => u.Account == account).Id;
        long RoleId(string code) => roleList.First(u => u.Code == code).Id;

        return new[]
        {
            new SysUserRole{ Id=1300000000201, UserId=UserId("xinyi_student_ready"), RoleId=RoleId("xinyi_student") },
            new SysUserRole{ Id=1300000000202, UserId=UserId("xinyi_student_pending"), RoleId=RoleId("xinyi_student") },
            new SysUserRole{ Id=1300000000203, UserId=UserId("xinyi_student_baseline"), RoleId=RoleId("xinyi_student") },
            new SysUserRole{ Id=1300000000204, UserId=UserId("xinyi_teacher"), RoleId=RoleId("xinyi_teacher") },
            new SysUserRole{ Id=1300000000205, UserId=UserId("xinyi_class_advisor"), RoleId=RoleId("xinyi_class_advisor") },
            new SysUserRole{ Id=1300000000206, UserId=UserId("xinyi_psychological_commissioner"), RoleId=RoleId("xinyi_psychological_commissioner") },
            new SysUserRole{ Id=1300000000207, UserId=UserId("xinyi_project_owner"), RoleId=RoleId("xinyi_project_owner") },
            new SysUserRole{ Id=1300000000208, UserId=UserId("xinyi_pi"), RoleId=RoleId("xinyi_pi") },
            new SysUserRole{ Id=1300000000209, UserId=UserId("xinyi_data_analyst"), RoleId=RoleId("xinyi_data_analyst") },
            new SysUserRole{ Id=1300000000210, UserId=UserId("xinyi_school_admin"), RoleId=RoleId("xinyi_school_admin") },
            new SysUserRole{ Id=1300000000211, UserId=UserId("xinyi_system_admin"), RoleId=RoleId("xinyi_system_admin") },
            new SysUserRole{ Id=1300000000212, UserId=UserId("xinyi_compliance_officer"), RoleId=RoleId("xinyi_compliance_officer") },
            new SysUserRole{ Id=1300000000213, UserId=UserId("xinyi_demo_viewer"), RoleId=RoleId("xinyi_demo_viewer") },
            new SysUserRole{ Id=1300000000214, UserId=UserId("xinyi_operation_manager"), RoleId=RoleId("xinyi_operation_manager") },
        };
    }
}

/// <summary>
/// 心忆轻训学生被试档案种子。
/// </summary>
public class XyTestParticipantSeedData : ISqlSugarEntitySeedData<XyParticipant>
{
    private static readonly DateTime SeedTime = DateTime.Parse("2026-06-24 00:00:00");

    public IEnumerable<XyParticipant> HasData()
    {
        var userList = new XyTestUserSeedData().HasData().ToList();
        var defaultOrgId = SqlSugarConst.DefaultTenantId;
        var defaultTenantId = SqlSugarConst.DefaultTenantId;
        var pilotProjectId = 1320200000201L;
        var pilotSchoolId = 1320200000001L;
        var pilotClassId = 1320200000101L;

        long UserId(string account) => userList.First(u => u.Account == account).Id;

        return new[]
        {
            new XyParticipant
            {
                Id = 1320200001001,
                UserId = UserId("xinyi_student_ready"),
                ParticipantNo = "XY-001",
                ProjectId = pilotProjectId,
                SchoolId = pilotSchoolId,
                ClassId = pilotClassId,
                GradeName = "初一",
                Gender = "Male",
                AgeRange = "12-14岁",
                IsMinor = true,
                ConsentStatus = XyConsentStatusEnum.Signed,
                GuardianConsentStatus = XyConsentStatusEnum.OfflineGuardianConfirmed,
                RiskLevel = XyRiskLevelEnum.Green,
                Status = XyParticipantStatusEnum.Training,
                CreateTime = SeedTime,
                OrgId = defaultOrgId,
                TenantId = defaultTenantId,
            },
            new XyParticipant
            {
                Id = 1320200001002,
                UserId = UserId("xinyi_student_pending"),
                ParticipantNo = "XY-002",
                ProjectId = pilotProjectId,
                SchoolId = pilotSchoolId,
                ClassId = pilotClassId,
                GradeName = "初一",
                Gender = "Female",
                AgeRange = "12-14岁",
                IsMinor = true,
                ConsentStatus = XyConsentStatusEnum.Unsigned,
                GuardianConsentStatus = XyConsentStatusEnum.GuardianPending,
                RiskLevel = XyRiskLevelEnum.Green,
                Status = XyParticipantStatusEnum.PendingConsent,
                CreateTime = SeedTime,
                OrgId = defaultOrgId,
                TenantId = defaultTenantId,
            },
            new XyParticipant
            {
                Id = 1320200001003,
                UserId = UserId("xinyi_student_baseline"),
                ParticipantNo = "XY-003",
                ProjectId = pilotProjectId,
                SchoolId = pilotSchoolId,
                ClassId = pilotClassId,
                GradeName = "初一",
                Gender = "Male",
                AgeRange = "12-14岁",
                IsMinor = true,
                ConsentStatus = XyConsentStatusEnum.Signed,
                GuardianConsentStatus = XyConsentStatusEnum.OfflineGuardianConfirmed,
                RiskLevel = XyRiskLevelEnum.Green,
                Status = XyParticipantStatusEnum.PendingBaseline,
                CreateTime = SeedTime,
                OrgId = defaultOrgId,
                TenantId = defaultTenantId,
            },
        };
    }
}

/// <summary>
/// 心忆轻训项目成员种子（教师/科研/合规角色需要关联项目）。
/// </summary>
public class XyTestProjectMemberSeedData : ISqlSugarEntitySeedData<XyProjectMember>
{
    private static readonly DateTime SeedTime = DateTime.Parse("2026-06-24 00:00:00");

    public IEnumerable<XyProjectMember> HasData()
    {
        var userList = new XyTestUserSeedData().HasData().ToList();
        var defaultOrgId = SqlSugarConst.DefaultTenantId;
        var defaultTenantId = SqlSugarConst.DefaultTenantId;
        var pilotProjectId = 1320200000201L;

        long UserId(string account) => userList.First(u => u.Account == account).Id;

        return new[]
        {
            new XyProjectMember { Id = 1320200001101, ProjectId = pilotProjectId, UserId = UserId("xinyi_teacher"), RoleCode = "Teacher", CreateTime = SeedTime, OrgId = defaultOrgId, TenantId = defaultTenantId },
            new XyProjectMember { Id = 1320200001102, ProjectId = pilotProjectId, UserId = UserId("xinyi_class_advisor"), RoleCode = "Advisor", CreateTime = SeedTime, OrgId = defaultOrgId, TenantId = defaultTenantId },
            new XyProjectMember { Id = 1320200001103, ProjectId = pilotProjectId, UserId = UserId("xinyi_project_owner"), RoleCode = "Owner", CreateTime = SeedTime, OrgId = defaultOrgId, TenantId = defaultTenantId },
            new XyProjectMember { Id = 1320200001104, ProjectId = pilotProjectId, UserId = UserId("xinyi_pi"), RoleCode = "PI", CreateTime = SeedTime, OrgId = defaultOrgId, TenantId = defaultTenantId },
            new XyProjectMember { Id = 1320200001105, ProjectId = pilotProjectId, UserId = UserId("xinyi_data_analyst"), RoleCode = "Analyst", CreateTime = SeedTime, OrgId = defaultOrgId, TenantId = defaultTenantId },
            new XyProjectMember { Id = 1320200001106, ProjectId = pilotProjectId, UserId = UserId("xinyi_compliance_officer"), RoleCode = "Compliance", CreateTime = SeedTime, OrgId = defaultOrgId, TenantId = defaultTenantId },
        };
    }
}

/// <summary>
/// 心忆轻训测试被试知情同意签署记录种子。
/// </summary>
public class XyTestConsentSeedData : ISqlSugarEntitySeedData<XyConsentRecord>
{
    private static readonly DateTime SeedTime = DateTime.Parse("2026-06-24 00:00:00");

    public IEnumerable<XyConsentRecord> HasData()
    {
        var defaultOrgId = SqlSugarConst.DefaultTenantId;
        var defaultTenantId = SqlSugarConst.DefaultTenantId;
        var templateId = 1320200000701L;
        var templateVersion = "v1.0";

        return new[]
        {
            new XyConsentRecord
            {
                Id = 1320200001201,
                ParticipantId = 1320200001001,
                TemplateId = templateId,
                TemplateVersion = templateVersion,
                Status = XyConsentStatusEnum.Signed,
                SignedTime = SeedTime,
                SignatureHash = XyHash.Sha256("XY-001:1320200000701"),
                CreateTime = SeedTime,
                OrgId = defaultOrgId,
                TenantId = defaultTenantId,
            },
            new XyConsentRecord
            {
                Id = 1320200001202,
                ParticipantId = 1320200001003,
                TemplateId = templateId,
                TemplateVersion = templateVersion,
                Status = XyConsentStatusEnum.Signed,
                SignedTime = SeedTime,
                SignatureHash = XyHash.Sha256("XY-003:1320200000701"),
                CreateTime = SeedTime,
                OrgId = defaultOrgId,
                TenantId = defaultTenantId,
            },
        };
    }
}

/// <summary>
/// 心忆轻训测试被试监护人授权种子（未成年人线下授权）。
/// </summary>
public class XyTestGuardianConsentSeedData : ISqlSugarEntitySeedData<XyGuardianConsent>
{
    private static readonly DateTime SeedTime = DateTime.Parse("2026-06-24 00:00:00");

    public IEnumerable<XyGuardianConsent> HasData()
    {
        var defaultOrgId = SqlSugarConst.DefaultTenantId;
        var defaultTenantId = SqlSugarConst.DefaultTenantId;

        return new[]
        {
            new XyGuardianConsent
            {
                Id = 1320200001301,
                ParticipantId = 1320200001001,
                GuardianName = "张家长",
                Status = XyConsentStatusEnum.OfflineGuardianConfirmed,
                CreateTime = SeedTime,
                OrgId = defaultOrgId,
                TenantId = defaultTenantId,
            },
            new XyGuardianConsent
            {
                Id = 1320200001302,
                ParticipantId = 1320200001003,
                GuardianName = "李家长",
                Status = XyConsentStatusEnum.OfflineGuardianConfirmed,
                CreateTime = SeedTime,
                OrgId = defaultOrgId,
                TenantId = defaultTenantId,
            },
        };
    }
}

/// <summary>
/// 心忆轻训测试被试训练计划种子。
/// </summary>
public class XyTestTrainingPlanSeedData : ISqlSugarEntitySeedData<XyTrainingPlan>
{
    private static readonly DateTime SeedTime = DateTime.Parse("2026-06-24 00:00:00");

    public IEnumerable<XyTrainingPlan> HasData()
    {
        var defaultOrgId = SqlSugarConst.DefaultTenantId;
        var defaultTenantId = SqlSugarConst.DefaultTenantId;

        return new[]
        {
            new XyTrainingPlan
            {
                Id = 1320200001401,
                Name = "试点学生默认训练计划",
                ProjectId = 1320200000201,
                ParticipantId = 1320200001001,
                StartDate = SeedTime,
                EndDate = SeedTime.AddDays(84),
                IsEnabled = true,
                CreateTime = SeedTime,
                OrgId = defaultOrgId,
                TenantId = defaultTenantId,
            },
        };
    }
}

/// <summary>
/// 心忆轻训测试被试训练计划条目种子。
/// </summary>
public class XyTestTrainingPlanItemSeedData : ISqlSugarEntitySeedData<XyTrainingPlanItem>
{
    private static readonly DateTime SeedTime = DateTime.Parse("2026-06-24 00:00:00");

    public IEnumerable<XyTrainingPlanItem> HasData()
    {
        var defaultOrgId = SqlSugarConst.DefaultTenantId;
        var defaultTenantId = SqlSugarConst.DefaultTenantId;

        return new[]
        {
            new XyTrainingPlanItem
            {
                Id = 1320200001501,
                PlanId = 1320200001401,
                TaskId = 1320200000301,
                DayNo = 1,
                SortNo = 1,
                CreateTime = SeedTime,
                OrgId = defaultOrgId,
                TenantId = defaultTenantId,
            },
            new XyTrainingPlanItem
            {
                Id = 1320200001502,
                PlanId = 1320200001401,
                TaskId = 1320200000302,
                DayNo = 2,
                SortNo = 1,
                CreateTime = SeedTime,
                OrgId = defaultOrgId,
                TenantId = defaultTenantId,
            },
        };
    }
}

/// <summary>
/// 已就绪学生 T0 基线答卷种子（与 status=Training 一致，避免门控卡在 baseline）。
/// 量表：状态焦虑简版 1320200000401；分数仅作演示，非临床含义。
/// </summary>
public class XyTestBaselineScaleResponseSeedData : ISqlSugarEntitySeedData<XyScaleResponse>
{
    private static readonly DateTime SeedTime = DateTime.Parse("2026-06-24 00:00:00");

    public IEnumerable<XyScaleResponse> HasData()
    {
        var defaultOrgId = SqlSugarConst.DefaultTenantId;
        var defaultTenantId = SqlSugarConst.DefaultTenantId;

        return
        [
            new XyScaleResponse
            {
                Id = 1320200001601,
                ParticipantId = 1320200001001, // xinyi_student_ready / XY-001
                ScaleId = 1320200000401,       // SAI-C-Short
                TimePoint = XyScaleTimePointEnum.T0,
                TotalScore = 12,
                Feedback = XyFeedbackGenerator.ScaleFeedback(XyScaleTimePointEnum.T0),
                SubmittedTime = SeedTime.AddHours(1),
                CreateTime = SeedTime.AddHours(1),
                OrgId = defaultOrgId,
                TenantId = defaultTenantId,
            },
        ];
    }
}
