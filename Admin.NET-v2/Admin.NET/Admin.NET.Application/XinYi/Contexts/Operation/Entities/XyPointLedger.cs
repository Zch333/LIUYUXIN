using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 积分流水。Session 入账使用 SourceId；Job 导出 Points/SourceType/SourceId。
/// </summary>
[SugarTable("xy_point_ledger", "心忆轻训积分流水表")]
[SugarIndex("idx_xy_point_ledger_participant", nameof(ParticipantId), OrderByType.Asc)]
public class XyPointLedger : EntityBaseTenantOrgDel
{
    public long ParticipantId { get; set; }
    public int Points { get; set; }

    [SugarColumn(ColumnDescription = "来源类型", Length = 64)]
    public string SourceType { get; set; }

    /// <summary>业务源主键（如 SessionId）</summary>
    [SugarColumn(ColumnDescription = "业务源主键", IsNullable = true)]
    public long? SourceId { get; set; }
}
