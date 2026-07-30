using System.ComponentModel.DataAnnotations;

namespace Admin.NET.Application;

/// <summary>下载日志写入输入</summary>
public class XyLogDownloadInput
{
    [Required]
    public long ExportJobId { get; set; }
}