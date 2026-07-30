namespace Admin.NET.Application;

/// <summary>
/// 教师端复查提醒输出 DTO。
/// 列表显示需要安排复查的随访记录（即将到期或已逾期）。
/// 🧠 业务含义：教师处理风险预警后，系统安排定期复查（默认 7 天后）。
/// 此 DTO 帮助教师及时发现和跟进逾期的复查任务。
/// </summary>
public class XyTeacherRecheckReminderOutput
{
    /// <summary>随访记录 Id</summary>
    public long FollowupId { get; set; }
    /// <summary>被试档案 Id</summary>
    public long ParticipantId { get; set; }
    /// <summary>被试编号（匿名化展示）</summary>
    public string ParticipantNo { get; set; }
    /// <summary>关联风险预警 Id</summary>
    public long AlertId { get; set; }
    /// <summary>当前风险等级</summary>
    public XyRiskLevelEnum RiskLevel { get; set; }
    /// <summary>计划复查日期</summary>
    public DateTime RecheckTime { get; set; }
    /// <summary>是否已逾期</summary>
    public bool IsOverdue { get; set; }
    /// <summary>逾期天数</summary>
    public int OverdueDays { get; set; }
    /// <summary>建议操作文案（非诊断化）</summary>
    public string SuggestedAction { get; set; }
}
