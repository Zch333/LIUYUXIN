using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Admin.NET.Core.Service;
using Furion.FriendlyException;
using Mapster;
using SqlSugar;
using Yitter.IdGenerator;

namespace Admin.NET.Application;

/// <summary>
/// 学生端训练会话协作服务。无 HTTP 路由；由 ClientAppService 门面委托。
/// TrainingTask / StartSession / UploadSession / FinishSession + 星尘结算 + 情绪日志风险 + 风险通知。
/// </summary>
public sealed class ClientSessionService : ITransient
{
    private readonly ClientGateService _gate;
    private readonly ClientTrainingPlanResolver _planResolver;
    private readonly UserManager _userManager;
    private readonly SqlSugarRepository<XyParticipant> _participantRep;
    private readonly SqlSugarRepository<XyClass> _classRep;
    private readonly SqlSugarRepository<XyTrainingTask> _taskRep;
    private readonly SqlSugarRepository<XyTrainingSession> _sessionRep;
    private readonly SqlSugarRepository<XyTrainingTrial> _trialRep;
    private readonly SqlSugarRepository<XyTrainingQualityEvent> _qualityRep;
    private readonly SqlSugarRepository<XyPointLedger> _pointLedgerRep;
    private readonly SqlSugarRepository<XyPointRule> _pointRuleRep;
    private readonly SqlSugarRepository<XyAuditEvent> _auditRep;
    private readonly SqlSugarRepository<XyRiskAlert> _riskAlertRep;
    private readonly SqlSugarRepository<XyNotification> _notificationRep;
    private readonly SysMessageService _messageService;
    /// <summary>Session 一次性 HMAC 令牌缓存。</summary>
    private readonly SysCacheService _sysCacheService;
    private readonly SqlSugarRepository<XyControlContent> _controlContentRep;

    public ClientSessionService(
        ClientGateService gate,
        ClientTrainingPlanResolver planResolver,
        UserManager userManager,
        SqlSugarRepository<XyParticipant> participantRep,
        SqlSugarRepository<XyClass> classRep,
        SqlSugarRepository<XyTrainingTask> taskRep,
        SqlSugarRepository<XyTrainingSession> sessionRep,
        SqlSugarRepository<XyTrainingTrial> trialRep,
        SqlSugarRepository<XyTrainingQualityEvent> qualityRep,
        SqlSugarRepository<XyPointLedger> pointLedgerRep,
        SqlSugarRepository<XyPointRule> pointRuleRep,
        SqlSugarRepository<XyAuditEvent> auditRep,
        SqlSugarRepository<XyRiskAlert> riskAlertRep,
        SqlSugarRepository<XyNotification> notificationRep,
        SysMessageService messageService,
        SysCacheService sysCacheService,
        SqlSugarRepository<XyControlContent> controlContentRep)
    {
        _gate = gate;
        _planResolver = planResolver;
        _userManager = userManager;
        _participantRep = participantRep;
        _classRep = classRep;
        _taskRep = taskRep;
        _sessionRep = sessionRep;
        _trialRep = trialRep;
        _qualityRep = qualityRep;
        _pointLedgerRep = pointLedgerRep;
        _pointRuleRep = pointRuleRep;
        _auditRep = auditRep;
        _riskAlertRep = riskAlertRep;
        _notificationRep = notificationRep;
        _messageService = messageService;
        _sysCacheService = sysCacheService;
        _controlContentRep = controlContentRep;
    }

    /// <summary>
    /// 根据主键Id获取训练任务的详细参数与自适应难度控制规则配置。
    /// </summary>
    public async Task<XyTrainingTaskOutput> TrainingTask(long id)
    {
        await _gate.RequireSignedParticipant();

        // P3：任务配置共享目录，ClearFilter + 启用校验
        var tasks = await _taskRep.AsQueryable().ClearFilter()
            .Where(u => u.Id == id && u.IsDelete == false)
            .Take(1)
            .ToListAsync();
        if (tasks.Count == 0) throw Oops.Oh("训练任务不存在");
        var task = tasks[0];
        if (!task.IsEnabled) throw Oops.Oh("训练任务未启用");

        return new XyTrainingTaskOutput
        {
            TaskId = task.Id,
            TaskName = task.Name,
            TaskType = task.TaskType,
            Version = task.Version,
            ParamsJson = task.ParamsJson,
            DifficultyRuleJson = task.DifficultyRuleJson
        };
    }

    /// <summary>
    /// 开始一次新的自适应认知干预训练Session。
    /// 系统将会在后台新建对应的Session流水以追踪实验的启动与终止状况。
    /// </summary>
    public async Task<XyStartSessionOutput> StartSession(XyStartSessionInput input)
    {
        // 校验被试签署状态，防越权及非法提报
        var participant = await _gate.RequireSignedParticipant();

        // 验证任务定义存在且正处于启用状态。允许前端按任务类型启动，避免直接训练入口误挂到"今日第一个任务"。
        await _gate.RequireTrainingGating(participant);

        var task = await ResolveEnabledTrainingTask(input, participant);
        if (!task.IsEnabled) throw Oops.Oh("训练任务未启用");
        if (input.TaskType != 0 && input.TaskType != task.TaskType) throw Oops.Oh("训练任务类型与任务配置不一致");

        // 锁库后禁止再创建新的原始训练 Session，避免锁库版本之后继续混入实验数据。
        await _gate.EnsureProjectWritable(participant.ProjectId);

        // 构造新的会话记录实体，初始状态置为 Started
        var entity = new XyTrainingSession
        {
            ParticipantId = participant.Id,
            ProjectId = participant.ProjectId,
            TaskId = task.Id,
            TaskType = task.TaskType,
            StartTime = DateTime.Now,
            Status = XySessionStatusEnum.Started
        };

        // 写入数据库流水，返回带自增Id/雪花Id的最终实体
        var newEntity = await _sessionRep.AsInsertable(entity).ExecuteReturnEntityAsync();
        var id = newEntity.Id;

        // G3：函数式核心计算难度推荐；G1：下发一次性 sessionToken 供 Trial HMAC 签名
        var recommendation = await BuildDifficultyRecommendation(participant, task);
        var paramsJson = await EnrichParamsForControlReading(task, participant.ProjectId);
        var sessionToken = IssueSessionToken(id, entity.StartTime);

        return new XyStartSessionOutput
        {
            SessionId = id,
            ParticipantId = participant.Id,
            TaskId = task.Id,
            TaskType = task.TaskType,
            TaskName = task.Name,
            ParamsJson = paramsJson,
            DifficultyRuleJson = task.DifficultyRuleJson,
            RecommendedDifficultyJson = JsonSerializer.Serialize(recommendation),
            SessionToken = sessionToken,
            StartTime = entity.StartTime
        };
    }

    private async Task<XyTrainingTask> ResolveEnabledTrainingTask(XyStartSessionInput input, XyParticipant participant)
    {
        if (input.TaskId.GetValueOrDefault() > 0)
        {
            var byId = await _taskRep.AsQueryable().ClearFilter()
                .Where(u => u.Id == input.TaskId.Value && u.IsDelete == false && u.IsEnabled)
                .Take(1)
                .ToListAsync();
            return byId.Count > 0 ? byId[0] : throw Oops.Oh("训练任务不存在");
        }

        if (input.TaskType == 0 || !Enum.IsDefined(typeof(XyTaskTypeEnum), input.TaskType))
            throw Oops.Oh("训练任务不能为空");

        var todayTask = await _planResolver.ResolveTodayTaskAsync(participant, DateTime.Today);
        // 有今日计划：必须与入口 taskType 一致，防止串任务
        if (todayTask is not null && todayTask.TaskType == input.TaskType)
            return todayTask;
        if (todayTask is not null && todayTask.TaskType != input.TaskType)
            throw Oops.Oh("当前训练入口与今日计划任务不一致，请从今日任务进入");

        // 无计划时：按请求 taskType 回退到启用任务（试点未配计划仍可训练）
        var byType = await _taskRep.AsQueryable().ClearFilter()
            .Where(u => u.IsEnabled && u.IsDelete == false && u.TaskType == input.TaskType)
            .OrderByDescending(u => u.CreateTime)
            .Take(1)
            .ToListAsync();
        if (byType.Count > 0) return byType[0];

        throw Oops.Oh($"今日未配置{input.TaskType}训练任务，请联系管理员配置训练计划");
    }

    /// <summary>
    /// 上传当前训练Session的过程及结果数据，包括Trial细粒度数据、环境快照与防作弊指标。
    /// UnitOfWork 由门面 HTTP 方法承载。
    ///
    /// 业务流程：
    /// 1. 输入校验（SessionId/Trial 数量/序号唯一性）
    /// 2. 被试身份与行为数据归属校验
    /// 3. Session 生命周期状态机校验（Started → Uploaded）
    /// 4. Trial HMAC-SHA256 完整性验签（防篡改）
    /// 5. Trial 逐条业务校验 + 有效性判定（纯函数 XyTrialValidity.Evaluate）
    /// 6. 乐观锁条件更新 Session 状态（防止并发覆盖）
    /// 7. 删除旧 Trial 后批量写入新 Trial（幂等重传安全）
    /// 8. 可疑模式检测（反应时分布异常 → 质控事件）
    /// </summary>
    public async Task UploadSession(XyTrainingSessionUploadInput input)
    {
        // ---- 输入校验：Fail Fast，不合法数据直接拒收 ----
        if (input.SessionId <= 0) throw Oops.Oh("训练Session不能为空");
        if (input.TotalTrialsCount < 0 || input.CorrectTrialsCount < 0) throw Oops.Oh("Trial数量不能为负数");
        if (input.CorrectTrialsCount > input.TotalTrialsCount) throw Oops.Oh("正确Trial数不能大于Trial总数");
        if (input.AverageReactionTime < 0) throw Oops.Oh("平均反应时不能为负数");
        input.Trials ??= new List<XyTrainingTrialInput>();
        // Trial 总数必须与明细数量一致（防止前端漏传或多传）
        if (input.TotalTrialsCount != input.Trials.Count)
            throw Oops.Oh("Trial总数与明细数量不一致");
        // Trial 序号必须唯一（防止前端重复编号）
        if (input.Trials.Select(u => u.TrialIndex).Distinct().Count() != input.Trials.Count)
            throw Oops.Oh("同一Session内Trial序号不能重复");

        // ---- 身份与归属校验 ----
        var participant = await _gate.RequireSignedParticipant();

        var sessions = await _sessionRep.AsQueryable().ClearFilter()
            .Where(u => u.Id == input.SessionId && u.IsDelete == false)
            .Take(1)
            .ToListAsync();
        if (sessions.Count == 0) throw Oops.Oh("训练Session不存在");
        var session = sessions[0];
        // 横向越权防护：确保 Session 属于当前被试
        _gate.EnsureOwnBehavioralData(participant, session.ParticipantId);
        // 门控校验：知情同意/设备检测/基线测评/今日训练状态
        await _gate.RequireTrainingGating(participant, session.TaskId);

        // ---- Session 生命周期状态机校验 ----
        // DecideUpload 返回：Accept（允许上传）、AlreadyApplied（已上传过，幂等返回）、Reject（状态不允许）
        var transition = XySessionLifecycle.DecideUpload(session.Status);
        if (transition == XySessionLifecycle.TransitionDisposition.Reject)
            throw Oops.Oh(session.Status == XySessionStatusEnum.Interrupted
                ? "训练Session已中断，不能再上传数据"
                : "训练Session已完成，不能覆盖原始数据");

        // ---- Trial HMAC-SHA256 完整性验签（BLUE.MD Trial 防篡改不变量）----
        // 重复 Upload 也必须验签；验签通过后幂等返回，绝不删除并重写既有 Trial。
        await EnsureTrialIntegrityAsync(input, participant, session);
        if (transition == XySessionLifecycle.TransitionDisposition.AlreadyApplied) return;

        // 锁库写保护：锁库后不允许写入原始训练数据
        await _gate.EnsureProjectWritable(session.ProjectId);

        // ---- Trial 逐条业务校验 + 有效性判定 ----
        // 在写状态前完成全部 Trial 业务校验，确保失败时不留下 Uploaded 空壳。
        var trials = input.Trials.Select(u =>
        {
            if (u.TrialIndex < 0) throw Oops.Oh("Trial序号不能为负数");
            if (u.TaskId.HasValue && u.TaskId.Value != session.TaskId) throw Oops.Oh("Trial任务与Session任务不一致");
            // Mapster 映射：Input DTO → Entity
            var trial = u.Adapt<XyTrainingTrial>();
            // 调用纯函数 XyTrialValidity.Evaluate 判定 Trial 有效性
            // 综合判定：反应时范围、超时、失焦、切屏、退出全屏、长帧
            var validity = XyTrialValidity.Evaluate(
                u.ReactionTimeMs,
                u.IsTimeout,
                u.IsFocusLost,
                u.IsVisibilityHidden,
                u.IsFullscreenExit,
                u.IsLongFrame);

            trial.Id = YitIdHelper.NextId();
            trial.SessionId = input.SessionId;
            trial.ParticipantId = participant.Id;
            trial.TaskId = u.TaskId.GetValueOrDefault(session.TaskId);
            // 最终有效性 = 前端标记有效 && 后端纯函数判定有效
            trial.IsValidTrial = u.IsValidTrial && validity.IsValid;
            // 无效原因：后端判定优先于前端标记
            trial.InvalidReason = validity.IsValid
                ? (u.IsValidTrial ? u.InvalidReason : string.IsNullOrWhiteSpace(u.InvalidReason) ? "ClientMarkedInvalid" : u.InvalidReason)
                : validity.InvalidReason;
            return trial;
        }).ToList();
        // 交叉校验：前端上报的正确数必须与后端判定的有效且正确的 Trial 数一致
        if (input.CorrectTrialsCount != trials.Count(u => u.IsValidTrial && u.IsCorrect))
            throw Oops.Oh("正确Trial数与服务端有效明细不一致");

        // ---- 服务端权威重算汇总指标 + EndTime 合法区间校验（拒绝盲信客户端自报均值与时钟）----
        var now = DateTime.Now;
        var endTime = input.EndTime.HasValue && input.EndTime.Value >= session.StartTime && input.EndTime.Value <= now.AddMinutes(5)
            ? input.EndTime.Value
            : now;
        var serverTotalTrials = trials.Count;
        var serverCorrectTrials = trials.Count(u => u.IsValidTrial && u.IsCorrect);
        var validReactionTimes = trials.Where(u => u.IsValidTrial && u.ReactionTimeMs > 0).Select(u => u.ReactionTimeMs).ToList();
        var serverAvgRt = validReactionTimes.Count > 0
            ? Math.Round((decimal)validReactionTimes.Average(), 2)
            : 0m;

        // ---- 乐观锁条件更新：只从 Started → Uploaded，防止并发覆盖 ----
        var affectedRows = await _sessionRep.AsUpdateable()
            .SetColumns(u => u.EndTime == endTime)
            .SetColumns(u => u.TotalTrialsCount == serverTotalTrials)
            .SetColumns(u => u.CorrectTrialsCount == serverCorrectTrials)
            .SetColumns(u => u.AverageReactionTime == serverAvgRt)
            .SetColumns(u => u.DeviceCheckSnapshotJson == input.DeviceCheckSnapshotJson)
            .SetColumns(u => u.QualityTelemetryJson == input.QualityTelemetryJson)
            .SetColumns(u => u.Status == XySessionStatusEnum.Uploaded)
            .Where(u => u.Id == session.Id && u.IsDelete == false && u.Status == XySessionStatusEnum.Started)
            .ExecuteCommandAsync();

        // affectedRows == 0 说明状态已被其他请求改变（并发或重复提交）
        if (affectedRows == 0)
        {
            // 查询当前状态，判断是否已上传过（幂等返回）还是真的并发冲突
            var currentStatuses = await _sessionRep.AsQueryable().ClearFilter()
                .Where(u => u.Id == session.Id && u.IsDelete == false)
                .Select(u => u.Status)
                .Take(1)
                .ToListAsync();
            if (currentStatuses.Count > 0
                && XySessionLifecycle.DecideUpload(currentStatuses[0])
                == XySessionLifecycle.TransitionDisposition.AlreadyApplied)
                return; // 已上传过，幂等返回

            throw Oops.Oh("训练Session状态已变化，请刷新后重试");
        }

        // ---- Trial 写入：先删后插（幂等重传安全）----
        // Session 与 Trial 写入由门面 UnitOfWork 保证原子提交。
        await _trialRep.AsDeleteable().Where(u => u.SessionId == input.SessionId).ExecuteCommandAsync();
        if (trials.Count > 0)
        {
            await _trialRep.InsertRangeAsync(trials);
            // 可疑模式检测：分析有效 Trial 的反应时分布是否异常（如全量相同 RT → 机器自动点击）
            var suspicious = XyTrialValidity.DetectSuspiciousPattern(trials
                .Where(u => u.IsValidTrial)
                .Select(u => u.ReactionTimeMs)
                .ToList());
            if (suspicious.IsSuspicious)
            {
                await _qualityRep.InsertAsync(new XyTrainingQualityEvent
                {
                    SessionId = session.Id,
                    ParticipantId = participant.Id,
                    EventType = "SuspiciousPattern",
                    EventTime = DateTime.Now,
                    PayloadJson = JsonSerializer.Serialize(new { suspicious.Reason })
                });
            }
        }
    }

    /// <summary>
    /// 确认完成当前认知训练Session，触发激励机制积分结算。
    /// UnitOfWork 由门面 HTTP 方法承载。
    ///
    /// 业务流程：
    /// 1. 身份与归属校验
    /// 2. Session 生命周期状态机校验（Uploaded → Finished）
    /// 3. 锁库写保护校验
    /// 4. Trial 明细完整性校验（主动对照阅读允许 0 Trial）
    /// 5. 乐观锁条件更新（Uploaded → Finished，并发幂等闸门）
    /// 6. 星尘结算（正向奖励 + 漏训衰减）
    /// 7. 情绪日志风险评估（仅 EmotionLog 任务）
    /// 8. 非诊断化训练反馈推送
    /// </summary>
    public async Task FinishSession(XyIdInput input)
    {
        if (input.Id <= 0) throw Oops.Oh("训练Session不能为空");

        var participant = await _gate.RequireSignedParticipant();

        var sessions = await _sessionRep.AsQueryable().ClearFilter()
            .Where(u => u.Id == input.Id && u.IsDelete == false)
            .Take(1)
            .ToListAsync();
        if (sessions.Count == 0) throw Oops.Oh("训练Session不存在");
        var session = sessions[0];
        _gate.EnsureOwnBehavioralData(participant, session.ParticipantId);
        await _gate.RequireTrainingGating(participant, session.TaskId);

        // Session 生命周期状态机：DecideFinish 返回 Accept/AlreadyApplied/Reject
        var transition = XySessionLifecycle.DecideFinish(session.Status);
        if (transition == XySessionLifecycle.TransitionDisposition.AlreadyApplied) return; // 已完成，幂等返回
        if (transition == XySessionLifecycle.TransitionDisposition.Reject)
            throw Oops.Oh(session.Status == XySessionStatusEnum.Interrupted
                ? "训练Session已中断，不能再完成"
                : "训练数据尚未上传，不能完成Session");

        await _gate.EnsureProjectWritable(session.ProjectId);

        // 主动对照阅读允许 0 Trial（仅 duration/completed 遥测）；其它任务必须有 Trial 明细。
        var trialCount = await _trialRep.AsQueryable().Where(u => u.SessionId == session.Id).CountAsync();
        var isControlReading = session.TaskType == XyTaskTypeEnum.ControlReading;
        if (trialCount == 0 && !isControlReading)
            throw Oops.Oh("训练Trial明细为空，不能完成Session");

        // 条件更新是并发幂等闸门：只有一个请求能从 Uploaded 进入 Finished 并执行后续副作用。
        var endTime = session.EndTime ?? DateTime.Now;
        var affectedRows = await _sessionRep.AsUpdateable()
            .SetColumns(u => u.Status == XySessionStatusEnum.Finished)
            .SetColumns(u => u.EndTime == endTime)
            .Where(u => u.Id == session.Id && u.IsDelete == false && u.Status == XySessionStatusEnum.Uploaded)
            .ExecuteCommandAsync();
        if (affectedRows == 0)
        {
            // 并发冲突或重复提交：检查当前状态是否已完成（幂等返回）
            var currentStatuses = await _sessionRep.AsQueryable().ClearFilter()
                .Where(u => u.Id == session.Id && u.IsDelete == false)
                .Select(u => u.Status)
                .Take(1)
                .ToListAsync();
            if (currentStatuses.Count > 0
                && XySessionLifecycle.DecideFinish(currentStatuses[0])
                == XySessionLifecycle.TransitionDisposition.AlreadyApplied)
                return;

            throw Oops.Oh("训练Session状态已变化，请刷新后重试");
        }

        // 状态已更新为 Finished，执行后续副作用（星尘结算 + 风险评估 + 反馈推送）
        session.Status = XySessionStatusEnum.Finished;
        session.EndTime = endTime;
        await AwardTrainingStardust(participant, session);
        await EvaluateEmotionLogRisk(participant, session);
        // #15：训练结束推送 Domain 非诊断化反馈（含元认知重构）
        await NotifyTrainingFeedbackAsync(participant, session);
    }

    /// <summary>
    /// 训练结束反馈：Stroop / N-back / 点探测走元认知重构文案，其余走通用训练反馈。
    /// 副作用仅写通知；文案一律经 <see cref="XyFeedbackGenerator"/> 纯函数生成。
    /// </summary>
    private async Task NotifyTrainingFeedbackAsync(XyParticipant participant, XyTrainingSession session)
    {
        var total = Math.Max(0, session.TotalTrialsCount);
        var correct = Math.Max(0, session.CorrectTrialsCount);
        var completionRate = total == 0 ? 0d : Math.Min(1d, (double)correct / total);

        double? previousAvgRt = null;
        var previous = await _sessionRep.AsQueryable()
            .Where(u =>
                u.ParticipantId == participant.Id &&
                u.Id != session.Id &&
                u.Status == XySessionStatusEnum.Finished &&
                u.TaskType == session.TaskType)
            .OrderByDescending(u => u.EndTime ?? u.StartTime)
            .Select(u => new { u.AverageReactionTime })
            .Take(1)
            .ToListAsync();
        if (previous.Count > 0 && previous[0].AverageReactionTime > 0)
            previousAvgRt = (double)previous[0].AverageReactionTime;

        var avgRtMs = (double)session.AverageReactionTime;
        var useMeta = session.TaskType is XyTaskTypeEnum.NBack or XyTaskTypeEnum.EmotionalStroop
            or XyTaskTypeEnum.DotProbe;
        // 抗干扰率近似用正确率；注意切换稳定性：反应时较上次未显著变差
        var attentionStable = !previousAvgRt.HasValue
            || avgRtMs <= previousAvgRt.Value + 50;
        var feedback = useMeta
            ? XyFeedbackGenerator.MetacognitiveRestructuring(completionRate, attentionStable)
            : XyFeedbackGenerator.TrainingFeedback(completionRate, avgRtMs, previousAvgRt);

        if (!XyFeedbackGenerator.IsCompliant(feedback)) return;

        await _notificationRep.InsertAsync(new XyNotification
        {
            UserId = participant.UserId,
            Title = "训练反馈",
            Content = feedback,
            IsRead = false
        });
    }

    /// <summary>
    /// 训练完成后的星尘结算：正向奖励与漏训衰减都落入积分流水，规则由 xy_point_rule 承载。
    ///
    /// 星尘结算不变量（BLUE.MD）：
    /// - 奖励与衰减在一次 TrainingRewardDecision 中给出
    /// - 当日已发放过奖励不再重复衰减
    /// - 衰减只在"恢复训练"时结算（连续中断后首次完成训练触发）
    /// </summary>
    private async Task AwardTrainingStardust(XyParticipant participant, XyTrainingSession session)
    {
        // 幂等检查：同一 Session 已发放过奖励则跳过（防止 FinishSession 重试重复结算）
        var hasRewardLedger = await _pointLedgerRep.IsAnyAsync(u =>
            u.ParticipantId == participant.Id &&
            u.SourceType == XyStardustPolicy.TrainingSessionSourceType &&
            u.SourceId == session.Id);
        if (hasRewardLedger) return;

        // 计算当日已发放的奖励积分（用于判定日上限）
        var completionTime = session.EndTime ?? DateTime.Now;
        var completionDate = DateOnly.FromDateTime(completionTime);
        var dayStart = completionDate.ToDateTime(TimeOnly.MinValue);
        var nextDay = dayStart.AddDays(1);
        var pointsAwardedToday = await _pointLedgerRep.AsQueryable()
            .Where(u =>
                u.ParticipantId == participant.Id &&
                u.SourceType == XyStardustPolicy.TrainingSessionSourceType &&
                u.CreateTime >= dayStart &&
                u.CreateTime < nextDay)
            .SumAsync(u => u.Points);

        // 获取历史完成训练的日期列表（用于计算漏训天数 → 衰减积分）
        var finishedTimes = await _sessionRep.AsQueryable()
            .Where(u =>
                u.ParticipantId == participant.Id &&
                u.Id != session.Id &&
                u.Status == XySessionStatusEnum.Finished &&
                u.EndTime != null &&
                u.EndTime.Value < dayStart)
            .Select(u => u.EndTime)
            .ToListAsync();
        var previousFinishedDates = finishedTimes
            .Where(u => u.HasValue)
            .Select(u => DateOnly.FromDateTime(u.Value))
            .Distinct()
            .ToList();

        // 从配置表 xy_point_rule 读取规则（配置表驱动，非硬编码）
        var rules = await _pointRuleRep.AsQueryable()
            .Where(u => u.Code == XyStardustPolicy.DailyTrainingRuleCode || u.Code == XyStardustPolicy.StardustDecayRuleCode)
            .ToListAsync();
        var dailyRule = rules.FirstOrDefault(u => u.Code == XyStardustPolicy.DailyTrainingRuleCode);
        var decayRule = rules.FirstOrDefault(u => u.Code == XyStardustPolicy.StardustDecayRuleCode);
        // 规则缺失时使用默认值（XyStardustPolicy 纯函数中的常量）
        var dailyPoints = ResolveRulePoints(dailyRule, XyStardustPolicy.DefaultDailyTrainingPoints);
        var dailyLimit = ResolveRuleLimit(dailyRule, XyStardustPolicy.DefaultDailyTrainingLimit);
        var decayPerMissedDay = ResolveRulePoints(decayRule, XyStardustPolicy.DefaultDecayPerMissedDay);
        var maxDecayPoints = ResolveRuleLimit(decayRule, XyStardustPolicy.DefaultMaxDecayPoints);

        // 调用纯函数 XyStardustPolicy.DecideTrainingCompletionReward 计算结算决策
        // 输入：完成日期、历史完成日期、当日已发放积分、日奖励、日上限、日衰减、衰减上限
        // 输出：RewardPoints（正向奖励）、DecayPoints（漏训衰减，负数）、MissedDays（漏训天数）
        var decision = XyStardustPolicy.DecideTrainingCompletionReward(
            completionDate,
            previousFinishedDates,
            Math.Max(0, pointsAwardedToday),
            dailyPoints,
            dailyLimit,
            decayPerMissedDay,
            maxDecayPoints);

        // 写入积分流水（奖励和衰减分别记录，便于审计追溯）
        var ledgers = new List<XyPointLedger>();
        if (decision.RewardPoints != 0)
        {
            ledgers.Add(new XyPointLedger
            {
                ParticipantId = participant.Id,
                Points = decision.RewardPoints,
                SourceType = XyStardustPolicy.TrainingSessionSourceType,
                SourceId = session.Id
            });
        }

        if (decision.DecayPoints != 0)
        {
            ledgers.Add(new XyPointLedger
            {
                ParticipantId = participant.Id,
                Points = decision.DecayPoints,
                SourceType = XyStardustPolicy.StardustDecaySourceType,
                SourceId = session.Id
            });
        }

        if (ledgers.Count > 0)
            await _pointLedgerRep.InsertRangeAsync(ledgers);

        // 衰减时推送友好提醒（非诊断化文案，鼓励保持规律训练）
        if (decision.DecayPoints < 0)
        {
            await _notificationRep.InsertAsync(new XyNotification
            {
                UserId = participant.UserId,
                Title = "星尘连续训练提醒",
                Content = $"你已恢复今日训练。因连续中断 {decision.MissedDays} 天，本次触发星尘衰减 {Math.Abs(decision.DecayPoints)} 点；保持规律训练可避免后续衰减。",
                IsRead = false
            });
        }
    }

    private static int ResolveRulePoints(XyPointRule rule, int defaultPoints)
    {
        if (rule == null) return defaultPoints;
        if (!rule.IsEnabled) return 0;
        return Math.Max(0, rule.Points);
    }

    private static int ResolveRuleLimit(XyPointRule rule, int defaultLimit)
    {
        if (rule == null) return defaultLimit;
        if (!rule.IsEnabled) return 0;
        return rule.DailyLimit > 0 ? rule.DailyLimit : defaultLimit;
    }

    private async Task EvaluateEmotionLogRisk(XyParticipant participant, XyTrainingSession session)
    {
        if (session.TaskType != XyTaskTypeEnum.EmotionLog) return;

        var trials = await _trialRep.AsQueryable()
            .Where(u => u.SessionId == session.Id)
            .Select(u => new { u.StimulusContent, u.StimulusPayloadJson })
            .ToListAsync();
        if (trials.Count == 0) return;

        var text = string.Join("\n", trials.Select(u => $"{u.StimulusContent}\n{ExtractEmotionNote(u.StimulusPayloadJson)}"));
        var decision = XyEmotionRiskPolicy.Evaluate(text);

        // 并联 AR(1) 情绪惯性（BLUE.MD 10B 补丁 F）：不替换静态词表规则，仅可能抬高等级
        var riskLevel = decision.RiskLevel;
        var dynamicsReason = string.Empty;
        var (todayStress, recentSeries) = await LoadStressSeries(participant.Id);
        // 将本次日志压力并入序列尾部再分析（时序正序，末位当日）
        var seriesForDynamics = recentSeries.Count > 0
            ? recentSeries.Concat([todayStress > 0 ? todayStress : ExtractMoodStress(trials[0].StimulusPayloadJson)]).ToList()
            : [ExtractMoodStress(trials[0].StimulusPayloadJson)];
        var dynamics = XyAffectiveDynamics.Analyze(seriesForDynamics);
        if (dynamics.HasEnoughData
            && (dynamics.Inertia >= XyAffectiveDynamics.HighInertiaThreshold
                || dynamics.BaselineOffsetZ >= XyAffectiveDynamics.BaselineShiftZThreshold))
        {
            if (riskLevel < XyRiskLevelEnum.Orange)
                riskLevel = XyRiskLevelEnum.Orange;
            dynamicsReason = $"；情绪惯性ρ={dynamics.Inertia:F2}，基线偏移z={dynamics.BaselineOffsetZ:F2}";
        }

        if (!decision.IsTriggered && string.IsNullOrEmpty(dynamicsReason)) return;

        var reason = decision.IsTriggered
            ? $"情绪日志触发风险词预警：{string.Join("、", decision.MatchedWords)}；SessionId={session.Id}{dynamicsReason}"
            : $"情绪日志时序动力学关注：SessionId={session.Id}{dynamicsReason}";
        var exists = await _riskAlertRep.IsAnyAsync(u =>
            u.ParticipantId == participant.Id &&
            u.TriggerReason.Contains($"SessionId={session.Id}"));
        if (exists) return;

        var alert = await _riskAlertRep.AsInsertable(new XyRiskAlert
        {
            ParticipantId = participant.Id,
            RuleId = null,
            RiskLevel = riskLevel,
            TriggerReason = reason,
            Status = XyReviewStatusEnum.Pending,
            TriggerTime = DateTime.Now
        }).ExecuteReturnEntityAsync();

        if (participant.RiskLevel < riskLevel)
        {
            participant.RiskLevel = riskLevel;
            await _participantRep.AsUpdateable(participant).UpdateColumns(u => u.RiskLevel).ExecuteCommandAsync();
        }

        await _auditRep.InsertAsync(new XyAuditEvent
        {
            UserId = _userManager.UserId,
            ParticipantId = participant.Id,
            ProjectId = participant.ProjectId,
            Action = "EmotionLogRiskTriggered",
            Summary = reason,
            EventTime = DateTime.Now
        });

        await PublishRiskAlert(participant, alert);
    }

    // ---- G1/G3 接线辅助：Session 令牌、难度推荐、压力序列、对照阅读参数 ----

    // Session 令牌缓存前缀：令牌与 Session 一一对应，作为 Trial 上报验签密钥
    private const string SessionTokenCachePrefix = "xy:sess:token:";
    // 覆盖 2 小时合法训练窗口 + 前端 24 小时补传 TTL，并保留 1 小时时钟/队列余量。
    private static readonly TimeSpan SessionTokenLifetime =
        XySessionLifecycle.DefaultOrphanThreshold + TimeSpan.FromHours(25);

    private static byte[] ResolveSessionHmacKey()
    {
        var secret = Environment.GetEnvironmentVariable("XINYI_SESSION_HMAC_KEY");
        if (string.IsNullOrWhiteSpace(secret))
            secret = Environment.GetEnvironmentVariable("XINYI_EXPORT_AES_KEY");
        if (string.IsNullOrWhiteSpace(secret))
            secret = "XinYi-Stateless-Session-Hmac-Fallback-Key-v1";
        return SHA256.HashData(Encoding.UTF8.GetBytes(secret));
    }

    private static string DeriveStatelessSessionToken(long sessionId, long userId, DateTime startTime)
    {
        var payload = $"{sessionId}:{userId}:{startTime.ToUniversalTime():yyyyMMddHHmmss}";
        var mac = HMACSHA256.HashData(ResolveSessionHmacKey(), Encoding.UTF8.GetBytes(payload));
        return Convert.ToHexString(mac).ToLowerInvariant();
    }

    /// <summary>无状态派生并缓存当次 Session HMAC 令牌，容器重启或多节点扩容下离线补传依然可验签。</summary>
    private string IssueSessionToken(long sessionId, DateTime startTime)
    {
        var token = DeriveStatelessSessionToken(sessionId, _userManager.UserId, startTime);
        _sysCacheService.Set($"{SessionTokenCachePrefix}{sessionId}", token, SessionTokenLifetime);
        return token;
    }

    /// <summary>
    /// Trial 完整性验签：缺签、令牌过期、签名不匹配均 Fail Fast。
    /// 优先命中缓存，缓存缺失时在 27 小时合法补传窗口内按无状态 HMAC 重建令牌。
    /// </summary>
    private async Task EnsureTrialIntegrityAsync(
        XyTrainingSessionUploadInput input,
        XyParticipant participant,
        XyTrainingSession session)
    {
        var token = _sysCacheService.Get<string>($"{SessionTokenCachePrefix}{input.SessionId}");
        if (string.IsNullOrWhiteSpace(token)
            && (DateTime.UtcNow - session.StartTime.ToUniversalTime()) <= SessionTokenLifetime)
        {
            token = DeriveStatelessSessionToken(session.Id, participant.UserId, session.StartTime);
        }
        string violationReason;
        // Fail Fast 分支链：缺签 → 令牌缺失/过期 → 签名不匹配，任一违反即拒收
        if (string.IsNullOrWhiteSpace(input.IntegritySignature))
        {
            violationReason = "缺少完整性签名";
        }
        else if (string.IsNullOrWhiteSpace(token))
        {
            violationReason = "会话令牌缺失或已失效";
        }
        else
        {
            // 把上报 Trial 规整为领域摘要值对象，验签前不信任任何前端数值
            var digests = (input.Trials ?? [])
                .Select(t => new XyTrialIntegrity.TrialDigest(
                    t.TrialIndex,
                    t.ReactionTimeMs,
                    t.IsCorrect,
                    IsTimeout: t.IsTimeout,
                    IsFocusLost: t.IsFocusLost,
                    IsVisibilityHidden: t.IsVisibilityHidden,
                    IsFullscreenExit: t.IsFullscreenExit,
                    IsLongFrame: t.IsLongFrame,
                    IsValidTrial: t.IsValidTrial,
                    DifficultyLevel: t.DifficultyLevel ?? string.Empty))
                .ToList();

            // HMAC-SHA256 完整性校验由 Domain 纯函数执行：全部 Trial 摘要 + 计数 + 令牌重算签名
            var verified = XyTrialIntegrity.Verify(
                token,
                input.SessionId,
                input.TotalTrialsCount,
                input.CorrectTrialsCount,
                digests,
                input.IntegritySignature);
            if (verified) return;
            violationReason = "签名不匹配";
        }

        // 拒收必留痕：完整性违反一律落审计，证据独立于业务事务
        var audit = new XyAuditEvent
        {
            UserId = _userManager.UserId,
            ParticipantId = participant.Id,
            ProjectId = session.ProjectId,
            Action = XyTrialIntegrity.ViolationAuditAction,
            Summary = $"Session {input.SessionId} Trial 上报完整性校验失败：{violationReason}",
            EventTime = DateTime.Now
        };

        // Upload 外层 UnitOfWork 会因 Fail Fast 回滚；SQLite 为单写锁，先显式回滚外层事务再开独立连接落审计，防止同连接自死锁。
        if (_auditRep.Context.CurrentConnectionConfig.DbType == SqlSugar.DbType.Sqlite)
            await _auditRep.Context.AsTenant().RollbackTranAsync();
        using var auditDb = _auditRep.Context.CopyNew();
        await auditDb.Insertable(audit).ExecuteCommandAsync();
        throw Oops.Oh("训练数据完整性校验未通过，已拒收本次上报。");
    }

    /// <summary>为本次 Session 计算难度推荐：查历史 → Domain 纯函数。</summary>
    private async Task<XyDifficultyRecommender.Recommendation> BuildDifficultyRecommendation(
        XyParticipant participant,
        XyTrainingTask task)
    {
        // 难度推荐输入：仅取已最终完成且含有效 Trial 的最近 6 场历史，口径与自适应规则一致
        var recentSessions = await _sessionRep.AsQueryable()
            .Where(u =>
                u.ParticipantId == participant.Id
                && u.TaskType == task.TaskType
                && u.Status == XySessionStatusEnum.Finished
                && u.TotalTrialsCount > 0)
            .OrderBy(u => u.CreateTime, OrderByType.Desc)
            .Take(6)
            .ToListAsync();
        recentSessions.Reverse();

        var recentAccuracyRates = recentSessions
            .Select(u => u.TotalTrialsCount <= 0 ? 0d : (double)u.CorrectTrialsCount / u.TotalTrialsCount)
            .ToList();
        var recentResults = recentAccuracyRates.Select(r => r >= 0.6).ToList();

        // 压力序列作为安全阀输入：当日与近 7 日情绪日志压力值参与难度下压决策
        var (todayStress, recent7DayStresses) = await LoadStressSeries(participant.Id);

        // 连续失败计数：最近一场低于下调阈值即按满额计，交给各任务型纯函数决策
        const int breakThreshold = 5;
        var consecutiveFailures = recentAccuracyRates.Count > 0
            && recentAccuracyRates[^1] <= XyNBackAdaptive.DownAccuracyThreshold
            ? breakThreshold
            : 0;

        var currentLevel = ResolveCurrentLevel(task);

        // 按任务类型分派对应纯函数：全部计算无副作用，可独立单测
        return task.TaskType switch
        {
            XyTaskTypeEnum.NBack => XyDifficultyRecommender.ForNBack(
                currentLevel, recentAccuracyRates, todayStress, recent7DayStresses, consecutiveFailures, participant.RiskLevel),
            XyTaskTypeEnum.EmotionalStroop => XyDifficultyRecommender.ForStroop(
                todayStress, recent7DayStresses, consecutiveFailures, participant.RiskLevel),
            XyTaskTypeEnum.SpatialSpan => XyDifficultyRecommender.ForSpatialSpan(
                currentLevel, recentResults, consecutiveFailures),
            XyTaskTypeEnum.DigitBackward => XyDifficultyRecommender.ForDigitBackward(
                currentLevel,
                recentAccuracyRates.Count > 0 && recentAccuracyRates[^1] >= 0.6,
                CountTrailingTrue(recentResults),
                consecutiveFailures),
            _ => XyDifficultyRecommender.None(currentLevel)
        };
    }

    /// <summary>
    /// 读取当日与近 7 日情绪日志压力序列。
    /// 压力口径：mood 1~5 映射为 stress=6-mood（越高压力越大）；无数据返回空，安全阀不触发。
    /// </summary>
    private async Task<(double TodayStress, List<double> Recent7Days)> LoadStressSeries(long participantId)
    {
        var since = DateTime.Today.AddDays(-7);
        // 取近 7 日已完成的情绪日志 Session；无数据返回空序列，难度安全阀自然不触发
        var emotionSessions = await _sessionRep.AsQueryable()
            .Where(u =>
                u.ParticipantId == participantId
                && u.TaskType == XyTaskTypeEnum.EmotionLog
                && u.Status == XySessionStatusEnum.Finished
                && u.StartTime >= since)
            .OrderBy(u => u.StartTime, OrderByType.Asc)
            .Select(u => new { u.Id, u.StartTime })
            .ToListAsync();
        if (emotionSessions.Count == 0) return (0, []);

        var sessionIds = emotionSessions.Select(u => u.Id).ToList();
        // 批量取情绪 payload，避免逐 Session 查 Trial（性能口径）
        var payloads = await _trialRep.AsQueryable()
            .Where(u => sessionIds.Contains(u.SessionId))
            .Select(u => new { u.SessionId, u.StimulusPayloadJson })
            .ToListAsync();
        var payloadBySession = payloads
            .GroupBy(u => u.SessionId)
            .ToDictionary(g => g.Key, g => g.First().StimulusPayloadJson);

        var series = new List<double>();
        double today = 0;
        foreach (var s in emotionSessions)
        {
            if (!payloadBySession.TryGetValue(s.Id, out var json)) continue;
            var stress = ExtractMoodStress(json);
            series.Add(stress);
            if (s.StartTime >= DateTime.Today) today = stress;
        }

        return (today, series);
    }

    private static int ResolveCurrentLevel(XyTrainingTask task)
    {
        // 兜底难度：任务未配置参数时按任务类型给默认起点，保证 StartSession 不中断
        var fallback = task.TaskType switch
        {
            XyTaskTypeEnum.NBack => 2,
            XyTaskTypeEnum.SpatialSpan => XySpatialSpanAdaptive.MinPathLength,
            XyTaskTypeEnum.DigitBackward => 4,
            _ => 1
        };
        if (string.IsNullOrWhiteSpace(task.DifficultyRuleJson)
            && string.IsNullOrWhiteSpace(task.ParamsJson))
            return fallback;

        // 配置表驱动：优先从 DifficultyRuleJson / ParamsJson 解析难度起点，配置非法回退默认值
        try
        {
            foreach (var json in new[] { task.DifficultyRuleJson, task.ParamsJson })
            {
                if (string.IsNullOrWhiteSpace(json)) continue;
                using var doc = JsonDocument.Parse(json);
                foreach (var key in new[] { "start", "initN", "nValue", "n", "pathLength", "sequenceLength" })
                {
                    if (doc.RootElement.TryGetProperty(key, out var el) && el.TryGetInt32(out var v) && v > 0)
                        return v;
                }
            }
        }
        catch (JsonException)
        {
            // 配置非法用兜底
        }

        return fallback;
    }

    private static int CountTrailingTrue(IReadOnlyList<bool> values)
    {
        // 统计最近连续达标场次：数字倒背自适应连续进步判定使用
        var c = 0;
        for (var i = values.Count - 1; i >= 0; i--)
        {
            if (values[i]) c++;
            else break;
        }
        return c;
    }

    /// <summary>主动对照阅读：将启用对照文注入 ParamsJson（配置表驱动）。</summary>
    private async Task<string> EnrichParamsForControlReading(XyTrainingTask task, long projectId)
    {
        if (task.TaskType != XyTaskTypeEnum.ControlReading)
            return task.ParamsJson;

        // 对照阅读内容注入：仅对照任务触发，优先项目级启用内容，否则回退全局启用内容
        var content = (await _controlContentRep.AsQueryable()
            .Where(u => u.ProjectId == projectId && u.IsEnabled)
            .OrderBy(u => u.CreateTime, OrderByType.Desc)
            .Take(1)
            .ToListAsync()).FirstOrDefault();

        // 无项目级内容时回退任意启用内容（不抛异常，保证 StartSession 不中断）
        content ??= (await _controlContentRep.AsQueryable()
            .Where(u => u.IsEnabled)
            .OrderBy(u => u.CreateTime, OrderByType.Desc)
            .Take(1)
            .ToListAsync()).FirstOrDefault();

        if (content is null) return task.ParamsJson ?? "{}";

        // ParamsJson 合并注入后返回给前端，最小阅读秒数缺省 120s 保底
        try
        {
            var root = string.IsNullOrWhiteSpace(task.ParamsJson)
                ? new Dictionary<string, object>()
                : JsonSerializer.Deserialize<Dictionary<string, object>>(task.ParamsJson)
                  ?? new Dictionary<string, object>();
            root["contentId"] = content.Id;
            root["title"] = content.Title;
            root["content"] = content.Content;
            root["minReadSeconds"] = root.TryGetValue("minReadSeconds", out var m) ? m : 120;
            return JsonSerializer.Serialize(root);
        }
        // ParamsJson 非法时重建最小结构，保证对照阅读任务不被配置脏数据阻断
        catch (JsonException)
        {
            return JsonSerializer.Serialize(new
            {
                contentId = content.Id,
                title = content.Title,
                content = content.Content,
                minReadSeconds = 120
            });
        }
    }

    /// <summary>从情绪日志 payload 解析 mood → stress（1~5 映射 5~1）。</summary>
    private static double ExtractMoodStress(string payloadJson)
    {
        if (string.IsNullOrWhiteSpace(payloadJson)) return 3;
        try
        {
            using var doc = JsonDocument.Parse(payloadJson);
            if (doc.RootElement.TryGetProperty("mood", out var mood) && mood.TryGetDouble(out var m))
                return Math.Clamp(6.0 - m, 1, 5);
        }
        catch (JsonException)
        {
            // ignore
        }
        return 3;
    }

    // 情绪日志备注提取：解析失败静默返回空串，不阻断风险扫描
    private static string ExtractEmotionNote(string payloadJson)
    {
        if (string.IsNullOrWhiteSpace(payloadJson)) return string.Empty;
        try
        {
            using var doc = JsonDocument.Parse(payloadJson);
            return doc.RootElement.TryGetProperty("note", out var note) && note.ValueKind == JsonValueKind.String
                ? note.GetString() ?? string.Empty
                : string.Empty;
        }
        catch (JsonException)
        {
            return string.Empty;
        }
    }

    private async Task PublishRiskAlert(XyParticipant participant, XyRiskAlert alert)
    {
        // 收件人收敛：仅班主任/导师，无人可通知时静默跳过
        var xyClass = await _classRep.GetByIdAsync(participant.ClassId);
        var teacherUserIds = new[] { xyClass?.TeacherUserId, xyClass?.AdvisorUserId }
            .Where(u => u.HasValue && u.Value > 0)
            .Select(u => u!.Value)
            .Distinct()
            .ToList();
        if (teacherUserIds.Count == 0) return;

        // 脱敏红线：通知内容只用脱敏编号，不出现学生实名
        var title = alert.RiskLevel >= XyRiskLevelEnum.Red ? "心忆轻训红色风险预警" : "心忆轻训风险预警";
        var content = $"被试 {XyDataMasker.MaskCode(participant.ParticipantNo)} 触发{alert.RiskLevel}预警，请及时进入教师端处理。";

        await _notificationRep.InsertRangeAsync(teacherUserIds.Select(userId => new XyNotification
        {
            UserId = userId,
            Title = title,
            Content = content,
            IsRead = false
        }).ToList());

        // 双通道送达：站内通知 + 系统消息，保证教师在驾驶舱与消息中心均可见
        await _messageService.SendUsers(new MessageInput
        {
            UserIds = teacherUserIds,
            Title = title,
            MessageType = alert.RiskLevel >= XyRiskLevelEnum.Red ? MessageTypeEnum.Error : MessageTypeEnum.Warning,
            Message = content,
            SendUserId = _userManager.UserId.ToString(),
            SendUserName = "心忆轻训",
            SendTime = DateTime.Now
        });
    }
}
