using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 心忆轻训被试心理风险安全预警警报实体。
/// 一旦被试提交量表触发规则，自动在此表落地一条待处理的警报，同时推送给指定老师。
/// </summary>
[SugarTable("xy_risk_alert", "心忆轻训风险预警表")]
[SugarIndex("idx_xy_risk_alert_part_status", nameof(ParticipantId), OrderByType.Asc, nameof(Status), OrderByType.Asc)]
[SugarIndex("idx_xy_risk_alert_level_time", nameof(RiskLevel), OrderByType.Asc, nameof(CreateTime), OrderByType.Asc)]
public class XyRiskAlert : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 发生心理危机的被试档案Id
    /// </summary>
    public long ParticipantId { get; set; }

    /// <summary>
    /// 触发风险的判断规则Id
    /// </summary>
    [SugarColumn(ColumnDescription = "触发规则Id", IsNullable = true)]
    public long? RuleId { get; set; }

    /// <summary>
    /// 系统判定触发警报的风险等级（黄/橙/红）
    /// </summary>
    public XyRiskLevelEnum RiskLevel { get; set; }

    /// <summary>
    /// 警报触发的底层数据原因，如"SDS抑郁自我量表总分超出中度危机值"
    /// </summary>
    [SugarColumn(ColumnDescription = "触发原因", Length = 512)]
    public string TriggerReason { get; set; }

    /// <summary>
    /// 该警报审核/流转处理状态，支持待处理、已处理面谈、已医院转介、关闭
    /// </summary>
    public XyReviewStatusEnum Status { get; set; } = XyReviewStatusEnum.Pending;

    /// <summary>
    /// 警报首次发生的写入时间
    /// </summary>
    public DateTime TriggerTime { get; set; } = DateTime.Now;

    /// <summary>
    /// 心理教师或后台处理该预警并解除或转介的结案时间
    /// </summary>
    [SugarColumn(ColumnDescription = "结案处理时间", IsNullable = true)]
    public DateTime? ProcessedTime { get; set; }
}