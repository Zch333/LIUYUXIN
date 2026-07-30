namespace Admin.NET.Application;

// ============================================================================
// MCQ-C 元认知信念精简量表种子（BLUE.MD 10B.2 补丁 A）。
// 复用既有量表引擎（xy_scale/xy_scale_question/xy_scale_option），无新表。
// 固定 Id 幂等：重复执行不重复插入。
// ============================================================================

/// <summary>MCQ-C 元认知信念精简量表定义种子。</summary>
public class XyMcqcScaleSeedData : ISqlSugarEntitySeedData<XyScale>
{
    private static readonly DateTime T = DateTime.Parse("2026-07-07 00:00:00");

    public IEnumerable<XyScale> HasData() => new[]
    {
        new XyScale
        {
            Id = 1320200000260,
            Name = "MCQ-C 元认知信念精简量表",
            Code = "MCQ-C-BRIEF",
            Version = "v1.0",
            ScoringRuleJson = """{"dimensions":["积极元认知信念","消极元认知信念"],"scoring":"sum","likert":4}""",
            IsEnabled = true,
            CreateTime = T,
            TenantId = SqlSugarConst.DefaultTenantId,
        },
    };
}

/// <summary>MCQ-C 题目种子（6 题，两维度各 3 题）。</summary>
public class XyMcqcQuestionSeedData : ISqlSugarEntitySeedData<XyScaleQuestion>
{
    private static readonly DateTime T = DateTime.Parse("2026-07-07 00:00:00");

    public IEnumerable<XyScaleQuestion> HasData() => new[]
    {
        new XyScaleQuestion { Id = 1320200000261, ScaleId = 1320200000260, SortNo = 1, QuestionText = "提前担心可以帮助我更好地应对问题。", Dimension = "积极元认知信念", IsReverseScored = false, CreateTime = T, TenantId = SqlSugarConst.DefaultTenantId },
        new XyScaleQuestion { Id = 1320200000262, ScaleId = 1320200000260, SortNo = 2, QuestionText = "多想一想坏的可能，能让我更有准备。", Dimension = "积极元认知信念", IsReverseScored = false, CreateTime = T, TenantId = SqlSugarConst.DefaultTenantId },
        new XyScaleQuestion { Id = 1320200000263, ScaleId = 1320200000260, SortNo = 3, QuestionText = "反复思考问题有助于我把事情做对。", Dimension = "积极元认知信念", IsReverseScored = false, CreateTime = T, TenantId = SqlSugarConst.DefaultTenantId },
        new XyScaleQuestion { Id = 1320200000264, ScaleId = 1320200000260, SortNo = 4, QuestionText = "一旦开始担心，我就很难停下来。", Dimension = "消极元认知信念", IsReverseScored = false, CreateTime = T, TenantId = SqlSugarConst.DefaultTenantId },
        new XyScaleQuestion { Id = 1320200000265, ScaleId = 1320200000260, SortNo = 5, QuestionText = "我控制不住地去想那些让我不安的念头。", Dimension = "消极元认知信念", IsReverseScored = false, CreateTime = T, TenantId = SqlSugarConst.DefaultTenantId },
        new XyScaleQuestion { Id = 1320200000266, ScaleId = 1320200000260, SortNo = 6, QuestionText = "如果不去担心，我担心自己会失控。", Dimension = "消极元认知信念", IsReverseScored = false, CreateTime = T, TenantId = SqlSugarConst.DefaultTenantId },
    };
}

/// <summary>MCQ-C 选项种子（4 级李克特，每题共用同一套选项分值：0~3）。</summary>
public class XyMcqcOptionSeedData : ISqlSugarEntitySeedData<XyScaleOption>
{
    private static readonly DateTime T = DateTime.Parse("2026-07-07 00:00:00");
    private static readonly (string Text, decimal Score)[] Likert4 =
    {
        ("完全不符合", 0m), ("有点符合", 1m), ("比较符合", 2m), ("非常符合", 3m)
    };

    public IEnumerable<XyScaleOption> HasData()
    {
        var list = new List<XyScaleOption>();
        long optionId = 1320200000270;
        for (long questionId = 1320200000261; questionId <= 1320200000266; questionId++)
        {
            for (var i = 0; i < Likert4.Length; i++)
            {
                list.Add(new XyScaleOption
                {
                    Id = optionId++,
                    QuestionId = questionId,
                    OptionText = Likert4[i].Text,
                    Score = Likert4[i].Score,
                    SortNo = i + 1,
                    CreateTime = T,
                    TenantId = SqlSugarConst.DefaultTenantId,
                });
            }
        }
        return list;
    }
}
