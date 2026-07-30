namespace Admin.NET.Application;

/// <summary>
/// 被试简化输出 DTO（用于学生端）。
/// 仅包含外部接口必需的字段，不暴露内部管理信息。
/// </summary>
public class XyParticipantOutput
{
    public long Id { get; set; }
    /// <summary>系统用户 Id</summary>
    public long UserId { get; set; }
    /// <summary>被试编号</summary>
    public string ParticipantNo { get; set; }
    /// <summary>所属项目 Id</summary>
    public long ProjectId { get; set; }
    /// <summary>学校 Id</summary>
    public long SchoolId { get; set; }
    /// <summary>班级 Id</summary>
    public long ClassId { get; set; }
    /// <summary>知情同意状态</summary>
    public XyConsentStatusEnum ConsentStatus { get; set; }
    /// <summary>风险等级</summary>
    public XyRiskLevelEnum RiskLevel { get; set; }
    /// <summary>被试生命周期状态</summary>
    public XyParticipantStatusEnum Status { get; set; }
}
