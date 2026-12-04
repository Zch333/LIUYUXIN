using System.ComponentModel.DataAnnotations;
using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 项目成员关联实体（XyProjectMember）。
/// 用于将系统用户（教师、研究助理、合规人员等）关联到特定研究项目，
/// 并赋予项目内角色和对应的数据访问权限。
/// </summary>
/// <remarks>
/// 👥 业务含义：
/// 一个研究项目通常由多人协作完成，包括 PI（首席研究员）、
/// CoPI（共同研究员）、RA（研究助理）、Compliance（合规人员）等。
/// XyProjectMember 定义了谁有权访问该项目的数据，以及以什么角色访问。
/// 
/// 权限判定流程：
/// 1. [XyAuthorize(XyRole.Teacher)] 确保用户具有教师角色
/// 2. ResearchAccessPolicy.GetRoleCodes 获取用户的角色编码
/// 3. 角色编码对应项目内的数据访问范围（如 PI 可查看全部数据）
/// 
/// 📘 RoleCode 不是系统角色（XyRole），而是项目内角色：
/// XyRole 是系统级角色（如 Admin、Teacher、Researcher），
/// RoleCode 是项目级角色（如 "PI"、"RA"），两者分层管理。
/// </remarks>
[SugarTable("xy_project_member", "心忆轻训项目成员表")]
[SugarIndex("idx_xy_proj_member_proj_user", nameof(ProjectId), OrderByType.Asc, nameof(UserId), OrderByType.Asc)]
public class XyProjectMember : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 关联的项目 Id，外键逻辑关联 xy_project 表。
    /// </summary>
    [SugarColumn(ColumnDescription = "项目Id")]
    public long ProjectId { get; set; }

    /// <summary>
    /// 系统用户 Id（如研究助理、合规专家、数据管理员等）。
    /// 关联到 SysUser 表。
    /// </summary>
    [SugarColumn(ColumnDescription = "用户Id")]
    public long UserId { get; set; }

    /// <summary>
    /// 项目内的角色编码。
    /// 例如 "PI"（首席研究员）、"CoPI"（共同研究员）、
    /// "RA"（研究助理）、"Compliance"（合规员）等。
    /// 不同的角色编码对应不同的数据访问范围和操作权限。
    /// </summary>
    [SugarColumn(ColumnDescription = "项目角色编码", Length = 64)]
    [MaxLength(64)]
    public string RoleCode { get; set; }
}
