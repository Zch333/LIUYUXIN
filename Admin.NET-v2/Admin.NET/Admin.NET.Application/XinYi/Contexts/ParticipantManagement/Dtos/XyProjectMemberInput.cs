using System.ComponentModel.DataAnnotations;

namespace Admin.NET.Application;

/// <summary>
/// 项目成员输入 DTO。
/// 用于添加或更新项目成员的角色分配。
/// </summary>
public class XyProjectMemberInput
{
    /// <summary>成员记录 Id（更新时必填，新增时为空）</summary>
    public long Id { get; set; }

    /// <summary>项目 Id，必填</summary>
    [Required]
    public long ProjectId { get; set; }

    /// <summary>系统用户 Id，必填</summary>
    [Required]
    public long UserId { get; set; }

    /// <summary>
    /// 项目内角色编码，必填。
    /// 如 "PI"（首席研究员）、"RA"（研究助理）、"Compliance"（合规员）等。
    /// </summary>
    [Required, MaxLength(64)]
    public string RoleCode { get; set; }
}
