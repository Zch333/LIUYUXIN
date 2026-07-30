namespace Admin.NET.Application;

public class XyComplianceRiskAuditOutput
{
    public long Id { get; set; }
    public long ParticipantId { get; set; }
    public string ParticipantNo { get; set; }
    public XyRiskLevelEnum RiskLevel { get; set; }
    public string TriggerReason { get; set; }
    public XyReviewStatusEnum Status { get; set; }
    public DateTime TriggerTime { get; set; }
    public DateTime? ProcessedTime { get; set; }
}