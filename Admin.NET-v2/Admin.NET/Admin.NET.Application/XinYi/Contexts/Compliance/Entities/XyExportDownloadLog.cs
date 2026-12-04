using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 科研数据导出包下载审计日志。
/// </summary>
[SugarTable("xy_export_download_log", "心忆轻训导出下载日志表")]
[SugarIndex("idx_xy_export_dl_job", nameof(ExportJobId), OrderByType.Asc)]
public class XyExportDownloadLog : EntityBaseId
{
    public long ExportJobId { get; set; }
    public long DownloadUserId { get; set; }
    public DateTime DownloadTime { get; set; } = DateTime.Now;

    [SugarColumn(ColumnDescription = "下载IP", Length = 64)]
    public string IpAddress { get; set; }

    /// <summary>
    /// 下载终态（审阅报告 P0-2）：Started 仅代表验签通过、下载开始；
    /// 终态 Completed/Aborted 由下载追踪流在流关闭时回写。
    /// </summary>
    [SugarColumn(ColumnDescription = "下载终态", DefaultValue = "0")]
    public XyExportDownloadStatusEnum Status { get; set; } = XyExportDownloadStatusEnum.Started;

    /// <summary>下载流传输终结时间（Completed/Aborted 回写时刻）。</summary>
    [SugarColumn(ColumnDescription = "终结时间", IsNullable = true)]
    public DateTime? CompletedTime { get; set; }

    /// <summary>实际下发字节数（Completed 时应等于明文文件长度）。</summary>
    [SugarColumn(ColumnDescription = "已传输字节数", DefaultValue = "0")]
    public long TransferredBytes { get; set; }
}
