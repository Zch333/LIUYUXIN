using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Furion.Schedule;
using Microsoft.Extensions.Logging;
using SqlSugar;

namespace Admin.NET.Application;

public partial class XyExportJobWorker
{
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
