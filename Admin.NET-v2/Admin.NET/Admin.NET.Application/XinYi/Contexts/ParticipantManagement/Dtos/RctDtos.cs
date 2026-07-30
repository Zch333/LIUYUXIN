using System.ComponentModel.DataAnnotations;

namespace Admin.NET.Application;

/// <summary>
/// RCT 随机化执行输入参数 DTO。
/// 指定项目、随机种子和分层变量，触发自动随机分组操作。
/// </summary>
/// <remarks>
/// 🧪 分层随机化（Stratified Randomization）：
/// 在随机分组时，根据被试的某些关键变量（如性别、年龄段）进行分层，
/// 确保实验组和对照组在这些变量上的分布均衡，减少混淆变量的影响。
/// 不指定分层变量时执行简单随机化。
/// 
/// 📘 RandomSeed（随机种子）：
/// 由前端或用户输入，用于初始化伪随机数生成器。
/// 保存种子到 XyRandomizationRecord 中可以确保随机化过程可复现。
/// </remarks>
public class XyRctRandomizeInput
{
    /// <summary>待执行随机化的项目 Id</summary>
    [Required]
    public long ProjectId { get; set; }

    /// <summary>
    /// 伪随机数种子，用于保证随机化可复现。
    /// 通常使用 8-16 位长度的字母数字字符串。
    /// </summary>
    [Required, MaxLength(64)]
    public string RandomSeed { get; set; }

    /// <summary>
    /// 分层变量字段名列表。
    /// 例如 ["gender", "ageRange"] 表示按性别和年龄段分层。
    /// 为空列表时执行简单随机化（不分层）。
    /// </summary>
    public List<string> StratifyVariables { get; set; } = new();
}
