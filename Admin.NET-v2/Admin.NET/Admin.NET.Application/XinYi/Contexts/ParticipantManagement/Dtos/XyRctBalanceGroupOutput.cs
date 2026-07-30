namespace Admin.NET.Application;

/// <summary>
/// RCT 分组均衡汇总输出 DTO。
/// 展示每个分组的配置信息和当前分配人数，用于评估随机化均衡性。
/// </summary>
public class XyRctBalanceGroupOutput
{
    /// <summary>分组 Id</summary>
    public long GroupId { get; set; }
    /// <summary>组别编码（如 "Training"）</summary>
    public string GroupCode { get; set; }
    /// <summary>盲态标签（如 "A组"）</summary>
    public string BlindLabel { get; set; }
    /// <summary>分配权重比例</summary>
    public int Ratio { get; set; }
    /// <summary>当前已分配被试人数</summary>
    public int AssignedCount { get; set; }
    /// <summary>实际分配率（AssignedCount / 总已分配数 × 100%）</summary>
    public decimal AssignedRate { get; set; }
}
