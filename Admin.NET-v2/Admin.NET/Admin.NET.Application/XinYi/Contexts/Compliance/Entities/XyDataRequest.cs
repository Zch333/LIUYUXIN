using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 个人信息隐私删除、导出或中途退出申请记录实体。
/// 用于满足 GDPR/中国数据安全法 等"被遗忘权"和"知情权"合规性要求。
/// </summary>
[SugarTable("xy_data_request", "心忆轻训个人数据申请表")]
[SugarIndex("idx_xy_data_req_part_status", nameof(ParticipantId), OrderByType.Asc, nameof(Status), OrderByType.Asc)]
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

    /// <summary>
    /// 审批人 Id（审阅报告 P1-3：审批证据链）。
    /// </summary>
    [SugarColumn(ColumnDescription = "审批人Id", IsNullable = true)]
    public long? ReviewUserId { get; set; }

    /// <summary>
    /// 审批时间。与 Status 的 Pending→Processing/Rejected 转换同事务写入。
    /// </summary>
    [SugarColumn(ColumnDescription = "审批时间", IsNullable = true)]
    public DateTime? ReviewTime { get; set; }

    /// <summary>
    /// 审批意见（通过/拒绝理由）。
    /// </summary>
    [SugarColumn(ColumnDescription = "审批意见", Length = 512, IsNullable = true)]
    public string ReviewRemark { get; set; }
}