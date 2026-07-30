namespace Admin.NET.Application;

/// <summary>
/// 教师端班级风险名单输出 DTO。
/// 列出班级内风险等级 >= Yellow 的学生及其训练情况。
/// 🧠 业务含义：帮助教师快速了解班级中需要关注的学生名单，
/// 包含风险等级、建议行动、已完成训练次数和最后训练日期。
/// </summary>
public class XyTeacherRiskListOutput
{
    /// <summary>最新一条 Pending 风险预警 Id（可为空）</summary>
    public long? AlertId { get; set; }
    /// <summary>被试档案 Id</summary>
    public long ParticipantId { get; set; }
    /// <summary>被试编号（匿名化展示）</summary>
    public string ParticipantNo { get; set; }
    /// <summary>当前风险等级（Yellow / Orange / Red）</summary>
    public XyRiskLevelEnum RiskLevel { get; set; }
    /// <summary>被试当前状态</summary>
    public XyParticipantStatusEnum Status { get; set; }
    /// <summary>建议行动文案（非诊断化，如"建议及时关怀访谈"）</summary>
    public string SuggestedAction { get; set; }
    /// <summary>已完成训练次数</summary>
    public int FinishedSessionCount { get; set; }
    /// <summary>最后训练日期</summary>
    public DateTime? LastTrainingDate { get; set; }
}
