// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Application;

public sealed record XyTrainingTaskInput
{
    public long Id { get; init; }
    public string Name { get; init; }
    public XyTaskTypeEnum TaskType { get; init; }
    public string Version { get; init; }
    public string ParamsJson { get; init; }
    public string DifficultyRuleJson { get; init; }
    public bool IsEnabled { get; init; } = true;
}

public sealed record XyScaleInput
{
    public long Id { get; init; }
    public string Name { get; init; }
    public string Code { get; init; }
    public string Version { get; init; }
    public string ScoringRuleJson { get; init; }
    public bool IsEnabled { get; init; } = true;
}

public sealed record XyScaleQuestionInput
{
    public long Id { get; init; }
    public long ScaleId { get; init; }
    public int SortNo { get; init; }
    public string QuestionText { get; init; }
    public string Dimension { get; init; }
    public bool IsReverseScored { get; init; }
}

public sealed record XyScaleOptionInput
{
    public long Id { get; init; }
    public long QuestionId { get; init; }
    public string OptionText { get; init; }
    public decimal Score { get; init; }
    public int SortNo { get; init; }
}

public sealed record XyStimulusInput
{
    public long Id { get; init; }
    public long TaskId { get; init; }
    public string MaterialType { get; init; }
    public string Content { get; init; }
    public string Valence { get; init; }
    public bool IsEnabled { get; init; } = true;
}

public sealed record XyControlContentInput
{
    public long Id { get; init; }
    public long ProjectId { get; init; }
    public string Title { get; init; }
    public string Content { get; init; }
    public bool IsEnabled { get; init; } = true;
}

public sealed record XyControlContentOutput
{
    public long Id { get; init; }
    public long ProjectId { get; init; }
    public string Title { get; init; }
    public string Content { get; init; }
    public bool IsEnabled { get; init; }
    public DateTime CreateTime { get; init; }
}

public sealed record XyRiskRuleInput
{
    public long Id { get; init; }
    public string Name { get; init; }
    public XyRiskLevelEnum RiskLevel { get; init; }
    public string RuleJson { get; init; }
    public bool IsEnabled { get; init; } = true;
}

public sealed record XyTrainingPlanInput
{
    public long Id { get; init; }
    public string Name { get; init; }
    public long ProjectId { get; init; }
    public long? ParticipantId { get; init; }
    public DateTime? StartDate { get; init; }
    public DateTime? EndDate { get; init; }
    public bool IsEnabled { get; init; } = true;
}

public sealed record XyTrainingPlanOutput
{
    public long Id { get; init; }
    public string Name { get; init; }
    public long ProjectId { get; init; }
    public long? ParticipantId { get; init; }
    public DateTime? StartDate { get; init; }
    public DateTime? EndDate { get; init; }
    public bool IsEnabled { get; init; }
}

public sealed record XyConsentTemplateInput
{
    public long Id { get; init; }
    public string Title { get; init; }
    public string Version { get; init; }
    public string Content { get; init; }
    public bool IsEnabled { get; init; } = true;
}

public sealed record XyConsentTemplateDetailOutput
{
    public long Id { get; init; }
    public string Title { get; init; }
    public string Version { get; init; }
    public string Content { get; init; }
    public bool IsEnabled { get; init; }
    public DateTime CreateTime { get; init; }
}

public sealed record XyGuardianConsentInput
{
    public long Id { get; init; }
    public long ParticipantId { get; init; }
    public string GuardianName { get; init; }
    public long? FileId { get; init; }
    public XyConsentStatusEnum Status { get; init; }
}

public sealed record XyGuardianConsentDetailOutput
{
    public long Id { get; init; }
    public long ParticipantId { get; init; }
    public string GuardianName { get; init; }
    public long? FileId { get; init; }
    public XyConsentStatusEnum Status { get; init; }
}
