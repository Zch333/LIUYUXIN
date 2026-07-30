namespace Admin.NET.Application;

/// <summary>
/// 学生端量表题目输出 DTO。
/// 包含题目标题、所属维度和该题的选项列表。
/// 🧠 业务含义：维度（Dimension）信息可用于后续按子维度分析得分，
/// 如"认知抑制"、"情绪调节"等心理学构念。
/// </summary>
public class XyClientScaleQuestionOutput
{
    /// <summary>题目 Id</summary>
    public long QuestionId { get; set; }
    /// <summary>题目序号</summary>
    public int SortNo { get; set; }
    /// <summary>题目标题/题干文案</summary>
    public string QuestionText { get; set; }
    /// <summary>题目归属子维度（如"抑郁情绪"、"认知抑制"等）</summary>
    public string Dimension { get; set; }
    /// <summary>该题的选项列表</summary>
    public List<XyClientScaleOptionOutput> Options { get; set; } = new();
}
