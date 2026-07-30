using System.ComponentModel.DataAnnotations;

namespace Admin.NET.Application;

/// <summary>
/// 新增学校的输入参数 DTO。
/// 包含学校基本信息字段，配合 FluentValidation / DataAnnotations 做前端校验。
/// </summary>
/// <remarks>
/// 📘 DTO（Data Transfer Object，数据传输对象）：
/// 用于在 API 请求/响应中传输数据，不包含业务逻辑。
/// 与实体（Entity）分离的原因是：
/// 1. 避免将实体内部结构暴露给客户端
/// 2. 按需裁剪字段，不传递不需要的数据
/// 3. 减少 API 侧的耦合风险
/// </remarks>
public class AddXySchoolInput
{
    /// <summary>
    /// 学校名称，必填，最长 128 字符。
    /// 例如"心忆第一中学""华南师范大学附属中学"。
    /// </summary>
    [Required(ErrorMessage = "学校名称不能为空"), MaxLength(128)]
    public string Name { get; set; }

    /// <summary>
    /// 学校编码，必填，最长 64 字符。
    /// 全局唯一，用于批量导入和接口对接。
    /// </summary>
    [Required(ErrorMessage = "学校编码不能为空"), MaxLength(64)]
    public string Code { get; set; }

    /// <summary>
    /// 学校联系人姓名，可选，最长 64 字符。
    /// 通常为对接心理教师或德育处负责人。
    /// </summary>
    [MaxLength(64)]
    public string ContactName { get; set; }

    /// <summary>
    /// 学校联系人电话，可选，最长 32 字符。
    /// </summary>
    [MaxLength(32)]
    public string ContactPhone { get; set; }

    /// <summary>
    /// 备注信息，可选，最长 256 字符。
    /// </summary>
    [MaxLength(256)]
    public string Remark { get; set; }
}
