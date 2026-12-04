using System.ComponentModel.DataAnnotations;
using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 心忆轻训训练计划实体（XyTrainingPlan）。
/// 计划指定被试在多长的时间周期内、每天应该完成什么任务。
/// 🧠 业务含义：训练计划对应心理学实验中的"干预方案"——例如"8周双工作记忆训练方案"
/// 定义了一组 Day 1~Day 56 的训练任务编排。一个被试在一个研究项目中通常只有一个活跃计划。
/// 计划可以是被试专属（指定 ParticipantId）或项目默认（ParticipantId 为 null 时作为全局备用计划）。
/// 📘 语法：[Required] 约束数据库 DDL 非空，[MaxLength] 约束字段长度。
/// </summary>
[SugarTable("xy_training_plan", "心忆轻训训练计划表")]
[SugarIndex("idx_xy_plan_part_enabled", nameof(ParticipantId), OrderByType.Asc, nameof(IsEnabled), OrderByType.Asc)]
public class XyTrainingPlan : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 计划名称，如"8周双工作记忆干预方案"。
    /// </summary>
    [SugarColumn(ColumnDescription = "计划名称", Length = 128)]
    [Required, MaxLength(128)]
    public string Name { get; set; }

    /// <summary>
    /// 挂载的科研干预项目 Id。
    /// </summary>
    [SugarColumn(ColumnDescription = "项目Id")]
    public long ProjectId { get; set; }

    /// <summary>
    /// 指定的被试 Id。如果为空，则表示该计划是整个科研项目下的所有被试的默认计划。
    /// 🧠 业务含义：支持个性化的训练方案——RCT 实验组和对照组可以使用不同的计划，
    /// 也可以为个别被试定制特殊训练方案（如进度落后的被试补训计划）。
    /// </summary>
    [SugarColumn(ColumnDescription = "被试Id，为空则为项目默认计划")]
    public long? ParticipantId { get; set; }

    /// <summary>
    /// 计划允许开始训练的执行日期。
    /// 🧠 业务含义：用于控制训练方案的开始窗口——被试只能在该日期之后才能开始执行此计划。
    /// 与 EndDate 配合形成训练时间窗口。
    /// </summary>
    [SugarColumn(ColumnDescription = "开始日期")]
    public DateTime? StartDate { get; set; }

    /// <summary>
    /// 计划结束的截止日期。
    /// </summary>
    [SugarColumn(ColumnDescription = "结束日期")]
    public DateTime? EndDate { get; set; }

    /// <summary>
    /// 该计划是否启用。
    /// </summary>
    [SugarColumn(ColumnDescription = "是否启用")]
    public bool IsEnabled { get; set; } = true;
}