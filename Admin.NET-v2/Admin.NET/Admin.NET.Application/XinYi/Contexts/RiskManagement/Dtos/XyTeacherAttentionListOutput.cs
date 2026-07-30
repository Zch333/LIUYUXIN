namespace Admin.NET.Application;

/// <summary>
/// 教师端关注名单输出 DTO。
/// 列出需要教师特别关注的学生（高风险 / 长时间未训练）。
/// 🧠 业务含义：双指标筛选——风险等级 >= 黄色 或 连续 3+ 天未训练。
/// 帮助教师高效识别需要干预的学生。
/// </summary>
public class XyTeacherAttentionListOutput
{
    /// <summary>被试档案 Id</summary>
    public long ParticipantId { get; set; }
    /// <summary>被试编号（匿名化展示）</summary>
    public string ParticipantNo { get; set; }
    /// <summary>当前风险等级</summary>
    public XyRiskLevelEnum RiskLevel { get; set; }
    /// <summary>关注原因描述（如"风险等级：Orange；连续5天未训练"）</summary>
    public string AttentionReason { get; set; }
    /// <summary>未训练天数（-1 表示从未训练）</summary>
    public int InactiveDays { get; set; }
    /// <summary>最后训练日期</summary>
    public DateTime? LastTrainingDate { get; set; }
}
