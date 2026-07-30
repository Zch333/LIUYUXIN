namespace Admin.NET.Application;

/// <summary>
/// 教师端被试摘要信息输出 DTO。
/// 包含被试的基本风险等级、状态和训练完成情况。
/// </summary>
public class XyTeacherParticipantSummaryOutput
{
    /// <summary>被试档案 Id</summary>
    public long Id { get; set; }
    /// <summary>被试编号（匿名化展示）</summary>
    public string ParticipantNo { get; set; }
    /// <summary>当前风险等级</summary>
    public XyRiskLevelEnum RiskLevel { get; set; }
    /// <summary>被试状态（训练中 / 冻结 / 退出 / 完成等）</summary>
    public XyParticipantStatusEnum Status { get; set; }
    /// <summary>已完成的训练 Session 数量</summary>
    public int FinishedSessions { get; set; }
}
