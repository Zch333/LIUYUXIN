using System.ComponentModel.DataAnnotations;

namespace Admin.NET.Application;

/// <summary>
/// 学生签署知情同意书的输入 DTO。
/// 📘 语法：sealed record 是 C# 9+ 的引用类型，适合不可变 DTO。
/// 使用主构造函数（primary constructor）简洁声明属性。
/// </summary>
public sealed record XyConsentSignInput
{
    /// <summary>知情同意模板 Id。[Required] 保证模型验证不为空</summary>
    [Required]
    public long TemplateId { get; set; }

    /// <summary>是否已确认并同意。必须为 true 才能进入训练流程</summary>
    [Required]
    public bool Confirmed { get; set; }

    /// <summary>
    /// 签名哈希指纹（如用时间戳 + 用户标识生成的 SHA256）。
    /// 📘 长度限制 128 字符以控制数据库字段大小。
    /// </summary>
    [MaxLength(128)]
    public string SignatureHash { get; set; }
}