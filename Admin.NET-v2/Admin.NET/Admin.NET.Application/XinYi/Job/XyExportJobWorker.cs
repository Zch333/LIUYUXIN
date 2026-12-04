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
public class XyExportJobWorker : IJob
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
                    await db.Insertable(new XyAuditEvent
                    {
                        ProjectId = job.ProjectId,
                        Action = "ExportDeadLetter",
                        Summary = $"导出任务 {job.Id} 数据集 {XyAuditWriter.SafeAuditValue(job.DatasetType)} 达到重试上限（{MaxAttempts}），进入死信",
                        EventTime = DateTime.Now
                    }).ExecuteCommandAsync(stoppingToken);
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
                    if (job.Origin == XyExportOrigin.DataRequest
                        && job.Purpose == XyExportPurpose.SubjectAccessRequest
                        && job.DataRequestId.HasValue)
                    {
                        var synced = await db.Updateable<XyDataRequest>()
                            .SetColumns(u => new XyDataRequest { Status = XyReviewStatusEnum.Completed })
                            .Where(u => u.Id == job.DataRequestId.Value
                                && u.RequestType == XyDataRequestTypeEnum.Export
                                && u.Status == XyReviewStatusEnum.Processing)
                            .ExecuteCommandAsync(stoppingToken);
                        if (synced == 1)
                        {
                            await db.Insertable(XyAuditWriter.CreateEvent(
                                null,
                                "DataRequestExportCompleted",
                                job.SubjectParticipantId,
                                job.ProjectId,
                                $"个人数据导出申请终态同步：DataRequestId={job.DataRequestId.Value}, ExportJobId={job.Id}, Status={XyReviewStatusEnum.Completed}")).ExecuteCommandAsync(stoppingToken);
                        }
                    }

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
                if (!requeue
                    && job.Origin == XyExportOrigin.DataRequest
                    && job.Purpose == XyExportPurpose.SubjectAccessRequest
                    && job.DataRequestId.HasValue)
                {
                    var closed = await db.Updateable<XyDataRequest>()
                        .SetColumns(u => new XyDataRequest { Status = XyReviewStatusEnum.Closed })
                        .Where(u => u.Id == job.DataRequestId.Value
                            && u.RequestType == XyDataRequestTypeEnum.Export
                            && u.Status == XyReviewStatusEnum.Processing)
                        .ExecuteCommandAsync();
                    if (closed == 1)
                    {
                        await db.Insertable(XyAuditWriter.CreateEvent(
                            null,
                            "DataRequestExportClosed",
                            job.SubjectParticipantId,
                            job.ProjectId,
                            $"个人数据导出申请终态同步：DataRequestId={job.DataRequestId.Value}, ExportJobId={job.Id}, Status={XyReviewStatusEnum.Closed}")).ExecuteCommandAsync();
                    }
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
    /// 应用层 shell：读取项目数据、流式生成本地受控文件，并返回前端可下载地址。
    /// 审阅报告 review P1-OOM：明文 CSV 与密文都不再全量驻留内存，
    /// 字节上限在写入过程中实时熔断（而不是构建完完整字符串后才检查）。
    /// </summary>
    private static async Task<string> GenerateExportFile(ISqlSugarClient db, XyExportJob job, Guid attemptId, CancellationToken stoppingToken)
    {
        // 子密钥派生：伪匿名 / 水印与文件加密密钥在密码学上分离（HKDF）
        var pseudonymKey = XyExportFileStore.ResolvePseudonymKey();
        var watermarkKey = XyExportFileStore.ResolveWatermarkKey();
        var activeKey = XyExportKeyRing.ResolveActiveKey();

        var relativeDirectory = job.ProjectId.ToString(CultureInfo.InvariantCulture);
        // 审阅报告 review-2 P1-文件竞争：文件名携带不可预测且唯一的 AttemptId，
        // 两个执行实例不可能写出同一路径；孤儿文件清理也只可能删到本次 Attempt 的产物。
        var fileName = $"xy_export_{job.Id}_{SafeFilePart(job.DatasetType)}_{DateTime.Now:yyyyMMddHHmmss}_{attemptId:N}.csv";

        // 大体量 Trial 明细采用键集游标流式直写加密管道，堆内存恒定 O(1)
        var normalizedDatasetType = (job.DatasetType ?? string.Empty).Trim().ToLowerInvariant();
        if (normalizedDatasetType is "trainingtrialdetails" or "triallongtable" or "trials")
        {
            return await XyExportFileStore.WriteExportV3Async(
                relativeDirectory,
                fileName,
                activeKey,
                (plainOutput, ct) => WriteTrialDatasetCsvStreamingAsync(db, plainOutput, job, pseudonymKey, watermarkKey, ct),
                stoppingToken,
                BuildAssociatedData(job));
        }

        var rows = await BuildDatasetRows(db, job, pseudonymKey, stoppingToken);
        return await XyExportFileStore.WriteExportV3Async(
            relativeDirectory,
            fileName,
            activeKey,
            (plainOutput, ct) => WriteDatasetCsvAsync(plainOutput, rows, job, watermarkKey, ct),
            stoppingToken,
            BuildAssociatedData(job));
    }

    /// <summary>
    /// 流式写入 CSV 明文到加密管道：逐行编码写入，累计字节数实时熔断（P1-OOM），全程可取消。
    /// 审阅报告 review P0：明文仅经过有界内存管道直接流入分块加密器，全程不落盘，
    /// 杜绝明文临时文件残留/被备份/被其他进程读取的窗口。
    /// 水印 HMAC 用 IncrementalHash 随写入增量计算——与 XyPseudonym.ComputeWatermark
    /// 对同一 UTF-8 字节序列的 HMAC-SHA256 语义一致（BOM 不参与签名）。
    /// </summary>

    /// <summary>
    /// 键集游标（Keyset Pagination）流式导出 Trial 明细直写加密管道：
    /// 每批仅加载 2,000 行并实时编码写入 AES-GCM 管道与 IncrementalHash 水印器，彻底消除大项目 OOM 风险。
    /// </summary>
    private static async Task WriteTrialDatasetCsvStreamingAsync(
        ISqlSugarClient db, Stream plainOutput, XyExportJob job, byte[] pseudonymKey, byte[] watermarkKey, CancellationToken cancellationToken)
    {
        var totalCount = await db.Queryable<XyTrainingTrial>()
            .LeftJoin<XyTrainingSession>((t, s) => t.SessionId == s.Id)
            .Where((t, s) => s.ProjectId == job.ProjectId)
            .CountAsync(cancellationToken);
        if (totalCount > MaxExportRows)
            throw new InvalidOperationException($"Trial export row count {totalCount} exceeds the per-job limit {MaxExportRows}. Split the export by time range.");

        var encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
        var plainBytes = 0L;
        using var hmac = IncrementalHash.CreateHMAC(HashAlgorithmName.SHA256, watermarkKey);
        await plainOutput.WriteAsync(XyExportFileStore.CsvBom, cancellationToken);

        async Task WriteLineAsync(string line, bool signed)
        {
            var bytes = encoding.GetBytes(line);
            if (signed) hmac.AppendData(bytes);
            plainBytes += bytes.Length;
            if (plainBytes > MaxExportPlainBytes)
                throw new InvalidOperationException(
                    $"Export plain payload exceeds the per-job limit {MaxExportPlainBytes} bytes. Split the export by time range.");
            await plainOutput.WriteAsync(bytes, cancellationToken);
        }

        if (totalCount == 0)
        {
            await WriteLineAsync("Empty\r\n", signed: true);
        }
        else
        {
            const int batchSize = 2000;
            var lastId = 0L;
            List<string>? headers = null;

            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var batch = await db.Queryable<XyTrainingTrial>()
                    .LeftJoin<XyTrainingSession>((t, s) => t.SessionId == s.Id)
                    .LeftJoin<XyParticipant>((t, s, p) => t.ParticipantId == p.Id)
                    .Where((t, s, p) => s.ProjectId == job.ProjectId && t.Id > lastId)
                    .OrderBy((t, s, p) => t.Id)
                    .Select((t, s, p) => new
                    {
                        t.Id, t.SessionId, t.ParticipantId, p.ParticipantNo, t.TaskId, t.TrialIndex,
                        t.TrialType, t.StimulusId, t.DifficultyLevel, t.StimulusType,
                        t.ScheduledShowTime, t.ActualShowTime, t.TimingErrorMs, t.ResponseTime,
                        t.ReactionTimeMs, t.IsCorrect, t.IsTimeout, t.IsFocusLost,
                        t.IsVisibilityHidden, t.IsFullscreenExit, t.IsLongFrame,
                        t.IsValidTrial, t.InvalidReason
                    })
                    .Take(batchSize)
                    .ToListAsync(cancellationToken);

                if (batch.Count == 0) break;
                lastId = batch[^1].Id;

                var rawBatchRows = batch.Select(u => Row(
                    ("TrialKey", XyPseudonym.Compute(pseudonymKey, "trial", job.ProjectId, u.Id)),
                    ("SessionKey", XyPseudonym.Compute(pseudonymKey, "session", job.ProjectId, u.SessionId)),
                    ("SubjectKey", XyPseudonym.Compute(pseudonymKey, "participant", job.ProjectId, u.ParticipantId)),
                    ("ParticipantNo", u.ParticipantNo),
                    ("TaskId", u.TaskId),
                    ("TrialIndex", u.TrialIndex),
                    ("TrialType", u.TrialType),
                    ("StimulusId", u.StimulusId),
                    ("DifficultyLevel", u.DifficultyLevel),
                    ("StimulusType", u.StimulusType),
                    ("ScheduledShowTime", u.ScheduledShowTime),
                    ("ActualShowTime", u.ActualShowTime),
                    ("TimingErrorMs", u.TimingErrorMs),
                    ("ResponseTime", u.ResponseTime),
                    ("ReactionTimeMs", u.ReactionTimeMs),
                    ("IsCorrect", u.IsCorrect),
                    ("IsTimeout", u.IsTimeout),
                    ("IsFocusLost", u.IsFocusLost),
                    ("IsVisibilityHidden", u.IsVisibilityHidden),
                    ("IsFullscreenExit", u.IsFullscreenExit),
                    ("IsLongFrame", u.IsLongFrame),
                    ("IsValidTrial", u.IsValidTrial),
                    ("InvalidReason", u.InvalidReason)
                )).ToList();

                var sanitizedBatch = XyExportFieldPolicy.ApplyPolicy(
                    rawBatchRows, XyExportFieldPolicy.Trials, XyExportPurpose.ResearchDeidentified);

                foreach (var row in sanitizedBatch)
                {
                    if (headers is null)
                    {
                        headers = row.Keys.ToList();
                        await WriteLineAsync(string.Join(",", headers.Select(XyCsvSanitizer.Escape)) + "\r\n", signed: true);
                    }

                    await WriteLineAsync(string.Join(",", headers.Select(header =>
                        XyCsvSanitizer.Escape(row.TryGetValue(header, out var value) ? FormatCell(value) : string.Empty))) + "\r\n", signed: true);
                }

                if (batch.Count < batchSize) break;
            }
        }

        var watermarkHash = Convert.ToHexString(hmac.GetHashAndReset()).ToLowerInvariant();
        foreach (var line in BuildWatermarkLines(job, watermarkHash))
            await WriteLineAsync(line, signed: false);

        await plainOutput.FlushAsync(cancellationToken);
    }

    private static async Task WriteDatasetCsvAsync(
        Stream plainOutput, List<Dictionary<string, object>> rows, XyExportJob job, byte[] watermarkKey, CancellationToken cancellationToken)
    {
        var encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
        var plainBytes = 0L;
        using var hmac = IncrementalHash.CreateHMAC(HashAlgorithmName.SHA256, watermarkKey);

        await plainOutput.WriteAsync(XyExportFileStore.CsvBom, cancellationToken);

        async Task WriteLineAsync(string line, bool signed)
        {
            var bytes = encoding.GetBytes(line);
            if (signed) hmac.AppendData(bytes);
            plainBytes += bytes.Length;
            if (plainBytes > MaxExportPlainBytes)
                throw new InvalidOperationException(
                    $"Export plain payload exceeds the per-job limit {MaxExportPlainBytes} bytes. Split the export by time range.");
            await plainOutput.WriteAsync(bytes, cancellationToken);
        }

        if (rows.Count == 0)
        {
            await WriteLineAsync("Empty\r\n", signed: true);
        }
        else
        {
            var headers = rows.SelectMany(u => u.Keys).Distinct().ToList();
            await WriteLineAsync(string.Join(",", headers.Select(XyCsvSanitizer.Escape)) + "\r\n", signed: true);

            var rowIndex = 0;
            foreach (var row in rows)
            {
                // CPU 密集阶段也要响应取消：周期性检查取消令牌（review P1-不可取消执行）
                if (rowIndex++ % 2000 == 0) cancellationToken.ThrowIfCancellationRequested();
                await WriteLineAsync(string.Join(",", headers.Select(header =>
                    XyCsvSanitizer.Escape(row.TryGetValue(header, out var value) ? FormatCell(value) : string.Empty))) + "\r\n", signed: true);
            }
        }

        // 签名对象为 CSV 正文；水印行本身不参与 HMAC
        var watermarkHash = Convert.ToHexString(hmac.GetHashAndReset()).ToLowerInvariant();
        foreach (var line in BuildWatermarkLines(job, watermarkHash))
            await WriteLineAsync(line, signed: false);

        await plainOutput.FlushAsync(cancellationToken);
    }

    /// <summary>
    /// AES-GCM 认证关联数据：绑定导出任务上下文，防文件被替换或跨任务挪用。
    /// 下载端必须用同一任务记录重建相同字节序列才能验签通过。
    /// </summary>
    public static byte[] BuildAssociatedData(XyExportJob job)
        => Encoding.UTF8.GetBytes($"ExportJobId={job.Id};ProjectId={job.ProjectId};DatasetType={job.DatasetType}");

    /// <summary>
    /// 函数式核心边界：按数据集类型构造不可变行集合。
    /// 审阅报告 P1-1：字段去标识化策略由 XyExportFieldPolicy 统一裁决——
    /// 科研导出（ResearchDeidentified）删除/泛化可关联标识；
    /// 个人数据访问导出（SubjectAccessRequest）保持主体本人完整数据。
    /// </summary>
    private static async Task<List<Dictionary<string, object>>> BuildDatasetRows(ISqlSugarClient db, XyExportJob job, byte[] pseudonymKey, CancellationToken cancellationToken)
    {
        var datasetType = (job.DatasetType ?? string.Empty).Trim().ToLowerInvariant();
        // 审阅报告 review-2 P0-1：用途以数据库不可变 Purpose 字段为准，字符串前缀仅作存量兼容回退
        var purpose = XyExportPurposeGuard.ResolveEffectivePurpose(job.Purpose, job.DatasetType);

        if (purpose == XyExportPurpose.SubjectAccessRequest)
        {
            // 数据主体 Id 取自不可变字段；存量任务回退解析 DatasetType 前缀
            var subjectParticipantId = job.SubjectParticipantId
                ?? (TryParsePersonalDataParticipantId(datasetType, out var legacyParticipantId)
                    ? legacyParticipantId
                    : throw new InvalidOperationException("Subject access export job is missing subject participant id."));
            return await BuildPersonalDataRows(db, job.ProjectId, subjectParticipantId, cancellationToken);
        }

        if (datasetType is "participantinfo" or "participants")
            return XyExportFieldPolicy.ApplyPolicy(
                await BuildParticipantRows(db, job.ProjectId, pseudonymKey, cancellationToken), XyExportFieldPolicy.Participants, purpose);

        if (datasetType is "trainingsession" or "sessionsummary")
            return XyExportFieldPolicy.ApplyPolicy(
                await BuildTrainingSessionRows(db, job.ProjectId, pseudonymKey, cancellationToken), XyExportFieldPolicy.Sessions, purpose);

        if (datasetType is "trainingtrialdetails" or "triallongtable")
            return XyExportFieldPolicy.ApplyPolicy(
                await BuildTrialRows(db, job.ProjectId, pseudonymKey, cancellationToken), XyExportFieldPolicy.Trials, purpose);

        if (datasetType is "scaleresponse" or "scaleresponses" or "scalelongtable")
            return XyExportFieldPolicy.ApplyPolicy(
                await BuildScaleResponseRows(db, job.ProjectId, pseudonymKey, cancellationToken), XyExportFieldPolicy.ScaleResponses, purpose);

        if (datasetType is "integrity" or "dataintegrity")
            return await BuildIntegrityRows(db, job.ProjectId, cancellationToken);

        throw new InvalidOperationException($"Unsupported XinYi export dataset type: {job.DatasetType}");
    }

    private static bool TryParsePersonalDataParticipantId(string datasetType, out long participantId)
    {
        participantId = 0;
        const string prefix = "personaldata:";
        return datasetType.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) &&
            long.TryParse(datasetType[prefix.Length..], NumberStyles.Integer, CultureInfo.InvariantCulture, out participantId) &&
            participantId > 0;
    }

    private static async Task<List<Dictionary<string, object>>> BuildParticipantRows(ISqlSugarClient db, long projectId, byte[] pseudonymKey, CancellationToken cancellationToken)
    {
        // 🛡️ 防 OOM：先计数再加载，超过上限 Fail Fast（P2-1：全数据集统一行数熔断）
        var totalCount = await db.Queryable<XyParticipant>().Where(u => u.ProjectId == projectId).CountAsync(cancellationToken);
        if (totalCount > MaxExportRows)
            throw new InvalidOperationException($"Participant export row count {totalCount} exceeds the per-job limit {MaxExportRows}. Split the export by time range.");

        var rows = await db.Queryable<XyParticipant>()
            .Where(u => u.ProjectId == projectId)
            .OrderBy(u => u.ParticipantNo)
            .Select(u => new
            {
                u.Id,
                u.ParticipantNo,
                u.ProjectId,
                u.SchoolId,
                u.ClassId,
                u.GradeName,
                u.Gender,
                u.AgeRange,
                u.IsMinor,
                u.ConsentStatus,
                u.GuardianConsentStatus,
                u.RctGroupId,
                u.RiskLevel,
                u.Status
            })
            .ToListAsync(cancellationToken);

        return rows.Select(u => Row(
            ("SubjectKey", XyPseudonym.Compute(pseudonymKey, "participant", projectId, u.Id)),
            ("ParticipantNo", u.ParticipantNo),
            ("ProjectId", u.ProjectId),
            ("SchoolId", u.SchoolId),
            ("ClassId", u.ClassId),
            ("GradeName", u.GradeName),
            ("Gender", u.Gender),
            ("AgeRange", u.AgeRange),
            ("IsMinor", u.IsMinor),
            ("ConsentStatus", u.ConsentStatus),
            ("GuardianConsentStatus", u.GuardianConsentStatus),
            ("RctGroupId", u.RctGroupId),
            ("RiskLevel", u.RiskLevel),
            ("Status", u.Status))).ToList();
    }

    private static async Task<List<Dictionary<string, object>>> BuildTrainingSessionRows(ISqlSugarClient db, long projectId, byte[] pseudonymKey, CancellationToken cancellationToken)
    {
        // 🛡️ 防 OOM：先计数再加载，超过上限 Fail Fast（P2-1：全数据集统一行数熔断）
        var totalCount = await db.Queryable<XyTrainingSession>().Where(u => u.ProjectId == projectId).CountAsync(cancellationToken);
        if (totalCount > MaxExportRows)
            throw new InvalidOperationException($"Session export row count {totalCount} exceeds the per-job limit {MaxExportRows}. Split the export by time range.");

        var rows = await db.Queryable<XyTrainingSession>()
            .LeftJoin<XyParticipant>((u, p) => u.ParticipantId == p.Id)
            .Where((u, p) => u.ProjectId == projectId)
            .OrderByDescending((u, p) => u.StartTime)
            .Select((u, p) => new
            {
                u.Id,
                u.ParticipantId,
                p.ParticipantNo,
                u.ProjectId,
                u.TaskId,
                u.TaskType,
                u.StartTime,
                u.EndTime,
                u.TotalTrialsCount,
                u.CorrectTrialsCount,
                u.AverageReactionTime,
                u.Status
            })
            .ToListAsync(cancellationToken);

        return rows.Select(u => Row(
            ("SessionKey", XyPseudonym.Compute(pseudonymKey, "session", projectId, u.Id)),
            ("SubjectKey", XyPseudonym.Compute(pseudonymKey, "participant", projectId, u.ParticipantId)),
            ("ParticipantNo", u.ParticipantNo),
            ("ProjectId", u.ProjectId),
            ("TaskId", u.TaskId),
            ("TaskType", u.TaskType),
            ("StartTime", u.StartTime),
            ("EndTime", u.EndTime),
            ("TotalTrialsCount", u.TotalTrialsCount),
            ("CorrectTrialsCount", u.CorrectTrialsCount),
            ("AverageReactionTime", u.AverageReactionTime),
            ("Status", u.Status))).ToList();
    }

    private static async Task<List<Dictionary<string, object>>> BuildTrialRows(ISqlSugarClient db, long projectId, byte[] pseudonymKey, CancellationToken cancellationToken)
    {
        // 🛡️ 防 OOM：Trial 明细是最大的数据集，先计数再加载，超过上限 Fail Fast，
        // 引导拆分导出而非把整库拖进内存（多次完整内存复制会触发 OutOfMemoryException）。
        var totalCount = await db.Queryable<XyTrainingTrial>()
            .LeftJoin<XyTrainingSession>((t, s) => t.SessionId == s.Id)
            .Where((t, s) => s.ProjectId == projectId)
            .CountAsync(cancellationToken);
        if (totalCount > MaxExportRows)
            throw new InvalidOperationException($"Trial export row count {totalCount} exceeds the per-job limit {MaxExportRows}. Split the export by time range.");

        var rows = await db.Queryable<XyTrainingTrial>()
            .LeftJoin<XyTrainingSession>((t, s) => t.SessionId == s.Id)
            .LeftJoin<XyParticipant>((t, s, p) => t.ParticipantId == p.Id)
            .Where((t, s, p) => s.ProjectId == projectId)
            .OrderBy((t, s, p) => t.SessionId)
            .OrderBy((t, s, p) => t.TrialIndex)
            .Select((t, s, p) => new
            {
                t.Id,
                t.SessionId,
                t.ParticipantId,
                p.ParticipantNo,
                t.TaskId,
                t.TrialIndex,
                t.TrialType,
                t.StimulusId,
                t.DifficultyLevel,
                t.StimulusType,
                t.ScheduledShowTime,
                t.ActualShowTime,
                t.TimingErrorMs,
                t.ResponseTime,
                t.ReactionTimeMs,
                t.IsCorrect,
                t.IsTimeout,
                t.IsFocusLost,
                t.IsVisibilityHidden,
                t.IsFullscreenExit,
                t.IsLongFrame,
                t.IsValidTrial,
                t.InvalidReason
            })
            .ToListAsync(cancellationToken);

        return rows.Select(u => Row(
            ("TrialKey", XyPseudonym.Compute(pseudonymKey, "trial", projectId, u.Id)),
            ("SessionKey", XyPseudonym.Compute(pseudonymKey, "session", projectId, u.SessionId)),
            ("SubjectKey", XyPseudonym.Compute(pseudonymKey, "participant", projectId, u.ParticipantId)),
            ("ParticipantNo", u.ParticipantNo),
            ("TaskId", u.TaskId),
            ("TrialIndex", u.TrialIndex),
            ("TrialType", u.TrialType),
            ("StimulusId", u.StimulusId),
            ("DifficultyLevel", u.DifficultyLevel),
            ("StimulusType", u.StimulusType),
            ("ScheduledShowTime", u.ScheduledShowTime),
            ("ActualShowTime", u.ActualShowTime),
            ("TimingErrorMs", u.TimingErrorMs),
            ("ResponseTime", u.ResponseTime),
            ("ReactionTimeMs", u.ReactionTimeMs),
            ("IsCorrect", u.IsCorrect),
            ("IsTimeout", u.IsTimeout),
            ("IsFocusLost", u.IsFocusLost),
            ("IsVisibilityHidden", u.IsVisibilityHidden),
            ("IsFullscreenExit", u.IsFullscreenExit),
            ("IsLongFrame", u.IsLongFrame),
            ("IsValidTrial", u.IsValidTrial),
            ("InvalidReason", u.InvalidReason))).ToList();
    }

    private static async Task<List<Dictionary<string, object>>> BuildScaleResponseRows(ISqlSugarClient db, long projectId, byte[] pseudonymKey, CancellationToken cancellationToken)
    {
        // 🛡️ 防 OOM：先计数再加载，超过上限 Fail Fast（P2-1：全数据集统一行数熔断）
        var totalCount = await db.Queryable<XyScaleResponse>()
            .LeftJoin<XyParticipant>((u, p) => u.ParticipantId == p.Id)
            .Where((u, p) => p.ProjectId == projectId)
            .CountAsync(cancellationToken);
        if (totalCount > MaxExportRows)
            throw new InvalidOperationException($"Scale response export row count {totalCount} exceeds the per-job limit {MaxExportRows}. Split the export by time range.");

        var rows = await db.Queryable<XyScaleResponse>()
            .LeftJoin<XyParticipant>((u, p) => u.ParticipantId == p.Id)
            .Where((u, p) => p.ProjectId == projectId)
            .OrderByDescending((u, p) => u.SubmittedTime)
            .Select((u, p) => new
            {
                u.Id,
                u.ParticipantId,
                p.ParticipantNo,
                u.ScaleId,
                u.TimePoint,
                u.TotalScore,
                u.Feedback,
                u.SubmittedTime
            })
            .ToListAsync(cancellationToken);

        // 项目全量样本（本方法已按 projectId 拉取全部行）→ SD；题项 α；T0 基线
        var scoresByScale = rows
            .GroupBy(u => u.ScaleId)
            .ToDictionary(g => g.Key, g => g.Select(x => (double)x.TotalScore).ToList());
        var sdByScale = scoresByScale.ToDictionary(
            kv => kv.Key,
            kv => XyPsychometrics.SampleStandardDeviation(kv.Value));
        var baselineByKey = rows
            .Where(u => u.TimePoint == XyScaleTimePointEnum.T0)
            .GroupBy(u => (u.ParticipantId, u.ScaleId))
            .ToDictionary(
                g => g.Key,
                g => (double)g.OrderBy(x => x.SubmittedTime).First().TotalScore);

        var alphaByScale = await ComputeExportCronbachAlphaByScale(db, rows.Select(u => (u.Id, u.ScaleId, u.TimePoint)).ToList(), cancellationToken);

        return rows.Select(u =>
        {
            sdByScale.TryGetValue(u.ScaleId, out var sd);
            alphaByScale.TryGetValue(u.ScaleId, out var alpha);
            double? baseline = baselineByKey.TryGetValue((u.ParticipantId, u.ScaleId), out var pre) ? pre : null;

            var ann = XyPsychometrics.AnnotateResponse(
                postScore: (double)u.TotalScore,
                baselineScore: u.TimePoint == XyScaleTimePointEnum.T0 ? null : baseline,
                sampleSd: sd,
                cronbachAlpha: alpha,
                lowerIsBetter: true);

            return Row(
                ("ResponseKey", XyPseudonym.Compute(pseudonymKey, "scale-response", projectId, u.Id)),
                ("SubjectKey", XyPseudonym.Compute(pseudonymKey, "participant", projectId, u.ParticipantId)),
                ("ParticipantNo", u.ParticipantNo),
                ("ScaleId", u.ScaleId),
                ("TimePoint", u.TimePoint),
                ("TotalScore", u.TotalScore),
                ("BaselineScore", ann.BaselineScore.HasValue ? ann.BaselineScore.Value : (object)string.Empty),
                ("ReliableChangeIndex", ann.ReliableChangeIndex.HasValue ? ann.ReliableChangeIndex.Value : (object)string.Empty),
                ("ReliableChangeCategory", ann.ReliableChangeCategory ?? string.Empty),
                ("ReliableChangeLabel", ann.ReliableChangeLabel ?? string.Empty),
                ("ReliableChangeDirection", ann.ReliableChangeDirection ?? string.Empty),
                ("CronbachAlpha", ann.CronbachAlpha.HasValue ? ann.CronbachAlpha.Value : (object)string.Empty),
                ("ReliabilityUsed", ann.ReliabilityUsed.HasValue ? ann.ReliabilityUsed.Value : (object)string.Empty),
                ("SampleSd", ann.SampleSd.HasValue ? ann.SampleSd.Value : (object)string.Empty),
                ("McidThreshold", ann.McidThreshold.HasValue ? ann.McidThreshold.Value : (object)string.Empty),
                ("MeetsMcid", ann.MeetsMcid.HasValue ? ann.MeetsMcid.Value : (object)string.Empty),
                ("Feedback", u.Feedback),
                ("SubmittedTime", u.SubmittedTime));
        }).ToList();
    }

    /// <summary>导出侧：按量表题项矩阵计算 Cronbach α（优先 T0）。</summary>
    private static async Task<Dictionary<long, double?>> ComputeExportCronbachAlphaByScale(
        ISqlSugarClient db,
        List<(long Id, long ScaleId, XyScaleTimePointEnum TimePoint)> responses,
        CancellationToken cancellationToken)
    {
        var result = new Dictionary<long, double?>();
        if (responses.Count == 0) return result;

        foreach (var scaleGroup in responses.GroupBy(u => u.ScaleId))
        {
            var scaleId = scaleGroup.Key;
            var t0Ids = scaleGroup.Where(u => u.TimePoint == XyScaleTimePointEnum.T0).Select(u => u.Id).ToList();
            var ids = t0Ids.Count >= 2 ? t0Ids : scaleGroup.Select(u => u.Id).ToList();
            if (ids.Count < 2)
            {
                result[scaleId] = null;
                continue;
            }

            var answers = await db.Queryable<XyScaleAnswer>()
                .Where(u => ids.Contains(u.ResponseId))
                .Select(u => new { u.ResponseId, u.QuestionId, u.Score })
                .ToListAsync(cancellationToken);

            var questionOrder = answers.Select(u => u.QuestionId).Distinct().OrderBy(u => u).ToList();
            if (questionOrder.Count < 2)
            {
                result[scaleId] = null;
                continue;
            }

            // 审阅报告 P2-5：先按 ResponseId 分组一次，避免逐响应全表扫描（复杂度 响应数×答案数 → 一次分组）
            var answersByResponse = answers
                .GroupBy(a => a.ResponseId)
                .ToDictionary(g => g.Key, g => g.ToDictionary(x => x.QuestionId, x => (double)x.Score));

            var matrix = new List<IReadOnlyList<double>>();
            foreach (var responseId in ids)
            {
                if (!answersByResponse.TryGetValue(responseId, out var byQ)) continue;
                if (questionOrder.Any(q => !byQ.ContainsKey(q))) continue;
                matrix.Add(questionOrder.Select(q => byQ[q]).ToList());
            }

            result[scaleId] = XyPsychometrics.TryCronbachAlpha(matrix);
        }

        return result;
    }

    private static async Task<List<Dictionary<string, object>>> BuildPersonalDataRows(ISqlSugarClient db, long projectId, long participantId, CancellationToken cancellationToken)
    {
        var participant = await db.Queryable<XyParticipant>()
            .Where(u => u.ProjectId == projectId && u.Id == participantId)
            .Select(u => new
            {
                u.Id,
                u.ParticipantNo,
                u.ProjectId,
                u.SchoolId,
                u.ClassId,
                u.GradeName,
                u.Gender,
                u.AgeRange,
                u.IsMinor,
                u.ConsentStatus,
                u.GuardianConsentStatus,
                u.RctGroupId,
                u.RiskLevel,
                u.Status
            })
            .FirstAsync(cancellationToken) ?? throw new InvalidOperationException("Personal data export participant not found.");

        var rows = new List<Dictionary<string, object>>
        {
            Row(
                ("RecordType", "ParticipantProfile"),
                ("ParticipantId", participant.Id),
                ("ParticipantNo", participant.ParticipantNo),
                ("ProjectId", participant.ProjectId),
                ("SchoolId", participant.SchoolId),
                ("ClassId", participant.ClassId),
                ("GradeName", participant.GradeName),
                ("Gender", participant.Gender),
                ("AgeRange", participant.AgeRange),
                ("IsMinor", participant.IsMinor),
                ("ConsentStatus", participant.ConsentStatus),
                ("GuardianConsentStatus", participant.GuardianConsentStatus),
                ("RctGroupId", participant.RctGroupId.HasValue ? participant.RctGroupId.Value : (object)string.Empty),
                ("RiskLevel", participant.RiskLevel),
                ("Status", participant.Status))
        };

        // 审阅报告 P1-2：数据主体访问副本必须覆盖主体本人的全部个人数据目录——
        // 知情同意签署链、监护人授权、Trial 明细、量表题项答案、HRV 生理记录。
        // 内部处置记录（如教师风险处理备注）非主体本人提交数据，不属于 SAR 副本范围。
        // 单主体数据天然有界，无需行数熔断。

        var consentRecords = await db.Queryable<XyConsentRecord>()
            .Where(u => u.ParticipantId == participantId)
            .OrderByDescending(u => u.SignedTime)
            .Select(u => new { u.Id, u.TemplateVersion, u.Status, u.SignedTime, u.SignatureHash })
            .ToListAsync(cancellationToken);
        rows.AddRange(consentRecords.Select(u => Row(
            ("RecordType", "ConsentRecord"),
            ("ConsentRecordId", u.Id),
            ("ParticipantId", participantId),
            ("TemplateVersion", u.TemplateVersion),
            ("Status", u.Status),
            ("SignedTime", u.SignedTime),
            ("SignatureHash", u.SignatureHash))));

        var guardianConsents = await db.Queryable<XyGuardianConsent>()
            .Where(u => u.ParticipantId == participantId)
            .Select(u => new { u.Id, u.GuardianName, u.Status })
            .ToListAsync(cancellationToken);
        rows.AddRange(guardianConsents.Select(u => Row(
            ("RecordType", "GuardianConsent"),
            ("GuardianConsentId", u.Id),
            ("ParticipantId", participantId),
            ("GuardianName", u.GuardianName),
            ("Status", u.Status))));

        var sessions = await db.Queryable<XyTrainingSession>()
            .Where(u => u.ProjectId == projectId && u.ParticipantId == participantId)
            .OrderByDescending(u => u.StartTime)
            .Select(u => new
            {
                u.Id,
                u.TaskId,
                u.TaskType,
                u.StartTime,
                u.EndTime,
                u.TotalTrialsCount,
                u.CorrectTrialsCount,
                u.AverageReactionTime,
                u.Status
            })
            .ToListAsync(cancellationToken);
        rows.AddRange(sessions.Select(u => Row(
            ("RecordType", "TrainingSession"),
            ("SessionId", u.Id),
            ("ParticipantId", participantId),
            ("TaskId", u.TaskId),
            ("TaskType", u.TaskType),
            ("StartTime", u.StartTime),
            ("EndTime", u.EndTime),
            ("TotalTrialsCount", u.TotalTrialsCount),
            ("CorrectTrialsCount", u.CorrectTrialsCount),
            ("AverageReactionTime", u.AverageReactionTime),
            ("Status", u.Status))));

        var responses = await db.Queryable<XyScaleResponse>()
            .Where(u => u.ParticipantId == participantId)
            .OrderByDescending(u => u.SubmittedTime)
            .Select(u => new { u.Id, u.ScaleId, u.TimePoint, u.TotalScore, u.Feedback, u.SubmittedTime })
            .ToListAsync(cancellationToken);
        rows.AddRange(responses.Select(u => Row(
            ("RecordType", "ScaleResponse"),
            ("ResponseId", u.Id),
            ("ParticipantId", participantId),
            ("ScaleId", u.ScaleId),
            ("TimePoint", u.TimePoint),
            ("TotalScore", u.TotalScore),
            ("Feedback", u.Feedback),
            ("SubmittedTime", u.SubmittedTime))));

        var points = await db.Queryable<XyPointLedger>()
            .Where(u => u.ParticipantId == participantId)
            .OrderByDescending(u => u.CreateTime)
            .Select(u => new { u.Id, u.Points, u.SourceType, u.SourceId, u.CreateTime })
            .ToListAsync(cancellationToken);
        rows.AddRange(points.Select(u => Row(
            ("RecordType", "PointLedger"),
            ("PointLedgerId", u.Id),
            ("ParticipantId", participantId),
            ("Points", u.Points),
            ("SourceType", u.SourceType),
            ("SourceId", u.SourceId),
            ("CreateTime", u.CreateTime))));

        // Trial 明细：主体本人在本项目内产生的全部逐题作答行为数据
        var trials = await db.Queryable<XyTrainingTrial>()
            .LeftJoin<XyTrainingSession>((t, s) => t.SessionId == s.Id)
            .Where((t, s) => s.ProjectId == projectId && t.ParticipantId == participantId)
            .OrderBy((t, s) => t.SessionId)
            .OrderBy((t, s) => t.TrialIndex)
            .Select((t, s) => new
            {
                t.Id,
                t.SessionId,
                t.TaskId,
                t.TrialIndex,
                t.TrialType,
                t.StimulusId,
                t.DifficultyLevel,
                t.StimulusType,
                t.ScheduledShowTime,
                t.ActualShowTime,
                t.TimingErrorMs,
                t.ResponseTime,
                t.ReactionTimeMs,
                t.IsCorrect,
                t.IsTimeout,
                t.IsValidTrial,
                t.InvalidReason
            })
            .ToListAsync(cancellationToken);
        rows.AddRange(trials.Select(u => Row(
            ("RecordType", "TrainingTrial"),
            ("TrialId", u.Id),
            ("SessionId", u.SessionId),
            ("ParticipantId", participantId),
            ("TaskId", u.TaskId),
            ("TrialIndex", u.TrialIndex),
            ("TrialType", u.TrialType),
            ("StimulusId", u.StimulusId),
            ("DifficultyLevel", u.DifficultyLevel),
            ("StimulusType", u.StimulusType),
            ("ScheduledShowTime", u.ScheduledShowTime),
            ("ActualShowTime", u.ActualShowTime),
            ("TimingErrorMs", u.TimingErrorMs),
            ("ResponseTime", u.ResponseTime),
            ("ReactionTimeMs", u.ReactionTimeMs),
            ("IsCorrect", u.IsCorrect),
            ("IsTimeout", u.IsTimeout),
            ("IsValidTrial", u.IsValidTrial),
            ("InvalidReason", u.InvalidReason))));

        // 量表题项答案：主体本人逐题作答明细（经答卷关联）
        var answers = await db.Queryable<XyScaleAnswer>()
            .LeftJoin<XyScaleResponse>((a, r) => a.ResponseId == r.Id)
            .Where((a, r) => r.ParticipantId == participantId)
            .Select((a, r) => new { a.Id, a.ResponseId, a.QuestionId, a.Score })
            .ToListAsync(cancellationToken);
        rows.AddRange(answers.Select(u => Row(
            ("RecordType", "ScaleAnswer"),
            ("ScaleAnswerId", u.Id),
            ("ResponseId", u.ResponseId),
            ("ParticipantId", participantId),
            ("QuestionId", u.QuestionId),
            ("Score", u.Score))));

        // HRV 生理记录：主体本人的心率变异性采集数据（含训练期与静息态）
        var hrvRecords = await db.Queryable<XyHrvRecord>()
            .Where(u => u.ProjectId == projectId && u.ParticipantId == participantId)
            .OrderByDescending(u => u.CaptureTime)
            .Select(u => new
            {
                u.Id,
                u.SessionId,
                u.Phase,
                u.MeanHr,
                u.Sdnn,
                u.Rmssd,
                u.Pnn50,
                u.ArtifactRatio,
                u.SampleCount,
                u.CaptureSource,
                u.CaptureTime
            })
            .ToListAsync(cancellationToken);
        rows.AddRange(hrvRecords.Select(u => Row(
            ("RecordType", "HrvRecord"),
            ("HrvRecordId", u.Id),
            ("SessionId", u.SessionId.HasValue ? u.SessionId.Value : (object)string.Empty),
            ("ParticipantId", participantId),
            ("Phase", u.Phase),
            ("MeanHr", u.MeanHr),
            ("Sdnn", u.Sdnn),
            ("Rmssd", u.Rmssd),
            ("Pnn50", u.Pnn50),
            ("ArtifactRatio", u.ArtifactRatio.HasValue ? u.ArtifactRatio.Value : (object)string.Empty),
            ("SampleCount", u.SampleCount),
            ("CaptureSource", u.CaptureSource),
            ("CaptureTime", u.CaptureTime))));

        return rows;
    }

    private static async Task<List<Dictionary<string, object>>> BuildIntegrityRows(ISqlSugarClient db, long projectId, CancellationToken cancellationToken)
    {
        // 审阅报告 P2-5：改为数据库侧 Join/聚合统计，
        // 不再把全量 Id 列表拉回应用层拼大型 IN (...)（参数过多/查询计划恶化风险）。
        var participantCount = await db.Queryable<XyParticipant>()
            .Where(u => u.ProjectId == projectId)
            .CountAsync(cancellationToken);
        var sessionCount = await db.Queryable<XyTrainingSession>()
            .Where(u => u.ProjectId == projectId)
            .CountAsync(cancellationToken);
        var trialCount = await db.Queryable<XyTrainingTrial>()
            .LeftJoin<XyTrainingSession>((t, s) => t.SessionId == s.Id)
            .Where((t, s) => s.ProjectId == projectId)
            .CountAsync(cancellationToken);
        var validTrialCount = await db.Queryable<XyTrainingTrial>()
            .LeftJoin<XyTrainingSession>((t, s) => t.SessionId == s.Id)
            .Where((t, s) => s.ProjectId == projectId && t.IsValidTrial)
            .CountAsync(cancellationToken);
        var scaleResponseCount = await db.Queryable<XyScaleResponse>()
            .LeftJoin<XyParticipant>((r, p) => r.ParticipantId == p.Id)
            .Where((r, p) => p.ProjectId == projectId)
            .CountAsync(cancellationToken);

        return new List<Dictionary<string, object>>
        {
            Row(
                ("ProjectId", projectId),
                ("ParticipantCount", participantCount),
                ("TrainingSessionCount", sessionCount),
                ("TrialCount", trialCount),
                ("ValidTrialCount", validTrialCount),
                ("ScaleResponseCount", scaleResponseCount),
                ("GeneratedTime", DateTime.Now))
        };
    }

    private static Dictionary<string, object> Row(params (string Key, object Value)[] values)
    {
        return values.ToDictionary(u => u.Key, u => u.Value);
    }

    /// <summary>
    /// 导出合规水印行（# 行格式，含项目/任务/操作者/时间/锁库版本快照/内容哈希
    /// + CONSORT-EHEALTH/TIDieR 干预描述元数据，BLUE.MD 10B.7-J / 保留项 #11 + 3.12.5）。
    /// 流式写入时使用：HMAC-SHA256 由 WriteDatasetCsvAsync 随 CSV 正文增量计算传入，
    /// 攻击者修改内容后无法重算合法水印。
    /// </summary>
    private static List<string> BuildWatermarkLines(XyExportJob job, string watermarkHash)
    {
        var lockVersion = ExtractLockVersion(job.ApplyReason);
        var lines = new List<string>
        {
            "\r\n",
            "# XinYi Export Watermark\r\n",
            $"# ExportJobId,{job.Id}\r\n",
            $"# ProjectId,{job.ProjectId}\r\n",
            $"# DatasetType,{XyAuditWriter.SafeAuditValue(job.DatasetType)}\r\n",
            $"# OperatorUserId,{job.CreateUserId}\r\n",
            $"# ExportTime,{DateTime.Now:O}\r\n"
        };
        if (!string.IsNullOrWhiteSpace(lockVersion))
            lines.Add($"# LockVersion,{lockVersion}\r\n");
        lines.Add($"# HMACSHA256,{watermarkHash}\r\n");

        // 报告学字段：配置驱动默认描述，不改表结构
        var tidier = XyInterventionReportMeta.BuildTidierFields(
            projectName: $"Project-{job.ProjectId}");
        foreach (var line in XyInterventionReportMeta.ToWatermarkLines(tidier))
            lines.Add(line + "\r\n");

        return lines;
    }

    /// <summary>从申请原因中解析 LockVersion=xxx 前缀（科研导出申请时写入）。</summary>
    private static string ExtractLockVersion(string applyReason)
    {
        if (string.IsNullOrWhiteSpace(applyReason)) return string.Empty;
        const string prefix = "LockVersion=";
        var start = applyReason.IndexOf(prefix, StringComparison.OrdinalIgnoreCase);
        if (start < 0) return string.Empty;
        var rest = applyReason[(start + prefix.Length)..];
        var end = rest.IndexOfAny([';', ' ', '\r', '\n']);
        return end < 0 ? rest.Trim() : rest[..end].Trim();
    }

    private static string FormatCell(object value)
    {
        return value switch
        {
            null => string.Empty,
            DateTime dateTime => dateTime.ToString("O", CultureInfo.InvariantCulture),
            DateTimeOffset dateTimeOffset => dateTimeOffset.ToString("O", CultureInfo.InvariantCulture),
            IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
            _ => value.ToString()
        };
    }

    private static string SafeFilePart(string value)
    {
        var safe = new string((value ?? "dataset")
            .Where(u => char.IsLetterOrDigit(u) || u is '-' or '_')
            .ToArray());
        return string.IsNullOrWhiteSpace(safe) ? "dataset" : safe;
    }

    private static string HashDiagnosticMessage(string message)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(message ?? string.Empty)))[..16].ToLowerInvariant();
    }


    /// <summary>
    /// 审计摘要用脱敏短文：去掉路径/连接串风格片段，截断长度，避免泄露内部细节。
    /// </summary>
    private static string RedactExceptionMessage(string message)
    {
        if (string.IsNullOrWhiteSpace(message)) return "unknown";
        var text = message
            .Replace('\r', ' ')
            .Replace('\n', ' ')
            .Trim();
        // 粗粒度脱敏：Windows/Unix 路径与疑似密钥串
        text = System.Text.RegularExpressions.Regex.Replace(text, @"[A-Za-z]:\\[^\s]+", "[path]");
        text = System.Text.RegularExpressions.Regex.Replace(text, @"(/[^\s]{8,})", "[path]");
        text = System.Text.RegularExpressions.Regex.Replace(text, @"(password|pwd|secret|token)\s*=\s*\S+", "$1=***", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        return text.Length <= 120 ? text : text[..120] + "...";
    }
}
