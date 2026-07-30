namespace Admin.NET.Application;

/// <summary>
/// 学生端提交量表答案的输入 DTO。
/// 每题一个条目，包含题目 Id、选中的选项 Id 和分值。
/// 🧠 业务含义：后端收到答案后，会重新根据选项配置计算分值（不信任前端传入的 Score），
/// 防止数据篡改。详见 ClientAppService.Scale.cs 的 RecalculateScaleAnswers 方法。
/// </summary>
public class XyScaleAnswerInput
{
    /// <summary>题目 Id</summary>
    public long QuestionId { get; set; }
    /// <summary>选中选项的 Id（部分开放式题目可为空）</summary>
    public long? OptionId { get; set; }
    /// <summary>前端计算的分值（后端会重算，此字段仅用于参考/日志）</summary>
    public decimal Score { get; set; }
}
