// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
// 
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
// 
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Application;

/// <summary>
/// 管理端家长授权记录输出 DTO。
/// 展示线下回收的家长知情同意授权书的状态和脱敏信息。
/// </summary>
public class XyAdminGuardianConsentOutput
{
    public long Id { get; set; }
    /// <summary>被试 Id</summary>
    public long ParticipantId { get; set; }
    /// <summary>被试编号（脱敏展示）</summary>
    public string ParticipantNo { get; set; }
    /// <summary>脱敏后的监护人姓名，如"王*明"</summary>
    public string GuardianName { get; set; }
    /// <summary>上传的授权书文件 Id，关联文件存储系统</summary>
    public long? FileId { get; set; }
    /// <summary>授权状态：待收集/已签署/监护人确认</summary>
    public XyConsentStatusEnum Status { get; set; }
    public DateTime CreateTime { get; set; }
}