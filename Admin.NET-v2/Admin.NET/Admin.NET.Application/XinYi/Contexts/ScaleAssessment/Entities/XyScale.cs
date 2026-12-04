using System.ComponentModel.DataAnnotations;
using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 心忆轻训量表定义实体（XyScale）。
/// 维护心理学量表的元数据和计分公式。
/// 🧠 业务含义：量表是心理健康评估的核心工具（如 PHQ-9、GAD-7、SDS 等）。
/// 本实体存储量表的基本元信息（名称、编码、版本），实际的计分逻辑和维度映射
/// 由 ScoringRuleJson（JSON 配置）定义，支持灵活配置不同量表的计分规则。
/// 📘 语法：[SugarTable] 定义 ORM 表和注释，[Required] 约束 DDL 非空。
/// </summary>
[SugarTable("xy_scale", "心忆轻训量表定义表")]
[SugarIndex("idx_xy_scale_code", nameof(Code), OrderByType.Asc)]
public class XyScale : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 量表名称，例如 "PHQ-9 抑郁症筛查量表"。
    /// </summary>
    [SugarColumn(ColumnDescription = "量表名称", Length = 128)]
    [Required, MaxLength(128)]
    public string Name { get; set; }

    /// <summary>
    /// 量表编码，用于代码内部逻辑关联，例如 "PHQ9"、"GAD7"、"SDS"。
    /// 🧠 业务含义：编码可用于前端直接映射特定量表的展现样式或后端进行特定量表的特殊处理。
    /// </summary>
    [SugarColumn(ColumnDescription = "量表编码", Length = 64)]
    [Required, MaxLength(64)]
    public string Code { get; set; }

    /// <summary>
    /// 量表设计版本号，用于追踪量表的修订历史。
    /// </summary>
    [SugarColumn(ColumnDescription = "版本号", Length = 32)]
    [MaxLength(32)]
    public string Version { get; set; }

    /// <summary>
    /// 计分规则 JSON。定义各个维度的题目映射、反向计分逻辑及风险切点分值。
    /// 🧠 业务含义：支持灵活配置——不同量表有不同的维度划分和计分公式，
    /// 通过 JSON 配置驱动，无需修改代码即可新增或调整量表的计分逻辑。
    /// </summary>
    [SugarColumn(ColumnDescription = "计分规则JSON", ColumnDataType = "text", IsNullable = true)]
    public string ScoringRuleJson { get; set; }

    /// <summary>
    /// 是否启用该量表。
    /// </summary>
    [SugarColumn(ColumnDescription = "是否启用")]
    public bool IsEnabled { get; set; } = true;
}
