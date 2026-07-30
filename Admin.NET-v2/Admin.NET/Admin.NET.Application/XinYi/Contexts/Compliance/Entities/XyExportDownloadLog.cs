using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 科研数据导出包下载审计日志。
/// </summary>
[SugarTable("xy_export_download_log", "心忆轻训导出下载日志表")]
public class XyExportDownloadLog : EntityBaseId
{
    public long ExportJobId { get; set; }
    public long DownloadUserId { get; set; }
    public DateTime DownloadTime { get; set; } = DateTime.Now;

    [SugarColumn(ColumnDescription = "下载IP", Length = 64)]
    public string IpAddress { get; set; }
}
