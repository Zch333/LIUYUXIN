namespace Admin.NET.Application;

public class XyComplianceExportJobOutput
{
    public long Id { get; set; }
    public long ProjectId { get; set; }
    public string DatasetType { get; set; }
    public string ApplyReason { get; set; }
    public XyReviewStatusEnum Status { get; set; }
    public DateTime? ExpireTime { get; set; }
    public string FileUrl { get; set; }
    public DateTime CreateTime { get; set; }
}