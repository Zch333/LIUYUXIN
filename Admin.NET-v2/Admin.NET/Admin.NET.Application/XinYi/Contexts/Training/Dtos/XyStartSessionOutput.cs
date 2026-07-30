namespace Admin.NET.Application;

/// <summary>
/// 启动训练 Session 输出 DTO（对齐 ClientAppService.Session.StartSession 赋值）。
/// </summary>
public class XyStartSessionOutput
{
    public long SessionId { get; set; }
    public long ParticipantId { get; set; }
    public long TaskId { get; set; }
    public XyTaskTypeEnum TaskType { get; set; }
    public string TaskName { get; set; }
    public string ParamsJson { get; set; }
    public string DifficultyRuleJson { get; set; }
    public string RecommendedDifficultyJson { get; set; }
    public string SessionToken { get; set; }
    public DateTime StartTime { get; set; }
}
