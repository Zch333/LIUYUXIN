using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 虚拟荣誉勋章定义。
/// </summary>
[SugarTable("xy_badge", "心忆轻训勋章表")]
public class XyBadge : EntityBaseTenantOrgDel
{
    [SugarColumn(ColumnDescription = "勋章名称", Length = 128)]
    public string Name { get; set; }

    [SugarColumn(ColumnDescription = "条件JSON", ColumnDataType = "text", IsNullable = true)]
    public string RuleJson { get; set; }

    public bool IsEnabled { get; set; } = true;
}
