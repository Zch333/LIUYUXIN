using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 被试训练与心理测评阶段总结报告实体（映射表 xy_report）。
/// </summary>
[SugarTable("xy_report", "心忆轻训报告表")]
[SugarIndex("idx_xy_report_part_type", nameof(ParticipantId), OrderByType.Asc, nameof(ReportType), OrderByType.Asc)]
public class XyReport : EntityBaseTenantOrgDel
{
    public long ParticipantId { get; set; }
    [SugarColumn(ColumnDescription = "项目Id", IsNullable = true)]
    public long? ProjectId { get; set; }

    [SugarColumn(ColumnDescription = "报告类型", Length = 64)]
    public string ReportType { get; set; }

    [SugarColumn(ColumnDescription = "报告内容JSON", ColumnDataType = "text", IsNullable = true)]
    public string ReportJson { get; set; }
}
