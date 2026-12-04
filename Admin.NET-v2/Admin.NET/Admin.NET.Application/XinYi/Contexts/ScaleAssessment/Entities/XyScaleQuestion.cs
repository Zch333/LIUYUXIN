using System.ComponentModel.DataAnnotations;
using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 心忆轻训量表题目实体（XyScaleQuestion）。
/// 包含题目的题干、维度归属和反向计分标记。
/// 🧠 业务含义：量表题目是心理测量的基本单元。每个题目归属于一个量表，
/// 并且可以分配到特定的子维度（如"认知抑制"、"抑郁情绪"）供后续维度分析使用。
/// IsReverseScored 标记用于处理需要反向计分的题目（如积极陈述的题目）。
/// 📘 语法：[SugarTable] + [Required] + [MaxLength] 组合注解同时控制 ORM 映射和数据验证。
/// </summary>
[SugarTable("xy_scale_question", "心忆轻训量表题目表")]
[SugarIndex("idx_xy_scale_question_scale", nameof(ScaleId), OrderByType.Asc)]
public class XyScaleQuestion : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 所属量表 Id（外键到 XyScale）。
    /// </summary>
    [SugarColumn(ColumnDescription = "量表Id")]
    public long ScaleId { get; set; }

    /// <summary>
    /// 题目的显示顺序或序号。
    /// </summary>
    [SugarColumn(ColumnDescription = "题号")]
    public int SortNo { get; set; }

    /// <summary>
    /// 题目文字描述，例如"在过去两周里，你感到心情低落、沮丧或绝望吗？"
    /// </summary>
    [SugarColumn(ColumnDescription = "题干", Length = 512)]
    [Required, MaxLength(512)]
    public string QuestionText { get; set; }

    /// <summary>
    /// 题目归属的子维度，如"认知抑制"、"抑郁情绪"。
    /// 🧠 业务含义：维度用于后续按心理学构念进行子维度分析。
    /// 例如 PHQ-9 的核心维度是"抑郁"，而 SDS 则有"认知抑制"等维度。
    /// </summary>
    [SugarColumn(ColumnDescription = "维度", Length = 64)]
    [MaxLength(64)]
    public string Dimension { get; set; }

    /// <summary>
    /// 是否需要反向计分（若为真，算分时按"最大分值 - 实际得分"转换）。
    /// 🧠 业务含义：部分量表包含正向陈述和负向陈述，为减少应答偏差，
    /// 正向陈述的题目需要反向计分。例如选项 0~3 分，反向计分后 3→0、2→1。
    /// </summary>
    [SugarColumn(ColumnDescription = "是否反向计分")]
    public bool IsReverseScored { get; set; }
}
