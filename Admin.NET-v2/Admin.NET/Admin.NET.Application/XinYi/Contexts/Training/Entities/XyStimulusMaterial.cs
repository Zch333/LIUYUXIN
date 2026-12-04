using System.ComponentModel.DataAnnotations;
using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 心忆轻训认知训练刺激材料实体（XyStimulusMaterial）。
/// 存储带有情绪极性、用于 Stroop 等实验性认知训练的特定背景、文字或图片。
/// 🧠 业务含义：情绪 Stroop 任务中，不同情绪效价（Valence）的刺激材料会引发不同的注意偏向。
/// 例如，焦虑个体会对负性威胁词（如"危险""失败"）产生更长的颜色命名反应时（Stroop 干扰效应）。
/// 本实体为这种实验范式提供灵活的材料配置能力。
/// 📘 语法：[SugarTable] 定义 ORM 表名和注释，[MaxLength] 约束字段最大字符数。
/// </summary>
[SugarTable("xy_stimulus_material", "心忆轻训刺激材料表")]
[SugarIndex("idx_xy_stimulus_task_enabled", nameof(TaskId), OrderByType.Asc, nameof(IsEnabled), OrderByType.Asc)]
public class XyStimulusMaterial : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 材料对应的训练任务 Id（外键到 XyTrainingTask）。
    /// </summary>
    [SugarColumn(ColumnDescription = "任务Id")]
    public long TaskId { get; set; }

    /// <summary>
    /// 材料展现分类，如"正性文字"、"负性图片"、"几何图形"。
    /// 🧠 业务含义：分类决定了材料在何种训练任务/条件下被呈现。
    /// 例如情绪 Stroop 可能使用"负性文字"作为实验条件，"中性文字"作为控制条件。
    /// </summary>
    [SugarColumn(ColumnDescription = "材料类型", Length = 64)]
    [MaxLength(64)]
    public string MaterialType { get; set; }

    /// <summary>
    /// 材料具体的文本刺激内容，或图片/音效资源文件链接。
    /// 🧠 业务含义：对于文字刺激直接存文本，对于图片刺激存 URL 或资源路径。
    /// </summary>
    [SugarColumn(ColumnDescription = "刺激内容", Length = 512)]
    [MaxLength(512)]
    public string Content { get; set; }

    /// <summary>
    /// 情绪效价参数（Valence），在心理学干预中用于衡量情绪唤醒或性质，如"愉快"、"悲伤"。
    /// 🧠 业务含义：Valence（效价）是情绪维度的核心指标（正性/中性/负性），
    /// 在认知训练中通过操纵刺激的效价来评估和训练情绪调节能力。
    /// </summary>
    [SugarColumn(ColumnDescription = "情绪效价", Length = 32)]
    [MaxLength(32)]
    public string Valence { get; set; }

    /// <summary>
    /// 该材料是否启用。
    /// </summary>
    [SugarColumn(ColumnDescription = "是否启用")]
    public bool IsEnabled { get; set; } = true;
}