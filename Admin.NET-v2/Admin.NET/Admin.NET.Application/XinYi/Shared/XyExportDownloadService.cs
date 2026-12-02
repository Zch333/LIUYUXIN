using Furion.DependencyInjection;
using Furion.FriendlyException;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Admin.NET.Application;

/// <summary>
/// 心忆轻训导出文件受控下载权威服务（Single Source of Truth / Deep Module）。
/// 统一封装合规端与科研端的导出下载前置断言、XYENC3/XYENC2 验签流式解密、
/// 下载追踪日志（Started → Completed/Aborted 终态回写）与前置失败补偿清理。
/// </summary>
public class XyExportDownloadService : ITransient
{
    private readonly SqlSugarRepository<XyExportDownloadLog> _downloadLogRep;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<XyExportDownloadService> _logger;

    public XyExportDownloadService(
        SqlSugarRepository<XyExportDownloadLog> downloadLogRep,
        IServiceScopeFactory scopeFactory,
        ILogger<XyExportDownloadService> logger)
    {
        _downloadLogRep = downloadLogRep;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    /// <summary>
    /// 执行受控流式下载：校验状态与有效期 → 验签打开解密流 → 写入 Started 下载日志与业务审计 →
    /// 移交 <see cref="XyExportDownloadTrackingStream"/> 包装的 <see cref="FileStreamResult"/>；
    /// 移交前任意步骤失败均保证释放流句柄并将 Started 回写为 Aborted。
    /// </summary>
    public async Task<FileResult> ExecuteDownloadAsync(
        XyExportJob exportJob,
        long downloadUserId,
        string ipAddress,
        string channelLabel,
        CancellationToken cancellationToken,
        Func<Task> writeAuditAsync)
    {
        AssertExportDownloadable(exportJob);

        XyExportDownloadStream? download = null;
        XyExportDownloadLog? downloadLog = null;
        var ownershipTransferred = false;
        try
        {
            download = await ReadExportForDownload(exportJob, cancellationToken);

            // 审阅报告 P0-2：验签通过只记 Started；终态 Completed/Aborted 由下载追踪流
            // 在流传输结束（读到 EOF / 中途关闭）时回写，客户端无法伪造"下载完成"。
            downloadLog = await _downloadLogRep.AsInsertable(new XyExportDownloadLog
            {
                ExportJobId = exportJob.Id,
                DownloadUserId = downloadUserId,
                DownloadTime = DateTime.Now,
                IpAddress = ipAddress,
                Status = XyExportDownloadStatusEnum.Started
            }).ExecuteReturnEntityAsync();

            await writeAuditAsync();

            // 流式响应：XYENC3 分块边解密边下发，避免全量明文驻留内存（P1-OOM）
            var trackedContent = new XyExportDownloadTrackingStream(download.Content, downloadLog.Id, _scopeFactory, _logger);
            var result = new FileStreamResult(trackedContent, download.ContentType) { FileDownloadName = download.FileName };
            ownershipTransferred = true;
            return result;
        }
        catch
        {
            // 在 ASP.NET 接管流之前发生异常时，必须由当前方法释放解密流并终结 Started。
            if (!ownershipTransferred)
            {
                if (download is not null) await DisposeDownloadContentAsync(download, channelLabel);
                if (downloadLog is not null) await AbortDownloadLogAsync(downloadLog.Id, channelLabel);
            }

            throw;
        }
    }

    /// <summary>
    /// 下载前置校验（不变量）：导出必须处于 Completed 且文件就位且未过期才可下载。
    /// </summary>
    private static void AssertExportDownloadable(XyExportJob exportJob)
    {
        if (exportJob.Status != XyReviewStatusEnum.Completed || string.IsNullOrWhiteSpace(exportJob.FileUrl))
            throw Oops.Oh("导出任务尚未生成完成，不能下载");
        if (exportJob.ExpireTime.HasValue && exportJob.ExpireTime.Value < DateTime.Now)
            throw Oops.Oh("导出文件已过期，请重新申请");
    }

    private static async Task<XyExportDownloadStream> ReadExportForDownload(XyExportJob exportJob, CancellationToken cancellationToken)
    {
        try
        {
            // XYENC3/XYENC2 必须用写入时的同一 AAD 验签；XYENC1 遗留文件由解密层忽略 AAD。
            return await XyExportFileStore.OpenVerifiedDownloadAsync(
                exportJob.FileUrl, cancellationToken, XyExportJobWorker.BuildAssociatedData(exportJob));
        }
        catch (FileNotFoundException)
        {
            throw Oops.Oh("导出文件不存在或已清理，请重新申请");
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception)
        {
            throw Oops.Oh("导出文件不可读取，请联系管理员复核");
        }
    }

    private async Task DisposeDownloadContentAsync(XyExportDownloadStream download, string channelLabel)
    {
        try
        {
            await download.Content.DisposeAsync();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "心忆{ChannelLabel}导出下载前置失败，解密流释放失败", channelLabel);
        }
    }

    private async Task AbortDownloadLogAsync(long logId, string channelLabel)
    {
        try
        {
            await _downloadLogRep.AsUpdateable()
                .SetColumns(u => new XyExportDownloadLog
                {
                    Status = XyExportDownloadStatusEnum.Aborted,
                    CompletedTime = DateTime.Now
                })
                .Where(u => u.Id == logId && u.Status == XyExportDownloadStatusEnum.Started)
                .ExecuteCommandAsync();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "心忆{ChannelLabel}导出下载 Started 终结失败 LogId={LogId}", channelLabel, logId);
        }
    }
}
