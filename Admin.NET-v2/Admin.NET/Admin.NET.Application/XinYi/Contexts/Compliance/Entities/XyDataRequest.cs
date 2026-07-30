using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 个人信息隐私删除、导出或中途退出申请记录实体。
/// 用于满足 GDPR/中国数据安全法 等"被遗忘权"和"知情权"合规性要求。
/// </summary>
[SugarTable("xy_data_request", "心忆轻训个人数据申请表")]
public class XyDataRequest : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 发起请求的被试档案Id
    /// </summary>
    public long ParticipantId { get; set; }

    /// <summary>
    /// 请求类型，支持：导出个人所有数据明细、删除个人数据（去标识化）、中途退出干预研究
    /// </summary>
    public XyDataRequestTypeEnum RequestType { get; set; }

    /// <summary>
    /// 被试或家长陈述的退组/删除原因
    /// </summary>
    [SugarColumn(ColumnDescription = "申请原因", Length = 512)]
    public string Reason { get; set; }

    /// <summary>
    /// 请求的合规审核处理状态
    /// </summary>
    public XyReviewStatusEnum Status { get; set; } = XyReviewStatusEnum.Pending;
}