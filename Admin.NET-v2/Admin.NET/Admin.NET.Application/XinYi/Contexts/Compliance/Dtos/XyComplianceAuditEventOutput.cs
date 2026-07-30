namespace Admin.NET.Application;

public class XyComplianceAuditEventOutput
{
    public long Id { get; set; }
    public long? UserId { get; set; }
    public long? ParticipantId { get; set; }
    public long? ProjectId { get; set; }
    public string Action { get; set; }
    public string Summary { get; set; }
    public string PayloadSummary { get; set; }
    public DateTime EventTime { get; set; }
}