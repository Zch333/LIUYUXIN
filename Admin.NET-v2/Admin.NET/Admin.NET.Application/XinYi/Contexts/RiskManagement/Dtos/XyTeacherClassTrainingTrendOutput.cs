namespace Admin.NET.Application;

/// <summary>
/// 教师端班级训练趋势输出 DTO。
/// 包含班级每日训练完成情况的统计数据，用于生成趋势图。
/// </summary>
public class XyTeacherClassTrainingTrendOutput
{
    /// <summary>班级 Id</summary>
    public long ClassId { get; set; }
    /// <summary>班级总人数</summary>
    public int TotalParticipants { get; set; }
    /// <summary>每日训练统计列表</summary>
    public List<XyTeacherDailyTrainingStat> DailyStats { get; set; } = new();
}
