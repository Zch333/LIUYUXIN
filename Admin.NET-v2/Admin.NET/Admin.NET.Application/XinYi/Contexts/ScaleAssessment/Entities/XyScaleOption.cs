// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
// 
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
// 
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

using System.ComponentModel.DataAnnotations;
using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 心忆轻训量表题目选项实体（XyScaleOption）。
/// 定义每个选项的展示文案和对应分值。
/// 🧠 业务含义：量表题目通常有 4~5 个选项（如"完全没有"=0分、"有几天"=1分等），
/// 每个选项的分值在提交时由后端重新计算，不信任前端传入值。
/// </summary>
[SugarTable("xy_scale_option", "心忆轻训量表选项表")]
[SugarIndex("idx_xy_scale_option_question", nameof(QuestionId), OrderByType.Asc)]
public class XyScaleOption : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 关联的量表题目 Id（外键到 XyScaleQuestion）。
    /// </summary>
    [SugarColumn(ColumnDescription = "题目Id")]
    public long QuestionId { get; set; }

    /// <summary>
    /// 选项文案，例如"完全没有"、"有几天"、"有一半以上时间"。
    /// </summary>
    [SugarColumn(ColumnDescription = "选项文本", Length = 256)]
    [Required, MaxLength(256)]
    public string OptionText { get; set; }

    /// <summary>
    /// 选择该选项对应的基本分值。
    /// 🧠 业务含义：分值在量表提交时由后端 RecalculateScaleAnswers 重新计算，
    /// 前端传入的 Score 仅作参考，确保分值计算的准确性和防篡改。
    /// </summary>
    [SugarColumn(ColumnDescription = "选项分值")]
    public decimal Score { get; set; }

    /// <summary>
    /// 选项的排序权重（控制选项在 UI 上的显示顺序）。
    /// </summary>
    [SugarColumn(ColumnDescription = "排序")]
    public int SortNo { get; set; }
}