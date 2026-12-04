using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 审计事件日志。活跃服务写入 UserId / PayloadJson / Action 等字段。
/// </summary>
[SugarTable("xy_audit_event", "心忆轻训审计事件表")]
[SugarIndex("idx_xy_audit_proj_time", nameof(ProjectId), OrderByType.Asc, nameof(EventTime), OrderByType.Asc)]
[SugarIndex("idx_xy_audit_part_time", nameof(ParticipantId), OrderByType.Asc, nameof(EventTime), OrderByType.Asc)]
public class XyAuditEvent : EntityBaseId
{
    [SugarColumn(ColumnDescription = "操作用户Id", IsNullable = true)]
    public long? UserId { get; set; }
    [SugarColumn(ColumnDescription = "项目Id", IsNullable = true)]
    public long? ProjectId { get; set; }
    [SugarColumn(ColumnDescription = "被试Id", IsNullable = true)]
    public long? ParticipantId { get; set; }

    [SugarColumn(ColumnDescription = "操作", Length = 128)]
    public string Action { get; set; }

    [SugarColumn(ColumnDescription = "摘要", Length = 512)]
    public string Summary { get; set; }

    [SugarColumn(ColumnDescription = "审计载荷JSON", ColumnDataType = "text", IsNullable = true)]
    public string PayloadJson { get; set; }

    public DateTime EventTime { get; set; } = DateTime.Now;
}
