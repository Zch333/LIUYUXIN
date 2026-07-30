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
}
