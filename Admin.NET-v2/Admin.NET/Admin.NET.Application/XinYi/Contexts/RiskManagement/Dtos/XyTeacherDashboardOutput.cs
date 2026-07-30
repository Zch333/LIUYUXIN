namespace Admin.NET.Application;

/// <summary>
/// 教师端首页仪表盘统计输出 DTO。
/// 聚合了教师管辖范围内的综合统计指标。
/// 🧠 业务含义：为教师提供"一站式"班级干预概况看板，
/// 包括活跃率、完成率、危机预警数量等核心指标，辅助教师快速掌握整体情况。
/// </summary>
public class XyTeacherDashboardOutput
{
    /// <summary>全校参与学生数</summary>
    public int SchoolParticipants { get; set; }
    /// <summary>本班学生数</summary>
    public int ClassParticipants { get; set; }
    /// <summary>本周活跃率（本周完成过训练的学生占比）</summary>
    public decimal WeeklyActiveRate { get; set; }
    /// <summary>平均完成率（与活跃率相同，用于兼容旧前端字段名）</summary>
    public decimal AverageCompletionRate { get; set; }
    /// <summary>需要特别关注的 Orange+ 风险等级学生数</summary>
    public int AttentionCount { get; set; }
    /// <summary>本周不活跃学生数</summary>
    public int InactiveCount { get; set; }
    /// <summary>本周量表完成率（本周完成至少一次量表测评的学生占比）</summary>
    public decimal WeeklyScaleCompletionRate { get; set; }
    /// <summary>待处理 Pending 状态的风险预警数量</summary>
    public int PendingRisk { get; set; }
}
