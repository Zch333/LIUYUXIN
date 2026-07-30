namespace Admin.NET.Application;

/// <summary>
/// 被试账号信息输出 DTO（管理端使用）。
/// 展示被试账号的完整信息，包含系统账号状态、被试档案属性和知情状态。
/// </summary>
public class XyParticipantAccountOutput
{
    /// <summary>被试档案 Id（XyParticipant.Id）</summary>
    public long Id { get; set; }
    /// <summary>系统用户 Id（SysUser.Id）</summary>
    public long UserId { get; set; }
    /// <summary>登录账号名</summary>
    public string Account { get; set; }
    /// <summary>学生真实姓名</summary>
    public string RealName { get; set; }
    /// <summary>系统账号状态：PendingLogin/Enabled/Disabled/Locked</summary>
    public StatusEnum AccountStatus { get; set; }
    /// <summary>被试编号</summary>
    public string ParticipantNo { get; set; }
    /// <summary>所属项目 Id</summary>
    public long ProjectId { get; set; }
    /// <summary>学校 Id</summary>
    public long SchoolId { get; set; }
    /// <summary>班级 Id</summary>
    public long ClassId { get; set; }
    /// <summary>年级名称</summary>
    public string GradeName { get; set; }
    /// <summary>性别</summary>
    public string Gender { get; set; }
    /// <summary>年龄段</summary>
    public string AgeRange { get; set; }
    /// <summary>是否未成年人</summary>
    public bool IsMinor { get; set; }
    /// <summary>知情同意签署状态</summary>
    public XyConsentStatusEnum ConsentStatus { get; set; }
    /// <summary>监护人授权状态</summary>
    public XyConsentStatusEnum GuardianConsentStatus { get; set; }
    /// <summary>心理风险等级</summary>
    public XyRiskLevelEnum RiskLevel { get; set; }
    /// <summary>被试生命周期状态</summary>
    public XyParticipantStatusEnum Status { get; set; }
}
