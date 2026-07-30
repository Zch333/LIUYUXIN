namespace Admin.NET.Application;

/// <summary>
/// RCT 随机化均衡报告输出 DTO。
/// 展示整个项目的随机化进度、各分组分配情况和最后一次随机化的种子。
/// </summary>
public class XyRctBalanceReportOutput
{
    /// <summary>项目 Id</summary>
    public long ProjectId { get; set; }
    /// <summary>项目总被试数</summary>
    public int TotalParticipants { get; set; }
    /// <summary>已执行随机分配的被试数</summary>
    public int AssignedParticipants { get; set; }
    /// <summary>未分配的被试数</summary>
    public int UnassignedParticipants { get; set; }
    /// <summary>最后一次随机化的种子</summary>
    public string LastRandomSeed { get; set; }
    /// <summary>最后一次随机化的时间</summary>
    public DateTime? LastRandomizedTime { get; set; }
    /// <summary>各分组的分配情况列表</summary>
    public List<XyRctBalanceGroupOutput> Groups { get; set; } = new();
}
