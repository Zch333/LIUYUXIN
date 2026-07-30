namespace Admin.NET.Application;

/// <summary>
/// 学生端量表详情输出 DTO。
/// 包含量表元信息、非诊断化引导语和完整的题目 + 选项列表。
/// 🧠 业务含义：学生端作答量表时需要的完整题目信息。Instruction 字段
/// 使用非诊断化语言（如"本测评仅用于训练反馈，不构成医学诊断"）符合伦理要求。
/// </summary>
public class XyClientScaleDetailOutput
{
    /// <summary>量表 Id</summary>
    public long ScaleId { get; set; }
    /// <summary>量表名称</summary>
    public string Name { get; set; }
    /// <summary>量表编码</summary>
    public string Code { get; set; }
    /// <summary>版本号</summary>
    public string Version { get; set; }
    /// <summary>非诊断化引导语（提示学生真实作答，声明非医学诊断）</summary>
    public string Instruction { get; set; }
    /// <summary>题目列表（含选项）</summary>
    public List<XyClientScaleQuestionOutput> Questions { get; set; } = new();
}
