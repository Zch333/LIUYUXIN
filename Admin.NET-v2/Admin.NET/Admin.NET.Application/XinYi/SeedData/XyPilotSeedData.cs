namespace Admin.NET.Application;

// ============================================================================
// 心忆轻训试点种子数据（P0-3）
// 幂等：所有种子使用固定 Id（1320200000xxx 段），重复执行不重复插入。
// 学生账号不入种子，应走管理端 account/create 真实流程。
// ============================================================================

/// <summary>心忆轻训试点学校种子。</summary>
public class XyPilotSchoolSeedData : ISqlSugarEntitySeedData<XySchool>
{
    private static readonly DateTime T = DateTime.Parse("2026-06-24 00:00:00");

    public IEnumerable<XySchool> HasData() => new[]
    {
        new XySchool
        {
            Id = 1320200000001,
            Name = "心忆示范中学",
            Code = "XY-DEMO-001",
            ContactName = "示范联系人",
            ContactPhone = "0531-00000000",
            Remark = "试点演示学校",
            CreateTime = T,
            TenantId = SqlSugarConst.DefaultTenantId,
        },
    };
}

/// <summary>心忆轻训试点班级种子。</summary>
public class XyPilotClassSeedData : ISqlSugarEntitySeedData<XyClass>
{
    private static readonly DateTime T = DateTime.Parse("2026-06-24 00:00:00");

    public IEnumerable<XyClass> HasData() => new[]
    {
        new XyClass
        {
            Id = 1320200000101,
            SchoolId = 1320200000001,
            Name = "示范一班",
            TeacherUserId = 1300000000204,
            AdvisorUserId = 1300000000205,
            CreateTime = T,
            TenantId = SqlSugarConst.DefaultTenantId,
        },
    };
}

/// <summary>心忆轻训试点项目种子。</summary>
public class XyPilotProjectSeedData : ISqlSugarEntitySeedData<XyProject>
{
    private static readonly DateTime T = DateTime.Parse("2026-06-24 00:00:00");

    public IEnumerable<XyProject> HasData() => new[]
    {
        new XyProject
        {
            Id = 1320200000201,
            ProjectName = "心忆轻训试点研究",
            ProjectCode = "XY-RCT-2026",
            SchoolId = 1320200000001,
            SampleTarget = 60,
            Status = XyReviewStatusEnum.Processing,
            StartDate = T,
            CreateTime = T,
            TenantId = SqlSugarConst.DefaultTenantId,
        },
    };
}

/// <summary>心忆轻训试点训练任务种子（N-back + Stroop）。</summary>
public class XyPilotTrainingTaskSeedData : ISqlSugarEntitySeedData<XyTrainingTask>
{
    private static readonly DateTime T = DateTime.Parse("2026-06-24 00:00:00");

    public IEnumerable<XyTrainingTask> HasData() => new[]
    {
        new XyTrainingTask
        {
            Id = 1320200000301,
            Name = "记忆刷新星球 N-back",
            TaskType = XyTaskTypeEnum.NBack,
            Version = "v1.0",
            ParamsJson = """{"totalTrials":20,"stimulusMs":500,"responseWindowMs":2000,"isiMs":800}""",
            DifficultyRuleJson = """{"upRate":0.8,"downRate":0.5,"minN":1,"maxN":3,"consecutiveUp":5,"consecutiveDown":3}""",
            IsEnabled = true,
            CreateTime = T,
            TenantId = SqlSugarConst.DefaultTenantId,
        },
        new XyTrainingTask
        {
            Id = 1320200000302,
            Name = "注意力打卡 情绪Stroop",
            TaskType = XyTaskTypeEnum.EmotionalStroop,
            Version = "v1.0",
            ParamsJson = """{"totalTrials":20,"stimulusMs":500,"responseWindowMs":2000,"colorCount":4}""",
            DifficultyRuleJson = """{"upRate":0.8,"downRate":0.5}""",
            IsEnabled = true,
            CreateTime = T,
            TenantId = SqlSugarConst.DefaultTenantId,
        },
        new XyTrainingTask
        {
            Id = 1320200000303,
            Name = "空间导航 路径复现",
            TaskType = XyTaskTypeEnum.SpatialSpan,
            Version = "v1.0",
            ParamsJson = """{"pathLength":4,"cellCount":9,"stimulusMs":650,"isiMs":200}""",
            DifficultyRuleJson = """{"upRate":0.85,"downRate":0.55,"minLength":3,"maxLength":7}""",
            IsEnabled = true,
            CreateTime = T,
            TenantId = SqlSugarConst.DefaultTenantId,
        },
        new XyTrainingTask
        {
            Id = 1320200000304,
            Name = "数字倒背",
            TaskType = XyTaskTypeEnum.DigitBackward,
            Version = "v1.0",
            ParamsJson = """{"sequenceLength":5,"displayMs":2500}""",
            DifficultyRuleJson = """{"upRate":0.85,"downRate":0.55,"minLength":4,"maxLength":8}""",
            IsEnabled = true,
            CreateTime = T,
            TenantId = SqlSugarConst.DefaultTenantId,
        },
        new XyTrainingTask
        {
            Id = 1320200000305,
            Name = "情绪日志",
            TaskType = XyTaskTypeEnum.EmotionLog,
            Version = "v1.0",
            ParamsJson = """{"targetSeconds":30,"moodMin":1,"moodMax":5,"energyMin":0,"energyMax":100}""",
            DifficultyRuleJson = """{}""",
            IsEnabled = true,
            CreateTime = T,
            TenantId = SqlSugarConst.DefaultTenantId,
        },
        // G6：主动对照阅读（taskType=6），CEQ 期望等效控制；内容由 xy_control_content 注入
        new XyTrainingTask
        {
            Id = 1320200000306,
            Name = "主动对照阅读",
            TaskType = XyTaskTypeEnum.ControlReading,
            Version = "v1.0",
            ParamsJson = """{"minReadSeconds":120}""",
            DifficultyRuleJson = """{}""",
            IsEnabled = true,
            CreateTime = T,
            TenantId = SqlSugarConst.DefaultTenantId,
        },
        // 补丁 E：ABM 点探测（taskType=7）
        new XyTrainingTask
        {
            Id = 1320200000307,
            Name = "注意偏向点探测",
            TaskType = XyTaskTypeEnum.DotProbe,
            Version = "v1.0",
            ParamsJson = """{"totalTrials":32,"congruentRatio":0.2,"fixationMs":500,"pairMs":500,"responseWindowMs":1600,"isiMs":400}""",
            DifficultyRuleJson = """{}""",
            IsEnabled = true,
            CreateTime = T,
            TenantId = SqlSugarConst.DefaultTenantId,
        },
    };
}

/// <summary>心忆轻训主动对照阅读内容种子（G6）。</summary>
public class XyPilotControlContentSeedData : ISqlSugarEntitySeedData<XyControlContent>
{
    private static readonly DateTime T = DateTime.Parse("2026-06-24 00:00:00");

    public IEnumerable<XyControlContent> HasData() => new[]
    {
        new XyControlContent
        {
            Id = 1320200000310,
            ProjectId = 1320200000201,
            Title = "小行星与太阳系漫游",
            Content = "在太阳系的行星轨道之间，漂浮着大量形状不规则的小天体，它们被统称为小行星。"
                + "大多数小行星分布在火星与木星之间的主带。它们的尺寸从数百米到数百公里不等。"
                + "天文学家通过望远镜与探测器研究小行星的组成与轨道，帮助理解太阳系早期形成过程。"
                + "阅读时请保持舒适姿势，按自己的节奏完成即可，无需记忆或答题。"
                + "对照阅读旨在匹配训练时长与参与感，但不包含工作记忆负荷训练。",
            IsEnabled = true,
            CreateTime = T,
            TenantId = SqlSugarConst.DefaultTenantId,
        },
    };
}

/// <summary>心忆轻训试点量表种子（含题目和选项）。</summary>
public class XyPilotScaleSeedData : ISqlSugarEntitySeedData<XyScale>
{
    private static readonly DateTime T = DateTime.Parse("2026-06-24 00:00:00");

    public IEnumerable<XyScale> HasData() => new[]
    {
        new XyScale
        {
            Id = 1320200000401,
            Name = "状态焦虑量表简版",
            Code = "SAI-C-Short",
            Version = "v1.0",
            ScoringRuleJson = """{"dimensions":["anxiety"]}""",
            IsEnabled = true,
            CreateTime = T,
            TenantId = SqlSugarConst.DefaultTenantId,
        },
    };
}

/// <summary>心忆轻训试点量表题目种子。</summary>
public class XyPilotScaleQuestionSeedData : ISqlSugarEntitySeedData<XyScaleQuestion>
{
    private static readonly DateTime T = DateTime.Parse("2026-06-24 00:00:00");

    public IEnumerable<XyScaleQuestion> HasData() => new[]
    {
        new XyScaleQuestion
        {
            Id = 1320200000411,
            ScaleId = 1320200000401,
            SortNo = 1,
            QuestionText = "我感到紧张或不安",
            Dimension = "anxiety",
            CreateTime = T,
            TenantId = SqlSugarConst.DefaultTenantId,
        },
        new XyScaleQuestion
        {
            Id = 1320200000412,
            ScaleId = 1320200000401,
            SortNo = 2,
            QuestionText = "我感到担心，好像有什么不好的事要发生",
            Dimension = "anxiety",
            CreateTime = T,
            TenantId = SqlSugarConst.DefaultTenantId,
        },
        new XyScaleQuestion
        {
            Id = 1320200000413,
            ScaleId = 1320200000401,
            SortNo = 3,
            QuestionText = "我感到平静，能放松下来",
            Dimension = "anxiety",
            IsReverseScored = true,
            CreateTime = T,
            TenantId = SqlSugarConst.DefaultTenantId,
        },
    };
}

/// <summary>心忆轻训试点量表选项种子（4级李克特量表）。</summary>
public class XyPilotScaleOptionSeedData : ISqlSugarEntitySeedData<XyScaleOption>
{
    private static readonly DateTime T = DateTime.Parse("2026-06-24 00:00:00");

    // 为每道题生成4个选项（完全没有=0, 有时=1, 经常=2, 总是=3）
    private static readonly long[] QuestionIds = { 1320200000411, 1320200000412, 1320200000413 };
    private static readonly (string Text, decimal Score)[] Options =
    {
        ("完全没有", 0m), ("有时", 1m), ("经常", 2m), ("总是", 3m),
    };

    public IEnumerable<XyScaleOption> HasData()
    {
        var id = 1320200000420;
        var list = new List<XyScaleOption>();
        foreach (var qid in QuestionIds)
        {
            for (var i = 0; i < Options.Length; i++)
            {
                list.Add(new XyScaleOption
                {
                    Id = id++,
                    QuestionId = qid,
                    OptionText = Options[i].Text,
                    Score = Options[i].Score,
                    SortNo = i + 1,
                    CreateTime = T,
                    TenantId = SqlSugarConst.DefaultTenantId,
                });
            }
        }
        return list;
    }
}

/// <summary>心忆轻训试点风险规则种子。</summary>
public class XyPilotRiskRuleSeedData : ISqlSugarEntitySeedData<XyRiskRule>
{
    private static readonly DateTime T = DateTime.Parse("2026-06-24 00:00:00");

    public IEnumerable<XyRiskRule> HasData() => new[]
    {
        new XyRiskRule
        {
            Id = 1320200000501,
            Name = "状态焦虑黄色预警",
            RiskLevel = XyRiskLevelEnum.Yellow,
            RuleJson = """{"minScore":6}""",
            IsEnabled = true,
            CreateTime = T,
            TenantId = SqlSugarConst.DefaultTenantId,
        },
        new XyRiskRule
        {
            Id = 1320200000502,
            Name = "状态焦虑橙色预警",
            RiskLevel = XyRiskLevelEnum.Orange,
            RuleJson = """{"minScore":8}""",
            IsEnabled = true,
            CreateTime = T,
            TenantId = SqlSugarConst.DefaultTenantId,
        },
    };
}

/// <summary>心忆轻训试点RCT组别种子（训练组/对照组各一）。</summary>
public class XyPilotRctGroupSeedData : ISqlSugarEntitySeedData<XyRctGroup>
{
    private static readonly DateTime T = DateTime.Parse("2026-06-24 00:00:00");

    public IEnumerable<XyRctGroup> HasData() => new[]
    {
        new XyRctGroup
        {
            Id = 1320200000601,
            ProjectId = 1320200000201,
            GroupCode = "A",
            BlindLabel = "A组",
            Ratio = 1,
            IsLocked = false,
            CreateTime = T,
            TenantId = SqlSugarConst.DefaultTenantId,
        },
        new XyRctGroup
        {
            Id = 1320200000602,
            ProjectId = 1320200000201,
            GroupCode = "B",
            BlindLabel = "B组",
            Ratio = 1,
            IsLocked = false,
            CreateTime = T,
            TenantId = SqlSugarConst.DefaultTenantId,
        },
    };
}

/// <summary>心忆轻训试点知情同意模板种子。</summary>
public class XyPilotConsentTemplateSeedData : ISqlSugarEntitySeedData<XyConsentTemplate>
{
    private static readonly DateTime T = DateTime.Parse("2026-06-24 00:00:00");

    public IEnumerable<XyConsentTemplate> HasData() => new[]
    {
        new XyConsentTemplate
        {
            Id = 1320200000701,
            Title = "心忆轻训项目知情同意书",
            Version = "v1.0",
            Content = """
            一、项目目的
            本项目旨在通过5分钟微训练帮助青少年提升工作记忆和注意力，探索亚临床焦虑的非药物干预方式。

            二、训练内容
            包括记忆刷新（N-back）、注意力打卡（情绪Stroop）、空间导航、数字倒背和情绪日志。

            三、测评内容
            在入组、训练中期和结束后，需要完成简短的心理测评量表。

            四、预计耗时
            每天约5-10分钟，持续约12周。

            五、可能收益
            提升工作记忆和注意力，改善情绪管理能力。

            六、可能不适
            部分训练可能带来轻微认知疲劳，可随时暂停休息。

            七、数据采集范围
            训练反应时、完成率、情绪日志、测评得分。

            八、数据使用范围与留存期限
            仅用于研究分析和训练反馈，不用于商业用途。伦理审查批件号：SDNU2025-011-PSY；项目结束后90天内原始训练日志自动销毁，仅保留脱敏聚合数据。

            九、谁能看到数据
            研究团队和合规审计人员可以看到脱敏后的数据。

            十、如何退出
            可随时在"个人数据管理"中提交退出申请。

            十一、如何申请删除数据
            可在"个人数据管理"中随时提交数据删除或注销申请（审核通过后48小时内完成去标识化/清除），并可查阅《个人信息处理报告》。

            十二、联系方式
            如有疑问或感到明显情绪困扰，请联系学校心理中心热线：0531-86180038，或联系项目组指导教师。

            十三、未成年人授权说明
            未成年人需获得家长或监护人的授权方可参与。

            十四、非医疗诊断声明
            本平台不提供医疗诊断，不替代心理咨询或医疗治疗。所有反馈均为训练反馈和自我观察，不构成医学诊断。
            """,
            IsEnabled = true,
            CreateTime = T,
            TenantId = SqlSugarConst.DefaultTenantId,
        },
    };
}

/// <summary>心忆轻训试点星尘积分规则种子。</summary>
public class XyPilotPointRuleSeedData : ISqlSugarEntitySeedData<XyPointRule>
{
    private static readonly DateTime T = DateTime.Parse("2026-06-24 00:00:00");

    public IEnumerable<XyPointRule> HasData() => new[]
    {
        new XyPointRule
        {
            Id = 1320200000801,
            Code = XyStardustPolicy.DailyTrainingRuleCode,
            Name = "完成每日训练",
            Points = XyStardustPolicy.DefaultDailyTrainingPoints,
            DailyLimit = XyStardustPolicy.DefaultDailyTrainingLimit,
            IsEnabled = true,
            CreateTime = T,
            TenantId = SqlSugarConst.DefaultTenantId,
        },
        new XyPointRule
        {
            Id = 1320200000802,
            Code = XyStardustPolicy.StardustDecayRuleCode,
            Name = "连续训练中断星尘衰减",
            Points = XyStardustPolicy.DefaultDecayPerMissedDay,
            DailyLimit = XyStardustPolicy.DefaultMaxDecayPoints,
            IsEnabled = true,
            CreateTime = T,
            TenantId = SqlSugarConst.DefaultTenantId,
        },
    };
}
