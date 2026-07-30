using System.ComponentModel.DataAnnotations;

namespace Admin.NET.Application;

/// <summary>
/// 学生端提交量表答卷的完整输入 DTO。
/// 包含量表 Id、测评时点和答案列表。
/// 🧠 业务含义：前端完成所有题目后，一次性提交整套答卷。
/// 后端校验后重新计算得分，驱动被试状态流转和风险规则评估。
/// 📘 语法：[Required] 确保 ScaleId 必填，Answers 初始化为空列表避免 NullReferenceException。
/// </summary>
public class XyScaleSubmitInput
{
    /// <summary>量表 Id</summary>
    [Required]
    public long ScaleId { get; set; }

    /// <summary>测评时点（T0 / 每周 / T1 / T2 / T3 / 反馈）</summary>
    public XyScaleTimePointEnum TimePoint { get; set; }
    /// <summary>题目答案列表</summary>
    public List<XyScaleAnswerInput> Answers { get; set; } = new();
}
