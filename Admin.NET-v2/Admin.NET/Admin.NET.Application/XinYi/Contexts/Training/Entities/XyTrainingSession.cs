// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
// 
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
// 
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 心忆轻训训练单元（Session）实体（XyTrainingSession）。
/// 对应被试每天打开网页完成一次干预的汇总成绩单及性能遥测。
/// 🧠 业务含义：Session 是被试单次训练的生命周期记录，从开始（Started）→ 上传（Uploaded）→ 完成（Finished），
/// 或异常中断（Interrupted）。Session 承载了被试在本次训练中的总体表现指标（正确数、反应时等）。
/// 📘 语法：[SugarTable] 是 SqlSugar 的表映射注解，第二个参数为表中文注释（自动建表用）。
/// [SugarIndex] 声明数据库索引以加速按被试或按任务的查询。
/// </summary>
[SugarTable("xy_training_session", "心忆轻训训练Session表")]
[SugarIndex("idx_xy_training_session_participant", nameof(ParticipantId), OrderByType.Asc)]
[SugarIndex("idx_xy_training_session_task", nameof(TaskId), OrderByType.Asc)]
public class XyTrainingSession : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 被试的档案 Id（外键到 XyParticipant）。
    /// 📘 语法：long 类型对应数据库 bigint，是心忆轻训通用的主键/外键类型。
    /// </summary>
    [SugarColumn(ColumnDescription = "被试Id")]
    public long ParticipantId { get; set; }

    /// <summary>
    /// 关联的科研项目 Id（外键到 XyResearchProject）。
    /// 🧠 业务含义：一个研究项目包含多个被试多次训练 Session，通过 ProjectId 关联到 RCT 分组方案。
    /// </summary>
    [SugarColumn(ColumnDescription = "项目Id")]
    public long ProjectId { get; set; }

    /// <summary>
    /// 进行的训练任务 Id（外键到 XyTrainingTask）。
    /// </summary>
    [SugarColumn(ColumnDescription = "任务Id")]
    public long TaskId { get; set; }

    /// <summary>
    /// 任务类型（Stroop、Nback等）
    /// </summary>
    [SugarColumn(ColumnDescription = "任务类型")]
    public XyTaskTypeEnum TaskType { get; set; }

    /// <summary>
    /// 本次训练的实际启动时间。
    /// 📘 语法：DateTime 对应数据库 timestamp 类型，默认值为 DateTime.Now（当前服务器时间）。
    /// </summary>
    [SugarColumn(ColumnDescription = "开始时间")]
    public DateTime StartTime { get; set; } = DateTime.Now;

    /// <summary>
    /// 训练结束或上传时间。
    /// 🧠 业务含义：EndTime 在 Upload 时填充（Status→Uploaded），Finish 时可能补充更新。
    /// </summary>
    [SugarColumn(ColumnDescription = "结束时间")]
    public DateTime? EndTime { get; set; }

    /// <summary>
    /// 该 Session 中有效反应答题（Trial）总数。
    /// 🧠 业务含义：Trial 是认知心理学实验的最小分析单元——一次刺激呈现 + 一次按键反应。
    /// 总 Trial 数反映了单次训练的训练量/训练时长。
    /// </summary>
    [SugarColumn(ColumnDescription = "Trial总数")]
    public int TotalTrialsCount { get; set; }

    /// <summary>
    /// 被试做出正确反应的答题数。
    /// 🧠 业务含义：正确率（CorrectTrialsCount / TotalTrialsCount）是认知表现的核心指标，
    /// 用于驱动自适应难度调节（正确率 > 阈值则升阶）。
    /// </summary>
    [SugarColumn(ColumnDescription = "正确Trial数")]
    public int CorrectTrialsCount { get; set; }

    /// <summary>
    /// 整个 Session 内被试做出按键反应的平均耗时（单位：毫秒）。
    /// 🧠 业务含义：平均反应时是认知加工效率的重要指标——在正确率相近的情况下，
    /// 更快的反应时通常意味着更好的认知控制或工作记忆能力。
    /// </summary>
    [SugarColumn(ColumnDescription = "平均反应时")]
    public decimal AverageReactionTime { get; set; }

    /// <summary>
    /// 开始训练时，前端采集的浏览器硬件与设备检测环境快照 JSON（如分辨率、按键测试结果）。
    /// 🧠 业务含义：用于后续数据分析时排除因设备差异导致的实验误差。
    /// </summary>
    [SugarColumn(ColumnDescription = "设备检测快照JSON", ColumnDataType = "text", IsNullable = true)]
    public string DeviceCheckSnapshotJson { get; set; }

    /// <summary>
    /// 答题环境防作弊与质量监测遥测数据，包含切屏次数、丢帧频次等 JSON。
    /// 🧠 业务含义：工作记忆训练对外部干扰敏感——切屏、窗口失焦、丢帧都会影响刺激呈现的精确时机，
    /// 进而影响实验效度。此字段用于标记哪些 Trial 可能受干扰。
    /// </summary>
    [SugarColumn(ColumnDescription = "质量遥测JSON", ColumnDataType = "text", IsNullable = true)]
    public string QualityTelemetryJson { get; set; }

    /// <summary>
    /// 训练 Session 所处的流转状态：已开始（Started）/ 已上传（Uploaded）/ 已完成结算（Finished）/ 异常中断（Interrupted）。
    /// 🧠 业务含义：Session 生命周期由状态机管理。Started 表示训练开始（尚未持久化 Trial 数据），
    /// Uploaded 表示前端已上报 Trial 明细，Finished 表示已完成星尘结算并标记为当日训练完成。
    /// 📘 语法：enum 默认值由 Status = XySessionStatusEnum.Started 在构造函数前内联初始化。
    /// </summary>
    [SugarColumn(ColumnDescription = "Session状态")]
    public XySessionStatusEnum Status { get; set; } = XySessionStatusEnum.Started;
}