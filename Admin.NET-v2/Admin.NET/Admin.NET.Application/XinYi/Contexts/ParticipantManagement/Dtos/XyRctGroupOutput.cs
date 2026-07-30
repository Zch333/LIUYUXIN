namespace Admin.NET.Application;

/// <summary>
/// RCT 分组定义输出 DTO。
/// 展示分组配置和当前分配人数。
/// </summary>
public class XyRctGroupOutput
{
    public long Id { get; set; }
    /// <summary>所属项目 Id</summary>
    public long ProjectId { get; set; }
    /// <summary>组别编码</summary>
    public string GroupCode { get; set; }
    /// <summary>盲态标签</summary>
    public string BlindLabel { get; set; }
    /// <summary>分配权重</summary>
    public int Ratio { get; set; }
    /// <summary>是否已锁定（锁定后不可再分配新被试）</summary>
    public bool IsLocked { get; set; }
    /// <summary>当前已分配的被试数量（动态统计）</summary>
    public int AssignedCount { get; set; }
}
