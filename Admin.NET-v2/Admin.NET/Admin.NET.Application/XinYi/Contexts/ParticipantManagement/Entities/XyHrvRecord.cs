using System.ComponentModel.DataAnnotations;
using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// HRV（心率变异性）生理记录实体（XyHrvRecord）。
/// 用于记录被试的心率变异性数据，作为干预前后自主神经系统调节功能的生理指标。
/// </summary>
/// <remarks>
/// 🧪 心理学与生理学意义：
/// HRV（Heart Rate Variability，心率变异性）是衡量自主神经系统（ANS）功能的重要指标。
/// 焦虑障碍患者通常表现为 HRV 降低（副交感神经活性减弱），
/// 因此 HRV 可以作为工作记忆训练干预效果的生理学标志物。
/// 
/// 关键指标含义：
/// - SDNN：所有正常 RR 间期的标准差，反映总体 HRV
/// - RMSSD：相邻 RR 间期差值的均方根，主要反映副交感神经（迷走神经）活性
/// - pNN50：相邻 RR 间期差值 >50ms 的比例，与 RMSSD 高度相关
/// - MeanHR：平均心率
/// - 伪迹剔除率：数据质量指标，过高说明采集过程干扰较大
/// 
/// 📘 继承 EntityBaseId：
/// HRV 记录是追加型数据（只增不删），因此继承 EntityBaseId（只有 Id 主键），
/// 不包含 EntityBaseTenantOrgDel 的逻辑删除和多租户字段。
/// BLUE.MD 10A.3 / V1.1 G2 规定了 HRV 采集的技术规范。
/// 
/// 📘 BLUE.MD 10A.3：
/// 采集方式以 WEB 手工填入为主（manual_rr 手动输入 RR 间期、
/// manual_metric 手动输入统计指标），设备蓝牙直连为远期规划。
/// </remarks>
[SugarTable("xy_hrv_record", "心忆轻训HRV生理记录表")]
[SugarIndex("idx_xy_hrv_participant", nameof(ParticipantId), OrderByType.Asc)]
[SugarIndex("idx_xy_hrv_project", nameof(ProjectId), OrderByType.Asc)]
public class XyHrvRecord : EntityBaseId
{
    /// <summary>关联的被试 Id，外键逻辑关联 xy_participant 表</summary>
    [SugarColumn(ColumnDescription = "被试Id")]
    public long ParticipantId { get; set; }

    /// <summary>关联的研究项目 Id</summary>
    [SugarColumn(ColumnDescription = "项目Id")]
    public long ProjectId { get; set; }

    /// <summary>
    /// 关联的训练会话 Id（如果是在训练过程中采集的 HRV）。
    /// 为 null 表示是在静息状态下单独采集。
    /// </summary>
    [SugarColumn(ColumnDescription = "SessionId", IsNullable = true)]
    public long? SessionId { get; set; }

    /// <summary>
    /// 采集阶段标识。
    /// "rest"：静息态采集，反映基线自主神经活动
    /// "training"：训练过程中采集，反映认知负荷下的生理反应
    /// </summary>
    [SugarColumn(ColumnDescription = "采集阶段", Length = 16)]
    [MaxLength(16)]
    public string Phase { get; set; }

    /// <summary>
    /// RR 间期序列的 JSON 格式存储。
    /// 例如 [0.682, 0.715, 0.698, ...]，单位为秒。
    /// 用于后续的高级 HRV 频域分析（LF/HF 等）。
    /// </summary>
    [SugarColumn(ColumnDescription = "RR间期JSON", ColumnDataType = "text", IsNullable = true)]
    public string RrIntervalsJson { get; set; }

    /// <summary>
    /// 平均心率（Mean Heart Rate），单位为 bpm（次/分钟）。
    /// </summary>
    [SugarColumn(ColumnDescription = "平均心率")]
    public decimal MeanHr { get; set; }

    /// <summary>
    /// SDNN（Standard Deviation of NN Intervals，所有正常 RR 间期的标准差）。
    /// 单位：毫秒（ms）。反映总体 HRV，值越高通常表示自主神经调节能力越好。
    /// </summary>
    [SugarColumn(ColumnDescription = "SDNN")]
    public decimal Sdnn { get; set; }

    /// <summary>
    /// RMSSD（Root Mean Square of Successive Differences，相邻 RR 间期差值的均方根）。
    /// 单位：毫秒（ms）。主要反映副交感神经（迷走神经）活性，
    /// 是焦虑研究中常用的 HRV 指标。
    /// </summary>
    [SugarColumn(ColumnDescription = "RMSSD")]
    public decimal Rmssd { get; set; }

    /// <summary>
    /// pNN50（相邻 RR 间期差值超过 50ms 的比例）。
    /// 与 RMSSD 高度相关，也是副交感神经活性的指标。
    /// </summary>
    [SugarColumn(ColumnDescription = "pNN50")]
    public decimal Pnn50 { get; set; }

    /// <summary>
    /// 伪迹剔除率（Artifact Ratio），百分比。
    /// 表示在预处理中剔除的异常 RR 间期占总 RR 间期的比例。
    /// 过高（如 >15%）说明数据质量较差，需要标注。
    /// 可为空，兼容手动输入统计指标的场景（此时无法计算剔除率）。
    /// </summary>
    [SugarColumn(ColumnDescription = "伪迹剔除率", IsNullable = true)]
    public decimal? ArtifactRatio { get; set; }

    /// <summary>
    /// 有效 RR 间期样本数。
    /// 剔除伪迹后参与 HRV 计算的 RR 间期总数。
    /// 样本数过少（如 &lt;180 个）的记录的统计可靠性较低。
    /// </summary>
    [SugarColumn(ColumnDescription = "有效样本数")]
    public int SampleCount { get; set; }

    /// <summary>
    /// 采集来源标识。
    /// "manual_rr"：手动输入 RR 间期序列
    /// "manual_metric"：手动输入统计指标（SDNN, RMSSD 等）
    /// "import"：从设备软件导出文件导入
    /// "bluetooth"：蓝牙设备实时采集（远期规划）
    /// </summary>
    [SugarColumn(ColumnDescription = "采集来源", Length = 32)]
    [MaxLength(32)]
    public string CaptureSource { get; set; }

    /// <summary>
    /// 采集设备型号（如 "Polar H10"、"Empatica E4"）。
    /// 记录设备信息便于后续分析设备间的一致性。
    /// </summary>
    [SugarColumn(ColumnDescription = "设备型号", Length = 64, IsNullable = true)]
    [MaxLength(64)]
    public string DeviceModel { get; set; }

    /// <summary>
    /// 原始采集时间，由前端或录入人员指定的实际测量时间。
    /// 默认为当前时间，但可以根据实际情况调整。
    /// </summary>
    [SugarColumn(ColumnDescription = "采集时间")]
    public DateTime CaptureTime { get; set; } = DateTime.Now;

    /// <summary>
    /// 录入人系统用户 Id，用于追溯谁录入了这条 HRV 记录。
    /// </summary>
    [SugarColumn(ColumnDescription = "录入人UserId")]
    public long EnteredByUserId { get; set; }

    /// <summary>
    /// 备注信息，如采集时的特殊情况、被试状态等。
    /// </summary>
    [SugarColumn(ColumnDescription = "备注", Length = 256, IsNullable = true)]
    [MaxLength(256)]
    public string Note { get; set; }

    /// <summary>
    /// 记录创建时间，仅在插入时设置（IsOnlyIgnoreUpdate = true），更新时不修改。
    /// </summary>
    [SugarColumn(ColumnDescription = "创建时间", IsNullable = true, IsOnlyIgnoreUpdate = true)]
    public DateTime CreateTime { get; set; } = DateTime.Now;
}
