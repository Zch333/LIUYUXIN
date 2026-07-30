namespace Admin.NET.Application;

/// <summary>
/// 科研端训练会话输出 DTO。
/// 展示一次训练会话的概要信息，包括完成情况、正确率和反应时质量指标。
/// </summary>
public class XyResearchTrainingSessionOutput
{
    public long Id { get; set; }
    /// <summary>被试 Id</summary>
    public long ParticipantId { get; set; }
    /// <summary>被试编号</summary>
    public string ParticipantNo { get; set; }
    /// <summary>所属项目 Id</summary>
    public long ProjectId { get; set; }
    /// <summary>训练任务 Id</summary>
    public long TaskId { get; set; }
    /// <summary>任务类型（NBack/Stroop/DualTask）</summary>
    public XyTaskTypeEnum TaskType { get; set; }
    /// <summary>会话开始时间</summary>
    public DateTime StartTime { get; set; }
    /// <summary>会话结束时间（未完成时为 null）</summary>
    public DateTime? EndTime { get; set; }
    /// <summary>Trial 总数</summary>
    public int TotalTrialsCount { get; set; }
    /// <summary>正确 Trial 数</summary>
    public int CorrectTrialsCount { get; set; }
    /// <summary>平均反应时（毫秒）</summary>
    public decimal AverageReactionTime { get; set; }
    /// <summary>设备检测快照 JSON</summary>
    public string DeviceCheckSnapshotJson { get; set; }
    /// <summary>质控遥测 JSON（含切屏、失焦、长帧标记）</summary>
    public string QualityTelemetryJson { get; set; }
    /// <summary>会话状态：进行中/已完成/已放弃/异常中断</summary>
    public XySessionStatusEnum Status { get; set; }
    /// <summary>是否已脱敏</summary>
    public bool IsMasked { get; set; }
}
