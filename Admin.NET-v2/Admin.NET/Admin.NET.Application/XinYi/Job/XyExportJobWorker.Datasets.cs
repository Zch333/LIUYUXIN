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
}
