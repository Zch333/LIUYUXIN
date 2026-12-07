namespace Admin.NET.Application;

/// <summary>
/// 学生端「今日待办」输出 DTO（对齐 ClientAppService.Account.Today 赋值）。
/// </summary>
public class XyTodayOutput
{
    public DateTime TodayDate { get; set; } = DateTime.Today;
    public XyConsentStatusEnum ConsentStatus { get; set; }
    public bool DeviceChecked { get; set; }
    public bool HasT0ScaleTodo { get; set; }
    public bool TodayTrainingFinished { get; set; }
    public string CurrentStage { get; set; }
    public string GatingStep { get; set; }
    public XyTrainingTaskOutput TrainingTask { get; set; }
    public string GentleReminder { get; set; }
    public bool HrvRecorded { get; set; }

    /// <summary>训练负荷动态安全阀：是否建议今日休整充能（申报书 3.4.2）。</summary>
    public bool RestDayRecommended { get; set; }

    /// <summary>安全阀触发原因摘要（非诊断化）。</summary>
    public string RestDayReason { get; set; } = string.Empty;

    /// <summary>安全阀温和提醒文案（含 5 秒正念呼吸建议）。</summary>
    public string RestDayMessage { get; set; } = string.Empty;
}
