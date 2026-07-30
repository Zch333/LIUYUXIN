namespace Admin.NET.Application;

/// <summary>
/// 学生端待完成量表列表输出 DTO。
/// 展示学生还有哪些量表未完成，包括量表名称和测评时点。
/// 🧠 业务含义：学生需要在特定测评时点（如 T0 基线、每周监测）完成相应量表。
/// 系统会过滤已完成的量表，仅返回未完成项。
/// </summary>
public class XyClientScaleTodoOutput
{
    /// <summary>量表 Id</summary>
    public long ScaleId { get; set; }
    /// <summary>量表名称，如"PHQ-9 抑郁症筛查量表"</summary>
    public string Name { get; set; }
    /// <summary>量表编码，如 "PHQ9"</summary>
    public string Code { get; set; }
    /// <summary>测评时点（T0 基线 / 每周 / T1 中测 / T2 后测等）</summary>
    public XyScaleTimePointEnum TimePoint { get; set; }
    /// <summary>题目数量，便于前端显示预计完成时间</summary>
    public int QuestionCount { get; set; }
}
