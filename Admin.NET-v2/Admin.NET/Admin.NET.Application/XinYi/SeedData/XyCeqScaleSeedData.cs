namespace Admin.NET.Application;

// ============================================================================
// CEQ 治疗可信度与改善期望问卷种子（BLUE.MD 10B.7 补丁 G）。
// 复用既有量表引擎，无新表。固定 Id 幂等。
// ============================================================================

/// <summary>CEQ 治疗可信度与期望问卷定义种子。</summary>
public class XyCeqScaleSeedData : ISqlSugarEntitySeedData<XyScale>
{
    private static readonly DateTime T = DateTime.Parse("2026-07-07 00:00:00");

    public IEnumerable<XyScale> HasData() => new[]
    {
        new XyScale
        {
            Id = 1320200000280,
            Name = "CEQ 治疗可信度与期望问卷",
            Code = "CEQ-BRIEF",
            Version = "v1.0",
            ScoringRuleJson = """{"dimensions":["可信度","改善期望"],"scoring":"sum","likert":9}""",
            IsEnabled = true,
            CreateTime = T,
            TenantId = SqlSugarConst.DefaultTenantId,
        },
    };
}

/// <summary>CEQ 题目种子（6 题：可信度 3 + 改善期望 3）。</summary>
public class XyCeqQuestionSeedData : ISqlSugarEntitySeedData<XyScaleQuestion>
{
    private static readonly DateTime T = DateTime.Parse("2026-07-07 00:00:00");

    public IEnumerable<XyScaleQuestion> HasData() => new[]
    {
        new XyScaleQuestion { Id = 1320200000281, ScaleId = 1320200000280, SortNo = 1, QuestionText = "你认为现在这种训练对改善状态有多合理可信？", Dimension = "可信度", IsReverseScored = false, CreateTime = T, TenantId = SqlSugarConst.DefaultTenantId },
        new XyScaleQuestion { Id = 1320200000282, ScaleId = 1320200000280, SortNo = 2, QuestionText = "你有多愿意把这种训练推荐给有类似困扰的同学？", Dimension = "可信度", IsReverseScored = false, CreateTime = T, TenantId = SqlSugarConst.DefaultTenantId },
        new XyScaleQuestion { Id = 1320200000283, ScaleId = 1320200000280, SortNo = 3, QuestionText = "你认为这种训练在逻辑上有多说得通？", Dimension = "可信度", IsReverseScored = false, CreateTime = T, TenantId = SqlSugarConst.DefaultTenantId },
        new XyScaleQuestion { Id = 1320200000284, ScaleId = 1320200000280, SortNo = 4, QuestionText = "你预期训练结束时自己的状态会改善多少？", Dimension = "改善期望", IsReverseScored = false, CreateTime = T, TenantId = SqlSugarConst.DefaultTenantId },
        new XyScaleQuestion { Id = 1320200000285, ScaleId = 1320200000280, SortNo = 5, QuestionText = "你有多大把握这种训练会对你有帮助？", Dimension = "改善期望", IsReverseScored = false, CreateTime = T, TenantId = SqlSugarConst.DefaultTenantId },
        new XyScaleQuestion { Id = 1320200000286, ScaleId = 1320200000280, SortNo = 6, QuestionText = "你此刻感觉这种训练对你有多大帮助？", Dimension = "改善期望", IsReverseScored = false, CreateTime = T, TenantId = SqlSugarConst.DefaultTenantId },
    };
}

/// <summary>CEQ 选项种子（9 级评分：1~9 分，共用于每题）。</summary>
public class XyCeqOptionSeedData : ISqlSugarEntitySeedData<XyScaleOption>
{
    private static readonly DateTime T = DateTime.Parse("2026-07-07 00:00:00");

    public IEnumerable<XyScaleOption> HasData()
    {
        var list = new List<XyScaleOption>();
        // 与 MCQ-C 选项区间 1320200000270–0293 隔离，避免 xy_scale_option_pkey 冲突
        long optionId = 1320200000350;
        for (long questionId = 1320200000281; questionId <= 1320200000286; questionId++)
        {
            for (var score = 1; score <= 9; score++)
            {
                list.Add(new XyScaleOption
                {
                    Id = optionId++,
                    QuestionId = questionId,
                    OptionText = $"{score} 分",
                    Score = score,
                    SortNo = score,
                    CreateTime = T,
                    TenantId = SqlSugarConst.DefaultTenantId,
                });
            }
        }
        return list;
    }
}
