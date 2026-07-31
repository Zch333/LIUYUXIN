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

    /// <summary>执行租约时长：必须大于 JobTimeout，保证正常执行期间租约不过期（无须心跳）。</summary>
    private static readonly TimeSpan LeaseDuration = TimeSpan.FromMinutes(10);

    /// <summary>单任务生成超时（P2-1 短期缓解：防止单个大任务无限占用 Worker）。</summary>
    private static readonly TimeSpan JobTimeout = TimeSpan.FromMinutes(5);

    /// <summary>最大尝试次数：达到后进入死信（Closed），不再无限重试（P1-6）。</summary>
    private const int MaxAttempts = 3;

    /// <summary>本 Worker 实例标识（机器名:进程Id）：多实例/多 Pod 下区分执行权持有者（P1-6）。</summary>
    private static readonly string CurrentWorkerId = $"{Environment.MachineName}:{Environment.ProcessId}";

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
        // 没有 lease 时进程崩溃会让任务永久卡死 Processing；LeaseUntil 到期即允许其他实例重领。
        var now = DateTime.Now;
        var jobs = await db.Queryable<XyExportJob>()
            .Where(u => u.Status == XyReviewStatusEnum.Approved ||
                (u.Status == XyReviewStatusEnum.Processing && u.LeaseUntil != null && u.LeaseUntil < now))
            .Take(5).ToListAsync();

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
                        u.LeaseUntil != null && u.LeaseUntil < now)
                    .ExecuteCommandAsync() == 1;
                if (deadLettered)
                {
                    _logger.LogWarning("心忆导出任务 {JobId} 达到重试上限进入死信", job.Id);
                    await db.Insertable(new XyAuditEvent
                    {
                        ProjectId = job.ProjectId,
                        Action = "ExportDeadLetter",
                        Summary = $"导出任务 {job.Id} 数据集 {SafeAuditValue(job.DatasetType)} 达到重试上限（{MaxAttempts}），进入死信",
                        EventTime = DateTime.Now
                    }).ExecuteCommandAsync();
                }
                continue;
            }

            // 🛡️ 原子领取：旧状态条件 CAS（Approved 或租约过期的 Processing），只有受影响行数=1 的实例获得执行权。
            // 领取同时写入 WorkerId/新租约/尝试计数：完成与失败回写都必须通过 WorkerId 守卫，
            // 防止崩溃恢复后旧实例的迟到写覆盖新实例状态。
            var leaseUntil = DateTime.Now.Add(LeaseDuration);
            var claimed = await db.Updateable<XyExportJob>()
                .SetColumns(u => u.Status == XyReviewStatusEnum.Processing)
                .SetColumns(u => u.WorkerId == CurrentWorkerId)
                .SetColumns(u => u.LeaseUntil == leaseUntil)
                .SetColumns(u => u.AttemptCount == u.AttemptCount + 1)
                .SetColumns(u => u.LastError == null)
                .Where(u => u.Id == job.Id &&
                    (u.Status == XyReviewStatusEnum.Approved ||
                     (u.Status == XyReviewStatusEnum.Processing && u.LeaseUntil != null && u.LeaseUntil < now)))
                .ExecuteCommandAsync() == 1;
            if (!claimed) continue; // 已被其他实例领取

            string? generatedFileUrl = null;
            try
            {
                // 单任务执行超时（P2-1 短期缓解）：生成必须在租约时长内完成，
                // 因此无须执行中心跳——JobTimeout < LeaseDuration 保证正常执行不会让租约过期。
                using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
                timeoutCts.CancelAfter(JobTimeout);
                generatedFileUrl = await GenerateExportFile(db, job, timeoutCts.Token);

                // CAS 完成态：仅当仍由本实例持有（Processing + WorkerId 匹配）才允许置完成，防迟到写覆盖
                var completed = await db.Updateable<XyExportJob>()
                    .SetColumns(u => new XyExportJob
                    {
                        Status = XyReviewStatusEnum.Completed,
                        ExpireTime = DateTime.Now.AddMinutes(10), // 合规下载链接仅短时有效
                        FileUrl = generatedFileUrl,
                        LeaseUntil = null
                    })
                    .Where(u => u.Id == job.Id && u.Status == XyReviewStatusEnum.Processing && u.WorkerId == CurrentWorkerId)
                    .ExecuteCommandAsync() == 1;
                if (!completed)
                {
                    DeleteGeneratedFileIfPresent(generatedFileUrl, job.Id);
                    _logger.LogWarning("心忆导出任务 {JobId} 完成态更新未生效（执行权已变更），已清理本次生成文件并跳过审计", job.Id);
                    continue;
                }
            }
            catch (Exception ex)
            {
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
                    .Where(u => u.Id == job.Id && u.Status == XyReviewStatusEnum.Processing && u.WorkerId == CurrentWorkerId)
                    .ExecuteCommandAsync();
                await db.Insertable(new XyAuditEvent
                {
                    ProjectId = job.ProjectId,
                    Action = requeue ? "ExportRetryScheduled" : "ExportFailed",
                    Summary = $"导出任务 {job.Id} 数据集 {SafeAuditValue(job.DatasetType)} 生成失败（第 {job.AttemptCount + 1} 次，{(requeue ? "将重试" : "进入死信")}）：{ex.GetType().Name}; Detail={redactedMessage}; MessageHash={messageHash}",
                    EventTime = DateTime.Now
                }).ExecuteCommandAsync();
                continue;
            }

            try
            {
                // 状态已经完成后，审计追加失败不能反向把已生成任务误判为失败或删除有效文件。
                await db.Insertable(new XyAuditEvent
                {
                    ProjectId = job.ProjectId,
                    Action = "ExportGenerated",
                    Summary = $"导出任务 {job.Id} 数据集 {job.DatasetType} 生成完成",
                    EventTime = DateTime.Now
                }).ExecuteCommandAsync();
            }
            catch (Exception auditException)
            {
                _logger.LogError(auditException,
                    "心忆导出任务 {JobId} 已完成，但 ExportGenerated 审计追加失败，请由运维补录审计",
                    job.Id);
            }
        }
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
    /// 应用层 shell：读取项目数据、生成本地受控文件，并返回前端可下载地址。
    /// </summary>
    private static async Task<string> GenerateExportFile(ISqlSugarClient db, XyExportJob job, CancellationToken stoppingToken)
    {
        // 子密钥派生：伪匿名 / 水印与文件加密密钥在密码学上分离（HKDF）
        var pseudonymKey = XyExportFileStore.ResolvePseudonymKey();
        var watermarkKey = XyExportFileStore.ResolveWatermarkKey();

        var rows = await BuildDatasetRows(db, job, pseudonymKey);
        var csv = BuildCsv(rows);
        csv = AppendWatermark(csv, job, watermarkKey);

        // P2-1 短期缓解：行数上限之外再卡明文字节上限，超限时 Fail Fast 引导拆分导出
        var plainByteCount = Encoding.UTF8.GetByteCount(csv);
        if (plainByteCount > MaxExportPlainBytes)
            throw new InvalidOperationException(
                $"Export plain payload {plainByteCount} bytes exceeds the per-job limit {MaxExportPlainBytes}. Split the export by time range.");

        var relativeDirectory = job.ProjectId.ToString(CultureInfo.InvariantCulture);
        var fileName = $"xy_export_{job.Id}_{SafeFilePart(job.DatasetType)}_{DateTime.Now:yyyyMMddHHmmss}.csv";
        return await XyExportFileStore.EncryptAndWriteAsync(relativeDirectory, fileName, csv, stoppingToken, BuildAssociatedData(job));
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
    private static async Task<List<Dictionary<string, object>>> BuildDatasetRows(ISqlSugarClient db, XyExportJob job, byte[] pseudonymKey)
    {
        var datasetType = (job.DatasetType ?? string.Empty).Trim().ToLowerInvariant();
        var purpose = XyExportFieldPolicy.ResolvePurpose(job.DatasetType);

        if (datasetType is "participantinfo" or "participants")
            return XyExportFieldPolicy.ApplyPolicy(
                await BuildParticipantRows(db, job.ProjectId, pseudonymKey), XyExportFieldPolicy.Participants, purpose);

        if (TryParsePersonalDataParticipantId(datasetType, out var participantId))
            return await BuildPersonalDataRows(db, job.ProjectId, participantId);

        if (datasetType is "trainingsession" or "sessionsummary")
            return XyExportFieldPolicy.ApplyPolicy(
                await BuildTrainingSessionRows(db, job.ProjectId, pseudonymKey), XyExportFieldPolicy.Sessions, purpose);

        if (datasetType is "trainingtrialdetails" or "triallongtable")
            return XyExportFieldPolicy.ApplyPolicy(
                await BuildTrialRows(db, job.ProjectId, pseudonymKey), XyExportFieldPolicy.Trials, purpose);

        if (datasetType is "scaleresponse" or "scaleresponses" or "scalelongtable")
            return XyExportFieldPolicy.ApplyPolicy(
                await BuildScaleResponseRows(db, job.ProjectId, pseudonymKey), XyExportFieldPolicy.ScaleResponses, purpose);

        if (datasetType is "integrity" or "dataintegrity")
            return await BuildIntegrityRows(db, job.ProjectId);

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

    private static async Task<List<Dictionary<string, object>>> BuildParticipantRows(ISqlSugarClient db, long projectId, byte[] pseudonymKey)
    {
        // 🛡️ 防 OOM：先计数再加载，超过上限 Fail Fast（P2-1：全数据集统一行数熔断）
        var totalCount = await db.Queryable<XyParticipant>().Where(u => u.ProjectId == projectId).CountAsync();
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
            .ToListAsync();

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

    private static async Task<List<Dictionary<string, object>>> BuildTrainingSessionRows(ISqlSugarClient db, long projectId, byte[] pseudonymKey)
    {
        // 🛡️ 防 OOM：先计数再加载，超过上限 Fail Fast（P2-1：全数据集统一行数熔断）
        var totalCount = await db.Queryable<XyTrainingSession>().Where(u => u.ProjectId == projectId).CountAsync();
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
            .ToListAsync();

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

    private static async Task<List<Dictionary<string, object>>> BuildTrialRows(ISqlSugarClient db, long projectId, byte[] pseudonymKey)
    {
        // 🛡️ 防 OOM：Trial 明细是最大的数据集，先计数再加载，超过上限 Fail Fast，
        // 引导拆分导出而非把整库拖进内存（多次完整内存复制会触发 OutOfMemoryException）。
        var totalCount = await db.Queryable<XyTrainingTrial>()
            .LeftJoin<XyTrainingSession>((t, s) => t.SessionId == s.Id)
            .Where((t, s) => s.ProjectId == projectId)
            .CountAsync();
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
            .ToListAsync();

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

    private static async Task<List<Dictionary<string, object>>> BuildScaleResponseRows(ISqlSugarClient db, long projectId, byte[] pseudonymKey)
    {
        // 🛡️ 防 OOM：先计数再加载，超过上限 Fail Fast（P2-1：全数据集统一行数熔断）
        var totalCount = await db.Queryable<XyScaleResponse>()
            .LeftJoin<XyParticipant>((u, p) => u.ParticipantId == p.Id)
            .Where((u, p) => p.ProjectId == projectId)
            .CountAsync();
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
            .ToListAsync();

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

        var alphaByScale = await ComputeExportCronbachAlphaByScale(db, rows.Select(u => (u.Id, u.ScaleId, u.TimePoint)).ToList());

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
        List<(long Id, long ScaleId, XyScaleTimePointEnum TimePoint)> responses)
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
                .ToListAsync();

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

    private static async Task<List<Dictionary<string, object>>> BuildPersonalDataRows(ISqlSugarClient db, long projectId, long participantId)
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
                u.RiskLevel,
                u.Status
            })
            .FirstAsync() ?? throw new InvalidOperationException("Personal data export participant not found.");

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
                ("RiskLevel", participant.RiskLevel),
                ("Status", participant.Status))
        };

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
            .ToListAsync();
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
            .ToListAsync();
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
            .ToListAsync();
        rows.AddRange(points.Select(u => Row(
            ("RecordType", "PointLedger"),
            ("PointLedgerId", u.Id),
            ("ParticipantId", participantId),
            ("Points", u.Points),
            ("SourceType", u.SourceType),
            ("SourceId", u.SourceId),
            ("CreateTime", u.CreateTime))));

        return rows;
    }

    private static async Task<List<Dictionary<string, object>>> BuildIntegrityRows(ISqlSugarClient db, long projectId)
    {
        // 审阅报告 P2-5：改为数据库侧 Join/聚合统计，
        // 不再把全量 Id 列表拉回应用层拼大型 IN (...)（参数过多/查询计划恶化风险）。
        var participantCount = await db.Queryable<XyParticipant>()
            .Where(u => u.ProjectId == projectId)
            .CountAsync();
        var sessionCount = await db.Queryable<XyTrainingSession>()
            .Where(u => u.ProjectId == projectId)
            .CountAsync();
        var trialCount = await db.Queryable<XyTrainingTrial>()
            .LeftJoin<XyTrainingSession>((t, s) => t.SessionId == s.Id)
            .Where((t, s) => s.ProjectId == projectId)
            .CountAsync();
        var validTrialCount = await db.Queryable<XyTrainingTrial>()
            .LeftJoin<XyTrainingSession>((t, s) => t.SessionId == s.Id)
            .Where((t, s) => s.ProjectId == projectId && t.IsValidTrial)
            .CountAsync();
        var scaleResponseCount = await db.Queryable<XyScaleResponse>()
            .LeftJoin<XyParticipant>((r, p) => r.ParticipantId == p.Id)
            .Where((r, p) => p.ProjectId == projectId)
            .CountAsync();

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

    private static string BuildCsv(List<Dictionary<string, object>> rows)
    {
        if (rows.Count == 0) return "Empty\r\n";

        var headers = rows.SelectMany(u => u.Keys).Distinct().ToList();
        var builder = new StringBuilder();
        builder.AppendLine(string.Join(",", headers.Select(XyCsvSanitizer.Escape)));

        foreach (var row in rows)
        {
            builder.AppendLine(string.Join(",", headers.Select(header =>
                XyCsvSanitizer.Escape(row.TryGetValue(header, out var value) ? FormatCell(value) : string.Empty))));
        }

        return builder.ToString();
    }

    /// <summary>
    /// 导出合规水印：# 行格式，含项目/任务/操作者/时间/锁库版本快照/内容哈希
    /// + CONSORT-EHEALTH/TIDieR 干预描述元数据（BLUE.MD 10B.7-J / 保留项 #11 + 3.12.5）。
    /// </summary>
    private static string AppendWatermark(string csv, XyExportJob job, byte[] watermarkKey)
    {
        // 🛡️ 水印改用带秘密密钥的 HMAC-SHA256：攻击者修改内容后无法重算合法水印。
        // 无密钥 SHA256 只能检测偶然损坏，不能证明文件出自系统且未被篡改。
        var hash = XyPseudonym.ComputeWatermark(watermarkKey, csv);
        var lockVersion = ExtractLockVersion(job.ApplyReason);
        var builder = new StringBuilder(csv);
        builder.AppendLine();
        builder.AppendLine("# XinYi Export Watermark");
        builder.AppendLine($"# ExportJobId,{job.Id}");
        builder.AppendLine($"# ProjectId,{job.ProjectId}");
        builder.AppendLine($"# DatasetType,{SafeAuditValue(job.DatasetType)}");
        builder.AppendLine($"# OperatorUserId,{job.CreateUserId}");
        builder.AppendLine($"# ExportTime,{DateTime.Now:O}");
        if (!string.IsNullOrWhiteSpace(lockVersion))
            builder.AppendLine($"# LockVersion,{lockVersion}");
        builder.AppendLine($"# HMACSHA256,{hash}");

        // 报告学字段：配置驱动默认描述，不改表结构
        var tidier = XyInterventionReportMeta.BuildTidierFields(
            projectName: $"Project-{job.ProjectId}");
        foreach (var line in XyInterventionReportMeta.ToWatermarkLines(tidier))
            builder.AppendLine(line);

        return builder.ToString();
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

    private static string SafeAuditValue(string value)
    {
        var safe = new string((value ?? "dataset")
            .Where(u => char.IsLetterOrDigit(u) || u is '-' or '_' or ':')
            .Take(64)
            .ToArray());
        return string.IsNullOrWhiteSpace(safe) ? "dataset" : safe;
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
