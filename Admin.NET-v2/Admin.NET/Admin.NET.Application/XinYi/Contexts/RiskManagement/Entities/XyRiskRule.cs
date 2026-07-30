using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 心忆轻训安全风险分级判定规则实体（XyRiskRule）。
/// 根据量表总分、特定抑郁/危机倾向选项，自动判定被试的心理危机风险级别。
/// 🧠 业务含义：风险规则是自动化的"心理安全网"——当被试提交量表后，
/// 系统根据预设规则（如"Q9 >= 2"或"TotalScore >= 20"）自动判定风险等级并触发预警。
/// 规则由 JSON 配置驱动，支持灵活调整阈值无需发版。
/// 📘 语法：继承 EntityBaseTenantOrgDel 获得通用审计字段。
/// </summary>
[SugarTable("xy_risk_rule", "心忆轻训风险规则表")]
public class XyRiskRule : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 风险判别规则名称，如"BDI量表严重危机判定"。
    /// </summary>
    [SugarColumn(ColumnDescription = "规则名称", Length = 128)]
    public string Name { get; set; }

    /// <summary>
    /// 该规则成立时，触发的预警心理风险等级（Yellow 黄 / Orange 橙 / Red 红）。
    /// 🧠 业务含义：风险等级由低到高为 Green → Yellow → Orange → Red。
    /// Orange 及以上需要教师及时介入，Red 可能需要启动外部转介流程。
    /// </summary>
    public XyRiskLevelEnum RiskLevel { get; set; }

    /// <summary>
    /// 危机逻辑规则 JSON。配置如 "Q9 >= 2"（第 9 题得分 >= 2 分）或
    /// "TotalScore >= 20"（总分 >= 20 分）自动触发预警。
    /// 🧠 业务含义：JSON 由 XyRiskRuleEngine.ParseRuleJson 解析为条件树，
    /// 支持灵活的组合条件判定，无需修改后端代码即可调整风险阈值。
    /// </summary>
    [SugarColumn(ColumnDescription = "规则配置JSON", ColumnDataType = "text", IsNullable = true)]
    public string RuleJson { get; set; }

    /// <summary>
    /// 该风险判定逻辑是否处于激活状态。
    /// </summary>
    public bool IsEnabled { get; set; } = true;
}
