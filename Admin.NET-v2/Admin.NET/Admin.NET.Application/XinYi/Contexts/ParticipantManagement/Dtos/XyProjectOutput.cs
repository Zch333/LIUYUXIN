namespace Admin.NET.Application;

/// <summary>
/// 研究项目输出 DTO。
/// 展示项目的基本信息、状态，以及当前入组人数和成员数统计。
/// </summary>
public class XyProjectOutput
{
    public long Id { get; set; }
    /// <summary>项目名称</summary>
    public string ProjectName { get; set; }
    /// <summary>项目唯一编号</summary>
    public string ProjectCode { get; set; }
    /// <summary>PI 用户 Id</summary>
    public long? PiUserId { get; set; }
    /// <summary>关联学校 Id</summary>
    public long? SchoolId { get; set; }
    /// <summary>开始日期</summary>
    public DateTime? StartDate { get; set; }
    /// <summary>结束日期</summary>
    public DateTime? EndDate { get; set; }
    /// <summary>目标样本量</summary>
    public int SampleTarget { get; set; }
    /// <summary>测评时点 JSON 配置</summary>
    public string TimePointConfigJson { get; set; }
    /// <summary>项目审核状态</summary>
    public XyReviewStatusEnum Status { get; set; }
    /// <summary>当前入组的被试人数（动态统计）</summary>
    public int ParticipantCount { get; set; }
    /// <summary>项目成员数（动态统计）</summary>
    public int MemberCount { get; set; }
    /// <summary>创建时间</summary>
    public DateTime CreateTime { get; set; }
}
