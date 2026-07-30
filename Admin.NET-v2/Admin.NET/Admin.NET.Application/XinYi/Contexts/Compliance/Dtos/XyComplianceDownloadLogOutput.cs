namespace Admin.NET.Application;

public class XyComplianceDownloadLogOutput
{
    public long Id { get; set; }
    public long ExportJobId { get; set; }
    public long DownloadUserId { get; set; }
    public DateTime DownloadTime { get; set; }
    public string IpAddress { get; set; }
}