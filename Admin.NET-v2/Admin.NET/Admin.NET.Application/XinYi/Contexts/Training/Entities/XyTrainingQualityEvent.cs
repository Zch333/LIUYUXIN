using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 心忆轻训训练质量遥测事件实体（XyTrainingQualityEvent）。
/// 异步保存被试切屏、丢帧等影响实验效度的非关键时序行为。
/// 🧠 业务含义：工作记忆训练对刺激呈现的精确时机高度敏感。切屏（Blur）、窗口缩放（Resize）、
/// 严重掉帧（FpsDrop）等事件会破坏刺激呈现的时间精度，进而影响实验内部效度。
/// 本实体异步记录这些事件供科研人员后续分析时标记/排除受污染的数据。
/// 📘 语法：继承 EntityBaseId（仅含 Id 主键），比 EntityBaseTenantOrgDel 更轻量，
/// 因为这些事件记录不需要租户/组织隔离和软删除。
/// </summary>
[SugarTable("xy_training_quality_event", "心忆轻训训练质量事件表")]
[SugarIndex("idx_xy_quality_event_sess", nameof(SessionId), OrderByType.Asc)]
public class XyTrainingQualityEvent : EntityBaseId
{
    /// <summary>
    /// 关联的训练 Session Id。
    /// </summary>
    public long SessionId { get; set; }

    /// <summary>
    /// 被试档案 Id。
    /// </summary>
    public long ParticipantId { get; set; }

    /// <summary>
    /// 事件类型编码，如 "Blur"（浏览器窗口失焦）、"Resize"（窗口缩放）、"FpsDrop"（严重丢帧）。
    /// 🧠 业务含义：事件类型由前端训练引擎统一编码，后端负责存储和归档，不做业务决策。
    /// </summary>
    [SugarColumn(ColumnDescription = "事件类型", Length = 64)]
    public string EventType { get; set; }

    /// <summary>
    /// 事件发生的时间戳。
    /// 📘 语法：默认值 DateTime.Now 在实体被 SqlSugar 插入时自动填充。
    /// </summary>
    [SugarColumn(ColumnDescription = "事件时间")]
    public DateTime EventTime { get; set; } = DateTime.Now;

    /// <summary>
    /// 事件详细现场数据（如切出前时长、FPS 丢帧详情）JSON。
    /// 🧠 业务含义：结构化载荷允许后期分析时进行更精细的质量标记，
    /// 如"切屏超过 3 次"可判定该 Session 的 Trial 数据不可靠。
    /// </summary>
    [SugarColumn(ColumnDescription = "事件载荷JSON", ColumnDataType = "text", IsNullable = true)]
    public string PayloadJson { get; set; }
}