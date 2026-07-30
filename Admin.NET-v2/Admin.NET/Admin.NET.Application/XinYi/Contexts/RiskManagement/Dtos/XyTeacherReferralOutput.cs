namespace Admin.NET.Application;

/// <summary>
/// 教师端转介记录输出的 DTO。
/// 用于分页展示转介记录列表。
/// </summary>
public class XyTeacherReferralOutput
{
    /// <summary>转介记录 Id</summary>
    public long Id { get; set; }
    /// <summary>被转介学生 Id</summary>
    public long ParticipantId { get; set; }
    /// <summary>被转介学生编号（匿名化展示）</summary>
    public string ParticipantNo { get; set; }
    /// <summary>关联风险预警 Id</summary>
    public long? AlertId { get; set; }
    /// <summary>转介去向（医院/心理中心名称）</summary>
    public string ReferralTo { get; set; }
    /// <summary>转介说明/备注</summary>
    public string Remark { get; set; }
    /// <summary>创建时间</summary>
    public DateTime CreateTime { get; set; }
}
