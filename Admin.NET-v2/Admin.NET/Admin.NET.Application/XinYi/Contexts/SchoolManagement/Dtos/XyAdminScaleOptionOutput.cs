// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
// 
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
// 
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Application;

/// <summary>
/// 管理端量表选项输出 DTO。
/// 每个选项关联一个题目，包含选项文本和对应分值。
/// </summary>
/// <remarks>
/// 例如 GAD-7 量表的选项："完全不会"(0分)、"好几天"(1分)、"超过一半的天数"(2分)、"几乎每天"(3分)。
/// </remarks>
public class XyAdminScaleOptionOutput
{
    public long Id { get; set; }
    /// <summary>关联的题目 Id</summary>
    public long QuestionId { get; set; }
    /// <summary>选项文本，如"完全不会"</summary>
    public string OptionText { get; set; }
    /// <summary>该选项的得分值，用于量表计分计算</summary>
    public decimal Score { get; set; }
    /// <summary>排序序号，决定了选项在 UI 上的展示顺序</summary>
    public int SortNo { get; set; }
    public DateTime CreateTime { get; set; }
}