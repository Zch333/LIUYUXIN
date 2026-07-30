namespace Admin.NET.Application;

/// <summary>
/// 科研端被试列表输出 DTO。
/// 展示被试的档案信息、知情同意状态、RCT 分组标签、风险等级和生命周期状态。
/// 支持脱敏标记（IsMasked），科研端根据用户角色决定是否展示脱敏信息。
/// </summary>
public class XyResearchParticipantOutput
{
    public long Id { get; set; }
    /// <summary>系统用户 Id</summary>
    public long UserId { get; set; }
    /// <summary>被试编号（去标识化）</summary>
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
    /// <summary>RCT 分组 Id</summary>
    public long? RctGroupId { get; set; }
    /// <summary>RCT 组别编码（如 "Training"/"ActiveControl"）</summary>
    public string RctGroupCode { get; set; }
    /// <summary>RCT 盲态标签（如 "A组"/"B组"）</summary>
    public string RctBlindLabel { get; set; }
    /// <summary>心理风险等级</summary>
    public XyRiskLevelEnum RiskLevel { get; set; }
    /// <summary>被试生命周期状态</summary>
    public XyParticipantStatusEnum Status { get; set; }
    /// <summary>是否已脱敏处理</summary>
    public bool IsMasked { get; set; }
}
