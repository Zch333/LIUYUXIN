namespace Admin.NET.Application;

/// <summary>
/// 科研端量表答题明细输出 DTO。
/// 展示每个被试在某次量表评估中每道题的作答结果。
/// </summary>
public class XyResearchScaleAnswerOutput
{
    public long Id { get; set; }
    /// <summary>所属答卷 Id（关联量表响应表）</summary>
    public long ResponseId { get; set; }
    /// <summary>题目 Id</summary>
    public long QuestionId { get; set; }
    /// <summary>所选选项 Id（可为空，表示未作答）</summary>
    public long? OptionId { get; set; }
    /// <summary>本题得分（已处理反向计分）</summary>
    public decimal Score { get; set; }
}
