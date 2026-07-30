namespace Admin.NET.Application;

/// <summary>
/// RCT 随机化记录输出 DTO。
/// 展示每次随机化操作的结果，包含分组信息和种子证据。
/// </summary>
public class XyRctRandomizationOutput
{
    /// <summary>随机化记录 Id</summary>
    public long Id { get; set; }
    /// <summary>项目 Id</summary>
    public long ProjectId { get; set; }
    /// <summary>被分配的被试 Id</summary>
    public long ParticipantId { get; set; }
    /// <summary>被试编号（去标识化展示）</summary>
    public string ParticipantNo { get; set; }
    /// <summary>分配目标组 Id</summary>
    public long GroupId { get; set; }
    /// <summary>分配目标组编码</summary>
    public string GroupCode { get; set; }
    /// <summary>分配目标组的盲态标签</summary>
    public string BlindLabel { get; set; }
    /// <summary>随机化种子（用于可复现性验证）</summary>
    public string RandomSeed { get; set; }
    /// <summary>分层变量快照 JSON</summary>
    public string StratifyJson { get; set; }
    /// <summary>创建时间</summary>
    public DateTime CreateTime { get; set; }
    /// <summary>是否已脱敏</summary>
    public bool IsMasked { get; set; }
}
