namespace Admin.NET.Application;

public class XyComplianceDataRequestOutput
{
    public long Id { get; set; }
    public long ParticipantId { get; set; }
    public string ParticipantNo { get; set; }
    public XyDataRequestTypeEnum RequestType { get; set; }
    public string Reason { get; set; }
    public XyReviewStatusEnum Status { get; set; }
    public DateTime CreateTime { get; set; }
}