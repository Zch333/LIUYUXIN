namespace Admin.NET.Application;

/// <summary>
/// 教师端每日训练统计 DTO。
/// 表示某一天班级内完成训练的被试人数统计。
/// </summary>
public class XyTeacherDailyTrainingStat
{
    /// <summary>统计日期</summary>
    public DateTime Date { get; set; }
    /// <summary>当天完成训练的人数</summary>
    public int TrainedCount { get; set; }
    /// <summary>班级总人数</summary>
    public int TotalCount { get; set; }
    /// <summary>当天完成率（TrainedCount / TotalCount）</summary>
    public decimal CompletionRate { get; set; }
}
