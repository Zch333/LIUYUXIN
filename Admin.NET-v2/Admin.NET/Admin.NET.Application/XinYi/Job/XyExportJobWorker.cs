using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Furion.Schedule;
using Microsoft.Extensions.Logging;
using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 心忆轻训导出任务后台 Worker（Sundial）。
/// 周期扫描"已通过待生成"的导出任务，生成脱敏数据包并置为已完成。
/// 复用 Admin.NET 既有 Sundial 调度，不引入新依赖。
/// </summary>
[JobDetail("xy_export_worker", Description = "心忆轻训导出生成", GroupName = "xinyi", Concurrent = false)]
[PeriodSeconds(30, TriggerId = "xy_export_trigger", Description = "每30秒轮询一次")]
public partial class XyExportJobWorker : IJob
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<XyExportJobWorker> _logger;

    /// <summary>执行租约时长（UTC 存储）。正常执行期间由心跳续租，崩溃残留按过期回收。</summary>
    private static readonly TimeSpan LeaseDuration = TimeSpan.FromMinutes(10);

    /// <summary>租约心跳间隔：远小于租约时长。
    /// 审阅报告 review P1：慢查询/GC 停顿可能超过租约，"超时&lt;租约故无须心跳"的假设不成立。</summary>
    private static readonly TimeSpan LeaseRenewInterval = TimeSpan.FromSeconds(60);

    /// <summary>单任务生成超时（P2-1 短期缓解：防止单个大任务无限占用 Worker）。</summary>
    private static readonly TimeSpan JobTimeout = TimeSpan.FromMinutes(5);

    /// <summary>最大尝试次数：达到后进入死信（Closed），不再无限重试（P1-6）。</summary>
    private const int MaxAttempts = 3;

    /// <summary>本 Worker 进程级实例标识：启动时生成，进程重启即失效。
    /// 审阅报告 review P1：机器名:PID 不是可靠的执行尝试标识（PID 复用/多实例同机）。</summary>
    private static readonly string CurrentInstanceId = Guid.NewGuid().ToString("N");

    /// <summary>单任务最大导出行数（防 OOM 上限；流式管线改造前的前置熔断），全数据集统一适用（P2-1）。</summary>
    private const int MaxExportRows = 500_000;

    /// <summary>单任务明文字节上限（P2-1 短期缓解：行数之外再卡字节数，防宽表撑爆内存）。</summary>
    private const int MaxExportPlainBytes = 256 * 1024 * 1024;

    public XyExportJobWorker(IServiceScopeFactory scopeFactory, ILogger<XyExportJobWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public async Task ExecuteAsync(JobExecutingContext context, CancellationToken stoppingToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ISqlSugarClient>().CopyNew();

        // 审阅报告 P1-6：领取条件 = Approved 新任务 OR (Processing 且租约已过期的崩溃残留任务)。
        // 审阅报告 review P1-时钟源：租约统一使用 UTC 存储与比较，
        // 消除多节点本地时区/墙钟偏差导致的提前抢占或延迟恢复。
        var nowUtc = DateTime.UtcNow;
        var jobs = await db.Queryable<XyExportJob>()
            .Where(u => u.Status == XyReviewStatusEnum.Approved ||
                (u.Status == XyReviewStatusEnum.Processing && u.LeaseUntil != null && u.LeaseUntil < nowUtc))
            .Take(5).ToListAsync(stoppingToken);

        foreach (var job in jobs)
        {
            stoppingToken.ThrowIfCancellationRequested();

            // 死信判定：租约过期且已达最大尝试次数 → Closed（永久失败），不再无限重试或永久卡死
            if (job.Status == XyReviewStatusEnum.Processing && job.AttemptCount >= MaxAttempts)
            {
                var deadLettered = await db.Updateable<XyExportJob>()
                    .SetColumns(u => u.Status == XyReviewStatusEnum.Closed)
                    .SetColumns(u => u.LeaseUntil == null)
                    .SetColumns(u => u.LastError == $"Exceeded max attempts ({MaxAttempts}), moved to dead letter.")
                    .Where(u => u.Id == job.Id && u.Status == XyReviewStatusEnum.Processing &&
                        u.LeaseUntil != null && u.LeaseUntil < nowUtc)
                    .ExecuteCommandAsync(stoppingToken) == 1;
                if (deadLettered)
                {
                    _logger.LogWarning("心忆导出任务 {JobId} 达到重试上限进入死信", job.Id);
                    await db.Insertable(XyAuditWriter.CreateEvent(
                        null,
                        "ExportDeadLetter",
                        job.SubjectParticipantId,
                        job.ProjectId,
                        $"导出任务 {job.Id} 数据集 {XyAuditWriter.SafeAuditValue(job.DatasetType)} 达到重试上限（{MaxAttempts}），进入死信")).ExecuteCommandAsync(stoppingToken);

                    // 租约过期死信时同步回写来源 DataRequest 为 Closed，消除 30s 轮询窗口
                    await SyncDataRequestTerminalStatusAsync(db, job, XyReviewStatusEnum.Closed, "DataRequestExportClosed", stoppingToken);
                }
                continue;
            }

            // 🛡️ 原子领取：旧状态条件 CAS（Approved 或租约过期的 Processing），只有受影响行数=1 的实例获得执行权。
            // 审阅报告 review P1：每次领取生成独立 AttemptId，WorkerId = 实例Id:尝试Id。
            // 完成/失败/续租回写都以该令牌为 CAS 条件——旧实例的迟到写永远无法命中新执行权。
            var attemptId = Guid.NewGuid();
            var workerToken = $"{CurrentInstanceId}:{attemptId:N}";
            var claimed = await db.Updateable<XyExportJob>()
                .SetColumns(u => u.Status == XyReviewStatusEnum.Processing)
                .SetColumns(u => u.WorkerId == workerToken)
                .SetColumns(u => u.LeaseUntil == DateTime.UtcNow.Add(LeaseDuration))
                .SetColumns(u => u.AttemptCount == u.AttemptCount + 1)
                .SetColumns(u => u.LastError == null)
                .Where(u => u.Id == job.Id &&
                    (u.Status == XyReviewStatusEnum.Approved ||
                     (u.Status == XyReviewStatusEnum.Processing && u.LeaseUntil != null && u.LeaseUntil < nowUtc)))
                .ExecuteCommandAsync(stoppingToken) == 1;
            if (!claimed) continue; // 已被其他实例领取

            string? generatedFileUrl = null;
            CancellationTokenSource? leaseRenewCts = null;
            Task? leaseRenewTask = null;
            try
            {
                // 单任务执行超时（P2-1 短期缓解）：取消令牌已贯穿 SQL 查询/CSV 写入/文件处理全链路。
                using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
                timeoutCts.CancelAfter(JobTimeout);

                // 租约心跳（review P1）：慢查询/GC 停顿可能超过租约，周期续租并在失去执行权时立即中止执行链。
                leaseRenewCts = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
                leaseRenewTask = RunLeaseRenewalLoopAsync(job.Id, workerToken, timeoutCts, leaseRenewCts.Token);

                // 审阅报告 review P2：生成前强制执行用途不变量——
                // 实体属性可被赋值，"不可变"不能只靠约定；矛盾组合的任务直接走失败处理（Fail Fast）。
                XyExportPurposeGuard.ValidateInvariant(job.Purpose, job.Origin, job.DataRequestId, job.SubjectParticipantId, job.DatasetType);

                generatedFileUrl = await GenerateExportFile(db, job, attemptId, timeoutCts.Token);

                // 生成结束即停心跳，避免续租与完成态 CAS 竞态
                await StopLeaseRenewalAsync(leaseRenewCts, leaseRenewTask);
                leaseRenewCts = null; leaseRenewTask = null;

                // 审阅报告 review P1-审计原子性：完成态 CAS 与 ExportGenerated 审计在同一数据库事务提交。
                // 不允许出现"任务已完成、文件可下载，但权威审计链缺失 ExportGenerated"的中间态；
                // 任一步失败整体回滚，走外层失败处理（删文件 + 重排/死信）。
                await db.Ado.BeginTranAsync();
                try
                {
                    // CAS 完成态：仅当仍由本实例持有（Processing + WorkerId 令牌匹配）才允许置完成，防迟到写覆盖
                    var completed = await db.Updateable<XyExportJob>()
                        .SetColumns(u => new XyExportJob
                        {
                            Status = XyReviewStatusEnum.Completed,
                            ExpireTime = DateTime.Now.AddMinutes(10), // 合规下载链接仅短时有效
                            FileUrl = generatedFileUrl,
                            LeaseUntil = null
                        })
                        .Where(u => u.Id == job.Id && u.Status == XyReviewStatusEnum.Processing && u.WorkerId == workerToken)
                        .ExecuteCommandAsync(stoppingToken) == 1;

                    if (!completed)
                    {
                        await db.Ado.RollbackTranAsync();
                        DeleteGeneratedFileIfPresent(generatedFileUrl, job.Id);
                        _logger.LogWarning("心忆导出任务 {JobId} 完成态更新未生效（执行权已变更），已清理本次生成文件并跳过审计", job.Id);
                        continue;
                    }

                    await db.Insertable(XyAuditWriter.CreateEvent(
                        null,
                        "ExportGenerated",
                        job.SubjectParticipantId,
                        job.ProjectId,
                        $"导出任务 {job.Id} 数据集 {XyAuditWriter.SafeAuditValue(job.DatasetType)} 生成完成")).ExecuteCommandAsync(stoppingToken);

                    // 个人数据导出任务完成时即刻同事务 CAS 回写来源 DataRequest，消除 30s 轮询同步延迟
                    await SyncDataRequestTerminalStatusAsync(db, job, XyReviewStatusEnum.Completed, "DataRequestExportCompleted", stoppingToken);

                    await db.Ado.CommitTranAsync();
                }
                catch
                {
                    await db.Ado.RollbackTranAsync();
                    throw;
                }
            }
            catch (Exception ex)
            {
                await StopLeaseRenewalAsync(leaseRenewCts, leaseRenewTask);
                DeleteGeneratedFileIfPresent(generatedFileUrl, job.Id);

                // 单个任务失败不阻断整批：审计对外脱敏，完整异常进应用日志供运维排障。
                var messageHash = HashDiagnosticMessage(ex.Message);
                var redactedMessage = RedactExceptionMessage(ex.Message);
                _logger.LogError(ex,
                    "心忆导出任务失败 JobId={JobId} ProjectId={ProjectId} DatasetType={DatasetType} MessageHash={MessageHash}",
                    job.Id, job.ProjectId, job.DatasetType, messageHash);

                // 未达重试上限 → 回 Approved 重新排队（下次扫描按租约重新领取）；
                // 达到上限 → 死信 Closed。均 CAS 守卫执行权，避免覆盖其他实例状态。
                var requeue = job.AttemptCount + 1 < MaxAttempts;
                await db.Updateable<XyExportJob>()
                    .SetColumns(u => new XyExportJob
                    {
                        Status = requeue ? XyReviewStatusEnum.Approved : XyReviewStatusEnum.Closed,
                        FileUrl = null,
                        LeaseUntil = null,
                        LastError = $"{ex.GetType().Name}: {redactedMessage}"
                    })
                    .Where(u => u.Id == job.Id && u.Status == XyReviewStatusEnum.Processing && u.WorkerId == workerToken)
                    .ExecuteCommandAsync();
                await db.Insertable(XyAuditWriter.CreateEvent(
                    null,
                    requeue ? "ExportRetryScheduled" : "ExportFailed",
                    job.SubjectParticipantId,
                    job.ProjectId,
                    $"导出任务 {job.Id} 数据集 {XyAuditWriter.SafeAuditValue(job.DatasetType)} 生成失败（第 {job.AttemptCount + 1} 次，{(requeue ? "将重试" : "进入死信")}）：{ex.GetType().Name}; Detail={redactedMessage}; MessageHash={messageHash}")).ExecuteCommandAsync();

                // 个人数据导出任务进入死信（Closed）时同步回写来源 DataRequest，避免学生端长期停留在 Processing
                if (!requeue)
                {
                    await SyncDataRequestTerminalStatusAsync(db, job, XyReviewStatusEnum.Closed, "DataRequestExportClosed", CancellationToken.None);
                }
                continue;
            }
        }
    }

    /// <summary>
    /// 租约心跳（review P1）：独立数据库连接周期续租（WorkerId 令牌匹配才生效）。
    /// 续租失败说明执行权已被其他实例接管，立即取消执行链，避免双 Worker 并行产出同一导出。
    /// </summary>
    private async Task RunLeaseRenewalLoopAsync(long jobId, string workerToken, CancellationTokenSource executionCts, CancellationToken stoppingToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var leaseDb = scope.ServiceProvider.GetRequiredService<ISqlSugarClient>().CopyNew();
        using var timer = new PeriodicTimer(LeaseRenewInterval);
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                var renewed = await leaseDb.Updateable<XyExportJob>()
                    .SetColumns(u => u.LeaseUntil == DateTime.UtcNow.Add(LeaseDuration))
                    .Where(u => u.Id == jobId && u.Status == XyReviewStatusEnum.Processing && u.WorkerId == workerToken)
                    .ExecuteCommandAsync(stoppingToken) == 1;
                if (!renewed)
                {
                    _logger.LogWarning("心忆导出任务 {JobId} 租约续期失败（执行权已变更），中止本次执行", jobId);
                    await executionCts.CancelAsync();
                    return;
                }
            }
        }
        catch (OperationCanceledException)
        {
            // 执行链正常结束时心跳被取消
        }
    }

    /// <summary>停止租约心跳并等待其退出。</summary>
    private static async Task StopLeaseRenewalAsync(CancellationTokenSource? renewCts, Task? renewTask)
    {
        if (renewCts == null) return;
        await renewCts.CancelAsync();
        if (renewTask != null)
        {
            try
            {
                await renewTask;
            }
            catch (OperationCanceledException)
            {
            }
        }
        renewCts.Dispose();
    }

    private void DeleteGeneratedFileIfPresent(string? fileUrl, long jobId)
    {
        if (string.IsNullOrWhiteSpace(fileUrl)) return;

        try
        {
            XyExportFileStore.DeleteIfExists(fileUrl);
        }
        catch (Exception cleanupException)
        {
            _logger.LogWarning(cleanupException, "心忆导出任务 {JobId} 孤儿文件清理失败 FileUrl={FileUrl}", jobId, fileUrl);
        }
    }

    /// <summary>
    /// 个人数据导出任务到达终态（Completed / Closed）时，原子 CAS 回写关联的 XyDataRequest 状态并写入审计事件。
    /// </summary>
    private static async Task SyncDataRequestTerminalStatusAsync(
        ISqlSugarClient db,
        XyExportJob job,
        XyReviewStatusEnum targetStatus,
        string auditAction,
        CancellationToken cancellationToken)
    {
        if (job.Origin != XyExportOrigin.DataRequest
            || job.Purpose != XyExportPurpose.SubjectAccessRequest
            || !job.DataRequestId.HasValue)
            return;

        var synced = await db.Updateable<XyDataRequest>()
            .SetColumns(u => new XyDataRequest { Status = targetStatus })
            .Where(u => u.Id == job.DataRequestId.Value
                && u.RequestType == XyDataRequestTypeEnum.Export
                && u.Status == XyReviewStatusEnum.Processing)
            .ExecuteCommandAsync(cancellationToken);

        if (synced == 1)
        {
            await db.Insertable(XyAuditWriter.CreateEvent(
                null,
                auditAction,
                job.SubjectParticipantId,
                job.ProjectId,
                $"个人数据导出申请终态同步：DataRequestId={job.DataRequestId.Value}, ExportJobId={job.Id}, Status={targetStatus}")).ExecuteCommandAsync(cancellationToken);
        }
    }
}
