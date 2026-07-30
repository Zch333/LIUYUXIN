namespace Admin.NET.Application;

/// <summary>
/// 教师端工作周报输出 DTO。
/// 汇总本周班级训练完成率、风险处理数、转介数等统计指标。
/// 🧠 业务含义：为教师提供每周工作复盘数据，辅助管理层掌握整体干预进展。
/// </summary>
public class XyTeacherWeeklyReportOutput
{
    /// <summary>周报起始日期（7 天前）</summary>
    public DateTime WeekStart { get; set; }
    /// <summary>周报结束日期（今天）</summary>
    public DateTime WeekEnd { get; set; }
    /// <summary>管辖学生总数</summary>
    public int TotalParticipants { get; set; }
    /// <summary>本周参与训练的学生数</summary>
    public int TrainedParticipants { get; set; }
    /// <summary>训练完成率（TrainedParticipants / TotalParticipants）</summary>
    public decimal TrainingCompletionRate { get; set; }
    /// <summary>本周已处理的风险预警数</summary>
    public int RiskHandledCount { get; set; }
    /// <summary>本周新增转介记录数</summary>
    public int ReferralCount { get; set; }
    /// <summary>当前仍待处理的风险预警数</summary>
    public int PendingRiskCount { get; set; }
    /// <summary>周报总结建议文案（非诊断化）</summary>
    public string Suggestion { get; set; }
}
