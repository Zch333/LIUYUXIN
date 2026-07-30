namespace Admin.NET.Application;

/// <summary>
/// 项目成员输出 DTO。
/// 展示项目成员的账号信息、真实姓名和项目角色。
/// </summary>
public class XyProjectMemberOutput
{
    public long Id { get; set; }
    /// <summary>所属项目 Id</summary>
    public long ProjectId { get; set; }
    /// <summary>系统用户 Id</summary>
    public long UserId { get; set; }
    /// <summary>登录账号</summary>
    public string Account { get; set; }
    /// <summary>真实姓名</summary>
    public string RealName { get; set; }
    /// <summary>项目角色编码</summary>
    public string RoleCode { get; set; }
    /// <summary>创建时间</summary>
    public DateTime CreateTime { get; set; }
}
