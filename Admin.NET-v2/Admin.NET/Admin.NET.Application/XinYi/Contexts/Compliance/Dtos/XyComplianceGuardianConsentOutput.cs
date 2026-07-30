namespace Admin.NET.Application;

public class XyComplianceGuardianConsentOutput
{
    public long Id { get; set; }
    public long ParticipantId { get; set; }
    public string ParticipantNo { get; set; }
    public string GuardianName { get; set; }
    public long? FileId { get; set; }
    public XyConsentStatusEnum Status { get; set; }
    public DateTime CreateTime { get; set; }
}