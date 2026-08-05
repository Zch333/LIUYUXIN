using System.Security.Cryptography;
using System.Text;
using Furion.Schedule;
using Microsoft.Extensions.Logging;
using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 心忆轻训过期导出文件清理 Worker。
/// 仅清理私有目录中的物理文件，保留导出任务与下载审计记录用于合规追溯。
/// </summary>
[JobDetail("xy_export_cleanup_worker", Description = "心忆轻训过期导出清理", GroupName = "xinyi", Concurrent = false)]
[PeriodSeconds(600, TriggerId = "xy_export_cleanup_trigger", Description = "每10分钟清理过期导出文件")]
public class XyExportCleanupWorker : IJob
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<XyExportCleanupWorker> _logger;

    public XyExportCleanupWorker(IServiceScopeFactory scopeFactory, ILogger<XyExportCleanupWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public async Task ExecuteAsync(JobExecutingContext context, CancellationToken stoppingToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ISqlSugarClient>().CopyNew();

        var now = DateTime.Now;
        await RepairStaleDownloadLogs(db, now, stoppingToken);

        var jobs = await db.Queryable<XyExportJob>()
            .Where(u => u.Status == XyReviewStatusEnum.Completed)
            .Where(u => u.ExpireTime != null && u.ExpireTime < now)
            .Where(u => u.FileUrl != null && u.FileUrl != string.Empty)
            .Take(20)
            .ToListAsync();

        foreach (var job in jobs)
        {
            stoppingToken.ThrowIfCancellationRequested();
            await CleanOne(db, job);
        }
    }

    /// <summary>
    /// 回收在响应建立前或客户端异常断开后没有机会进入追踪流终结逻辑的 Started 记录。
    /// 只更新超过宽限期的记录，避免把正常长下载误判为中止。
    /// </summary>
    private async Task RepairStaleDownloadLogs(ISqlSugarClient db, DateTime now, CancellationToken stoppingToken)
    {
        stoppingToken.ThrowIfCancellationRequested();
        var staleBefore = now.AddMinutes(-30);
        var repaired = await db.Updateable<XyExportDownloadLog>()
            .SetColumns(u => new XyExportDownloadLog
            {
                Status = XyExportDownloadStatusEnum.Aborted,
                CompletedTime = now
            })
            .Where(u => u.Status == XyExportDownloadStatusEnum.Started
                && u.DownloadTime < staleBefore
                && u.CompletedTime == null)
            .ExecuteCommandAsync();

        if (repaired > 0)
            _logger.LogWarning("心忆导出下载审计修复了 {Count} 条超时 Started 记录", repaired);
    }

    private async Task CleanOne(ISqlSugarClient db, XyExportJob job)
    {
        try
        {
            var deleted = XyExportFileStore.DeleteIfExists(job.FileUrl);
            if (!deleted) return;

            // 物理文件已删：清空 FileUrl，避免客户端继续尝试下载幽灵路径
            job.FileUrl = null;
            await db.Updateable(job).UpdateColumns(u => u.FileUrl).ExecuteCommandAsync();

            await db.Insertable(new XyAuditEvent
            {
                ProjectId = job.ProjectId,
                Action = "ExportExpiredFileCleaned",
                Summary = $"过期导出文件已清理：ExportJobId={job.Id}, DatasetType={SafeAuditValue(job.DatasetType)}",
                EventTime = DateTime.Now
            }).ExecuteCommandAsync();
        }
        catch (Exception ex)
        {
            // 审计对外脱敏；完整堆栈进应用日志（与 ExportJobWorker 可观测性对齐，保留项 #21）
            var messageHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(ex.Message ?? string.Empty)))[..16]
                .ToLowerInvariant();
            _logger.LogError(ex,
                "心忆过期导出清理失败 JobId={JobId} ProjectId={ProjectId} MessageHash={MessageHash}",
                job.Id, job.ProjectId, messageHash);

            await db.Insertable(new XyAuditEvent
            {
                ProjectId = job.ProjectId,
                Action = "ExportExpiredFileCleanFailed",
                Summary = $"过期导出文件清理失败：ExportJobId={job.Id}, Exception={ex.GetType().Name}, MessageHash={messageHash}",
                EventTime = DateTime.Now
            }).ExecuteCommandAsync();
        }
    }

    private static string SafeAuditValue(string value)
    {
        var safe = new string((value ?? "dataset")
            .Where(u => char.IsLetterOrDigit(u) || u is '-' or '_' or ':')
            .Take(64)
            .ToArray());
        return string.IsNullOrWhiteSpace(safe) ? "dataset" : safe;
    }
}
