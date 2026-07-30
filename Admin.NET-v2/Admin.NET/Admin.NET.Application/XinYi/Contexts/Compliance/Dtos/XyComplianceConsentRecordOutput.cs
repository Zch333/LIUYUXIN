namespace Admin.NET.Application;

public class XyComplianceConsentRecordOutput
{
    public long Id { get; set; }
    public long ParticipantId { get; set; }
    public string ParticipantNo { get; set; }
    public long TemplateId { get; set; }
    public string TemplateVersion { get; set; }
    public XyConsentStatusEnum Status { get; set; }
    public DateTime SignedTime { get; set; }
    public string SignatureHash { get; set; }
}