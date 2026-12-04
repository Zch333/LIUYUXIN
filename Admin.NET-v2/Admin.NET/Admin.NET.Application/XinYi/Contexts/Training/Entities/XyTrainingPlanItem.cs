// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
// 
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
// 
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 心忆轻训训练计划关联具体任务实体（XyTrainingPlanItem）。
/// 约定计划中某一天对应的具体训练科目。
/// 👉 例如：Day 1 做 N-back（SortNo=1），Day 2 做 Stroop（SortNo=1）再 SpatialSpan（SortNo=2）。
/// 📘 语法：class 而非 record，因为 SqlSugar ORM 实体需要可变属性和无参构造函数。
/// </summary>
[SugarTable("xy_training_plan_item", "心忆轻训训练计划条目表")]
[SugarIndex("idx_xy_plan_item_plan", nameof(PlanId), OrderByType.Asc)]
public class XyTrainingPlanItem : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 关联的训练计划 Id（外键到 XyTrainingPlan）
    /// </summary>
    [SugarColumn(ColumnDescription = "计划Id")]
    public long PlanId { get; set; }

    /// <summary>
    /// 训练任务 Id（外键到 XyTrainingTask）。
    /// </summary>
    [SugarColumn(ColumnDescription = "训练任务Id")]
    public long TaskId { get; set; }

    /// <summary>
    /// 计划执行的天数序号，例如 Day 1 对应数值 1、Day 2 对应 2。
    /// 🧠 业务含义：训练方案通常按天编排（如"8 周方案"每天有不同的训练组合），
    /// DayNo 映射到方案的第 N 天。
    /// </summary>
    [SugarColumn(ColumnDescription = "计划日序号")]
    public int DayNo { get; set; }

    /// <summary>
    /// 同一天内的多个训练项目的排序权重。
    /// 🧠 业务含义：同一天可能安排多个训练模块（如先 N-back 后 Stroop），SortNo 决定了呈现顺序。
    /// </summary>
    [SugarColumn(ColumnDescription = "排序")]
    public int SortNo { get; set; }
}