namespace Admin.NET.Application;

public class XyComplianceDownloadLogOutput
{
    public long Id { get; set; }
    public long ExportJobId { get; set; }
    public long DownloadUserId { get; set; }
    public DateTime DownloadTime { get; set; }
    public string IpAddress { get; set; }

    /// <summary>下载终态：Started/Completed/Aborted（P0-2）</summary>
    public XyExportDownloadStatusEnum Status { get; set; }

    /// <summary>流传输终结时间</summary>
    public DateTime? CompletedTime { get; set; }

    /// <summary>实际下发字节数</summary>
    public long TransferredBytes { get; set; }
}