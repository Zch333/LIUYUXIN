// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
// 
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
// 
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Application;

/// <summary>
/// 管理端风险规则列表输出 DTO。
/// 风险规则用于根据量表评估结果和训练表现自动判定学生危机等级。
/// </summary>
public class XyAdminRiskRuleOutput
{
    public long Id { get; set; }
    /// <summary>规则名称，如"焦虑高危阈值规则"</summary>
    public string Name { get; set; }
    /// <summary>触发的风险等级：Green（正常）、Orange（关注）、Red（高危）</summary>
    public XyRiskLevelEnum RiskLevel { get; set; }
    /// <summary>规则判定条件的 JSON 配置，支持动态调整阈值而无需发版</summary>
    public string RuleJson { get; set; }
    /// <summary>是否启用</summary>
    public bool IsEnabled { get; set; }
    public DateTime CreateTime { get; set; }
}