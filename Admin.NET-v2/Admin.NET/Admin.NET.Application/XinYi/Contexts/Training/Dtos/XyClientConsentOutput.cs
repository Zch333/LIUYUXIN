namespace Admin.NET.Application;

/// <summary>
/// 学生端知情同意书内容输出 DTO。
/// 向学生展示最新的知情同意模板，供其阅读后电子签署。
/// 🧠 业务含义：知情同意是科研伦理的核心流程——被试必须充分了解研究目的、
/// 程序、风险和收益后自愿决定是否参与。本项目面向未成年人群体，
/// 还需同时获取监护人授权（监护人版知情同意书）。
/// 📘 语法：DTO 与 Entity 分离，避免直接将数据库实体暴露给前端 API。
/// </summary>
public class XyClientConsentOutput
{
    /// <summary>知情同意书模板 Id</summary>
    public long TemplateId { get; set; }
    /// <summary>同意书标题，如"青少年工作记忆训练研究知情同意书"</summary>
    public string Title { get; set; }
    /// <summary>版本号，用于追踪伦理审核版本迭代</summary>
    public string Version { get; set; }
    /// <summary>知情同意书全文（富文本/HTML 内容）</summary>
    public string Content { get; set; }
    /// <summary>模板是否启用</summary>
    public bool IsEnabled { get; set; }
    /// <summary>模板创建时间</summary>
    public DateTime CreateTime { get; set; }
    /// <summary>是否超过一年有效期（伦理审查通常要求知情同意书每年更新）</summary>
    public bool IsExpired { get; set; }
    /// <summary>版本过期警告文案（如果超过一年，提示联系项目管理员复核）</summary>
    public string VersionWarning { get; set; }
}