using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 积分发放规则。属性名 Points 与种子/Session.ResolveRulePoints 对齐。
/// </summary>
[SugarTable("xy_point_rule", "心忆轻训积分规则表")]
[SugarIndex("idx_xy_point_rule_code", nameof(Code), OrderByType.Asc)]
public class XyPointRule : EntityBaseTenantOrgDel
{
    [SugarColumn(ColumnDescription = "规则编码", Length = 64)]
    public string Code { get; set; }

    [SugarColumn(ColumnDescription = "规则名称", Length = 128)]
    public string Name { get; set; }

    public int Points { get; set; }
    public int DailyLimit { get; set; }
    public bool IsEnabled { get; set; } = true;
}
