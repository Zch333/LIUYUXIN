using Admin.NET.Core.Service;
using Furion.FriendlyException;
using Mapster;
using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 学生端账户与今日待办协作服务。无 HTTP 路由；由 ClientAppService 门面委托。
/// Me / Today / TodayPlan / GrowthSummary / MyReport / ClientRanking / SubmitDataRequest / Notification。
/// </summary>
public sealed class ClientAccountService : ITransient
{
    private readonly ClientGateService _gate;
    private readonly ClientTrainingPlanResolver _planResolver;
    private readonly UserManager _userManager;
    private readonly SqlSugarRepository<XyParticipant> _participantRep;
    private readonly SqlSugarRepository<XyTrainingSession> _sessionRep;
    private readonly SqlSugarRepository<XyScale> _scaleRep;
    private readonly SqlSugarRepository<XyScaleResponse> _scaleResponseRep;
    private readonly SqlSugarRepository<XyPointLedger> _pointLedgerRep;
    private readonly SqlSugarRepository<XyDataRequest> _dataRequestRep;
    private readonly SqlSugarRepository<XyReport> _reportRep;
    private readonly SqlSugarRepository<XyAuditEvent> _auditRep;
    private readonly SqlSugarRepository<XyNotification> _notificationRep;
    private readonly SqlSugarRepository<XyHrvRecord> _hrvRep;

    public ClientAccountService(
        ClientGateService gate,
        ClientTrainingPlanResolver planResolver,
        UserManager userManager,
        SqlSugarRepository<XyParticipant> participantRep,
        SqlSugarRepository<XyTrainingSession> sessionRep,
        SqlSugarRepository<XyScale> scaleRep,
        SqlSugarRepository<XyScaleResponse> scaleResponseRep,
        SqlSugarRepository<XyPointLedger> pointLedgerRep,
        SqlSugarRepository<XyDataRequest> dataRequestRep,
        SqlSugarRepository<XyReport> reportRep,
        SqlSugarRepository<XyAuditEvent> auditRep,
        SqlSugarRepository<XyNotification> notificationRep,
        SqlSugarRepository<XyHrvRecord> hrvRep)
    {
        _gate = gate;
        _planResolver = planResolver;
        _userManager = userManager;
        _participantRep = participantRep;
        _sessionRep = sessionRep;
        _scaleRep = scaleRep;
        _scaleResponseRep = scaleResponseRep;
        _pointLedgerRep = pointLedgerRep;
        _dataRequestRep = dataRequestRep;
        _reportRep = reportRep;
        _auditRep = auditRep;
        _notificationRep = notificationRep;
        _hrvRep = hrvRep;
    }

    /// <summary>
    /// 获取当前登录学生的基本账户和被试档案详情。
    /// </summary>
    public async Task<XyClientMeOutput> Me()
    {
        var participant = await _gate.RequireStudentAccess();
        return new XyClientMeOutput
        {
            UserId = _userManager.UserId,
            Account = _userManager.Account,
            RealName = _userManager.RealName,
            Participant = participant.Adapt<XyParticipantOutput>()
        };
    }

    /// <summary>
    /// 获取今日任务待办状态（知情签署、设备测试、今日训练进度、危机分级提醒）。
    /// 性能 B：计划解析批量 SQL；门控四路读 WhenAll 并行。
    /// </summary>
    public async Task<XyTodayOutput> Today()
    {
        var participant = await _gate.RequireStudentAccess();
        var today = DateTime.Today;
        var userId = _userManager.UserId;

        var task = await _planResolver.ResolveTodayTaskAsync(participant, today);

        // SqlSugar Scoped 连接不支持同连接并发 Task.WhenAll，顺次执行避免并发异常
        var finishedQuery = _sessionRep.AsQueryable().ClearFilter()
            .Where(u => u.ParticipantId == participant.Id && u.StartTime >= today && u.Status == XySessionStatusEnum.Finished);
        if (task != null) finishedQuery = finishedQuery.Where(u => u.TaskId == task.Id);

        var finished = await finishedQuery.AnyAsync();
        var deviceChecked = await _auditRep.AsQueryable().ClearFilter()
            .AnyAsync(u => u.UserId == userId && u.Action == "DeviceCheck" && u.EventTime >= today);
        var hasT0ScaleTodo = !await _scaleResponseRep.AsQueryable().ClearFilter()
            .AnyAsync(u => u.ParticipantId == participant.Id && u.TimePoint == XyScaleTimePointEnum.T0);
        var hrvRecorded = await _hrvRep.AsQueryable().ClearFilter()
            .AnyAsync(u => u.ParticipantId == participant.Id);

        // 训练负荷动态安全阀（申报书 3.4.2）：近 3 次训练正确率 + 近 3 次 SAI-C 得分
        var recentSessions = await _sessionRep.AsQueryable().ClearFilter()
            .Where(u => u.ParticipantId == participant.Id && !u.IsDelete && u.Status == XySessionStatusEnum.Finished && u.TotalTrialsCount > 0)
            .OrderByDescending(u => u.EndTime)
            .Take(3)
            .Select(u => new { u.CorrectTrialsCount, u.TotalTrialsCount })
            .ToListAsync();
        recentSessions.Reverse();
        var recentAccuracies = recentSessions
            .Select(u => (double)u.CorrectTrialsCount / Math.Max(1, u.TotalTrialsCount))
            .ToList();

        var saicScaleIds = await _scaleRep.AsQueryable().ClearFilter()
            .Where(u => !u.IsDelete && u.Code != null && u.Code.Contains("SAI-C"))
            .Select(u => u.Id)
            .ToListAsync();
        var recentSaicScores = saicScaleIds.Count == 0
            ? new List<decimal>()
            : await _scaleResponseRep.AsQueryable().ClearFilter()
                .Where(u => u.ParticipantId == participant.Id && !u.IsDelete && saicScaleIds.Contains(u.ScaleId))
                .OrderByDescending(u => u.SubmittedTime)
                .Take(3)
                .Select(u => u.TotalScore)
                .ToListAsync();
        recentSaicScores.Reverse();

        var restRecommendation = XyEmotionSafetyValve.EvaluateRestDayRecommendation(recentAccuracies, recentSaicScores);

        var gatingStep = XyConsentGating.ResolveGatingStep(
            participant.Status, participant.ConsentStatus, participant.GuardianConsentStatus,
            participant.IsMinor, participant.RiskLevel, deviceChecked, hasT0ScaleTodo, finished);

        return new XyTodayOutput
        {
            ConsentStatus = participant.ConsentStatus,
            DeviceChecked = deviceChecked,
            HasT0ScaleTodo = hasT0ScaleTodo,
            TodayTrainingFinished = finished,
            CurrentStage = participant.Status.ToString(),
            GatingStep = gatingStep,
            TrainingTask = task == null ? null : new XyTrainingTaskOutput
            {
                TaskId = task.Id,
                TaskName = task.Name,
                TaskType = task.TaskType,
                Version = task.Version,
                ParamsJson = task.ParamsJson,
                DifficultyRuleJson = task.DifficultyRuleJson
            },
            GentleReminder = restRecommendation.ShouldRest
                ? restRecommendation.Message
                : XyFeedbackGenerator.TodayReminder(gatingStep),
            HrvRecorded = hrvRecorded,
            RestDayRecommended = restRecommendation.ShouldRest,
            RestDayReason = restRecommendation.Reason,
            RestDayMessage = restRecommendation.Message
        };
    }

    /// <summary>
    /// 获取今日训练计划（直接委托至今日任务状态查询接口）。
    /// </summary>
    public Task<XyTodayOutput> TodayPlan()
    {
        // 委托调用今日综合待办接口，保持接口逻辑一致性
        return Today();
    }

    /// <summary>
    /// 获取当前被试的个人成长摘要与训练累积统计数据（积分、完成Session、周完成率等）。
    /// </summary>
    public async Task<object> GrowthSummary()
    {
        // 学生端个人视图：仅限当前登录学生本人数据，防止跨被试数据泄露
        var participant = await _gate.RequireStudentAccess();

        // SqlSugar Scoped 连接顺次执行，避免同连接并发冲突
        var ledgerGroups = await _pointLedgerRep.AsQueryable().ClearFilter()
            .Where(u => u.ParticipantId == participant.Id && !u.IsDelete)
            .GroupBy(u => u.SourceType)
            .Select(u => new { u.SourceType, Points = SqlFunc.AggregateSum(u.Points) })
            .ToListAsync();
        var finishedTimes = await _sessionRep.AsQueryable().ClearFilter()
            .Where(u => u.ParticipantId == participant.Id && !u.IsDelete && u.Status == XySessionStatusEnum.Finished)
            .Select(u => u.EndTime)
            .ToListAsync();
        var points = ledgerGroups.Sum(u => u.Points);
        var decayedPoints = ledgerGroups
            .Where(u => u.SourceType == XyStardustPolicy.StardustDecaySourceType)
            .Sum(u => u.Points);

        var sessions = finishedTimes.Count;
        var finishedDates = finishedTimes
            .Where(u => u.HasValue)
            .Select(u => DateOnly.FromDateTime(u.Value))
            .Distinct()
            .ToList();
        // 连续/漏训天数由 XyStardustPolicy 纯函数计算，与星尘奖励决策共享同一口径
        var today = DateOnly.FromDateTime(DateTime.Today);
        var currentStreakDays = XyStardustPolicy.CountCurrentStreak(finishedDates, today);
        var lastFinishedDate = finishedDates.OrderBy(u => u).LastOrDefault();
        var missedTrainingDays = lastFinishedDate == default
            ? 0
            : Math.Max(0, today.DayNumber - lastFinishedDate.DayNumber - 1);
        var weekStart = today.AddDays(-6);
        var weeklyFinishedDays = finishedDates.Count(u => u >= weekStart && u <= today);

        // 非诊断化红线：反馈文案限定自我观察，不含任何临床诊断性表述
        return new
        {
            points,
            decayedPoints = Math.Abs(decayedPoints),
            finishedSessions = sessions,
            currentStreakDays,
            missedTrainingDays,
            weeklyCompletionRate = Math.Round(weeklyFinishedDays / 7m, 4),
            message = "成长反馈仅用于自我观察，不构成诊断结论。"
        };
    }

    /// <summary>
    /// 获取最新的个人训练或心理报告信息。
    /// </summary>
    public async Task<object> MyReport()
    {
        var participant = await _gate.RequireStudentAccess();

        // 报告口径：仅统计已最终完成（Finished）的 Session；独立构造聚合查询避免 SqlSugar Queryable 状态污染，并将 7 次串行读合并为 3 路并行
        var weekStart = DateTime.Today.AddDays(-6);
        var statsTask = _sessionRep.AsQueryable().ClearFilter()
            .Where(u => u.ParticipantId == participant.Id && !u.IsDelete && u.Status == XySessionStatusEnum.Finished)
            .Select(u => new
            {
                TotalSessions = SqlFunc.AggregateCount(u.Id),
                TotalTrials = SqlFunc.AggregateSum(u.TotalTrialsCount),
                CorrectTrials = SqlFunc.AggregateSum(u.CorrectTrialsCount),
                AvgRt = SqlFunc.AggregateAvg(u.AverageReactionTime),
                LastTime = SqlFunc.AggregateMax(u.EndTime ?? u.StartTime)
            })
            .FirstAsync();
        var weeklyTask = _sessionRep.AsQueryable().ClearFilter()
            .Where(u => u.ParticipantId == participant.Id && !u.IsDelete && u.Status == XySessionStatusEnum.Finished && u.StartTime >= weekStart)
            .CountAsync();
        var latestRowsTask = _reportRep.AsQueryable().ClearFilter()
            .Where(u => u.ParticipantId == participant.Id && !u.IsDelete)
            .OrderByDescending(u => u.CreateTime)
            .Take(1)
            .ToListAsync();
        await Task.WhenAll(statsTask, weeklyTask, latestRowsTask);

        var stats = await statsTask;
        var totalSessions = stats?.TotalSessions ?? 0;
        var weeklySessions = await weeklyTask;
        var lastTrainingTime = totalSessions == 0 ? (DateTime?)null : stats?.LastTime;
        var totalTrials = totalSessions == 0 ? 0 : (stats?.TotalTrials ?? 0);
        var correctTrials = totalSessions == 0 ? 0 : (stats?.CorrectTrials ?? 0);
        var averageReactionTime = totalSessions == 0 ? 0m : (stats?.AvgRt ?? 0m);
        var latestRows = await latestRowsTask;
        var latest = latestRows.Count > 0 ? latestRows[0] : null;
        var averageAccuracy = totalTrials == 0 ? 0d : (double)correctTrials / totalTrials;
        // 完成率按「本周 / 近 7 天」粗估：有周会话则用周会话占比上限 1.0，否则用总体准确率作温和建议输入
        var weeklyCompletionRate = totalSessions == 0 ? 0d : Math.Min(1d, weeklySessions / 7d);
        // 合规兜底：建议文案未通过合规检查时降级为通用免责声明（非诊断化红线）
        var suggestion = XyFeedbackGenerator.ReportSuggestion(weeklyCompletionRate, participant.RiskLevel);
        if (!XyFeedbackGenerator.IsCompliant(suggestion))
            suggestion = XyFeedbackGenerator.Disclaimer();

        return latest == null
            ? new
            {
                reportType = "Weekly",
                reportJson = string.Empty,
                suggestion,
                disclaimer = XyFeedbackGenerator.Disclaimer(),
                totalSessions,
                weeklySessions,
                lastTrainingTime,
                averageAccuracy = Math.Round((decimal)averageAccuracy, 4),
                averageReactionTime
            }
            : new
            {
                reportType = latest.ReportType,
                reportJson = latest.ReportJson,
                suggestion,
                disclaimer = XyFeedbackGenerator.Disclaimer(),
                totalSessions,
                weeklySessions,
                lastTrainingTime,
                averageAccuracy = Math.Round((decimal)averageAccuracy, 4),
                averageReactionTime
            };
    }

    /// <summary>
    /// 获取学生端可见的匿名排行榜。仅限定在当前被试的班级/项目范围内，不复用运营端权限。
    /// </summary>
    public async Task<List<object>> ClientRanking()
    {
        var participant = await _gate.RequireStudentAccess();
        // P1：ClearFilter + 项目/班级范围（匿名榜仅展示聚合，不暴露 PII）
        var peers = await _participantRep.AsQueryable().ClearFilter()
            .Where(u => u.IsDelete == false && u.ProjectId == participant.ProjectId)
            .WhereIF(participant.ClassId > 0, u => u.ClassId == participant.ClassId)
            .Select(u => new { u.Id })
            .ToListAsync();
        if (peers.Count == 0) return new List<object>();

        var peerIds = peers.Select(u => u.Id).ToList();
        // 积分与完成场次在数据库侧分组聚合，榜单只回传数值，不回传姓名等可识别信息
        var pointRows = await _pointLedgerRep.AsQueryable().ClearFilter()
            .Where(u => peerIds.Contains(u.ParticipantId))
            .GroupBy(u => u.ParticipantId)
            .Select(u => new { u.ParticipantId, Points = SqlFunc.AggregateSum(u.Points) })
            .ToListAsync();
        var sessionRows = await _sessionRep.AsQueryable().ClearFilter()
            .Where(u => peerIds.Contains(u.ParticipantId) && u.Status == XySessionStatusEnum.Finished)
            .GroupBy(u => u.ParticipantId)
            .Select(u => new { u.ParticipantId, FinishedSessions = SqlFunc.AggregateCount(u.Id) })
            .ToListAsync();

        var pointMap = pointRows.ToDictionary(u => u.ParticipantId, u => u.Points);
        var sessionMap = sessionRows.ToDictionary(u => u.ParticipantId, u => u.FinishedSessions);
        return peers
            .Select(u => new
            {
                ParticipantId = u.Id,
                Points = pointMap.TryGetValue(u.Id, out var points) ? points : 0,
                FinishedSessions = sessionMap.TryGetValue(u.Id, out var sessions) ? sessions : 0
            })
            // 榜单截断 20 名，控制匿名聚合数据的暴露范围
            .OrderByDescending(u => u.Points)
            .ThenByDescending(u => u.FinishedSessions)
            .ThenBy(u => u.ParticipantId)
            .Take(20)
            // 匿名化展示：仅以同学序号作展示名，学生端不暴露真实姓名
            .Select((u, index) => (object)new
            {
                rank = index + 1,
                displayName = XyStardustCatalog.FormatAnonymousExplorerName(index + 1),
                points = u.Points,
                finishedSessions = u.FinishedSessions,
                isCurrent = u.ParticipantId == participant.Id
            })
            .ToList();
    }

    /// <summary>
    /// 提交个人数据导出或销毁的合规申请（遵循数据主权与合规控制）。
    /// </summary>
    public async Task<long> SubmitDataRequest(XyDataRequestInput input)
    {
        if (input == null || !Enum.IsDefined(typeof(XyDataRequestTypeEnum), input.RequestType))
            throw Oops.Oh("不支持的数据申请类型");

        var reason = (input.Reason ?? string.Empty).Trim();
        if (reason.Length > 512)
            throw Oops.Oh("申请原因不能超过 512 个字符");

        var participant = await _gate.RequireStudentAccess();

        // 防连点/重复提交：同类型已有待审或处理中申请时拒绝重复创建
        var hasInFlight = await _dataRequestRep.AsQueryable().ClearFilter()
            .Where(u => !u.IsDelete
                && u.ParticipantId == participant.Id
                && u.RequestType == input.RequestType
                && (u.Status == XyReviewStatusEnum.Pending || u.Status == XyReviewStatusEnum.Processing))
            .AnyAsync();
        if (hasInFlight)
            throw Oops.Oh("您已有同类型正在处理中的申请，请等待审核完成");

        // 插入一条待审核 (Pending) 的合规数据生命周期操作请求
        var newEntity = await _dataRequestRep.AsInsertable(new XyDataRequest
        {
            ParticipantId = participant.Id,
            RequestType = input.RequestType,
            Reason = reason,
            Status = XyReviewStatusEnum.Pending
        }).ExecuteReturnEntityAsync();

        return newEntity.Id;
    }

    /// <summary>
    /// 获取当前学生的消息通知列表（含未读数量）。
    /// </summary>
    public async Task<XyNotificationPageOutput> NotificationList(XyPageInput input)
    {
        input ??= new XyPageInput();
        var userId = _userManager.UserId;
        // 消息隔离：只读当前登录用户自己的消息，不存在跨用户访问面
        var page = await _notificationRep.AsQueryable().ClearFilter()
            .Where(u => u.UserId == userId && u.IsDelete == false)
            // 收件箱口径：未读优先、时间倒序分页
            .OrderBy(u => u.IsRead, OrderByType.Asc)
            .OrderBy(u => u.CreateTime, OrderByType.Desc)
            .Select(u => new XyNotificationItemOutput
            {
                Id = u.Id,
                Title = u.Title,
                Content = u.Content,
                IsRead = u.IsRead,
                CreateTime = u.CreateTime
            })
            .ToPagedListAsync(input.Page, input.PageSize);
        // 独立构建未读计数查询，避免复用已被 ToPagedListAsync 变更内部状态的 Queryable
        var unreadCount = await _notificationRep.AsQueryable().ClearFilter()
            .Where(u => u.UserId == userId && u.IsDelete == false && !u.IsRead)
            .CountAsync();
        return new XyNotificationPageOutput
        {
            Items = page.Items.ToList(),
            Total = page.Total,
            UnreadCount = unreadCount
        };
    }

    /// <summary>
    /// 标记指定消息为已读。
    /// </summary>
    public async Task ReadNotification(XyIdInput input)
    {
        var notification = await _notificationRep.AsQueryable().ClearFilter().Where(u => u.Id == input.Id && !u.IsDelete).FirstAsync()
            ?? throw Oops.Oh("消息不存在");
        // 归属校验：仅本人消息可标已读，防水平越权
        if (notification.UserId != _userManager.UserId)
            throw Oops.Oh("无权操作他人消息");
        notification.IsRead = true;
        // 只更新已读标记列，避免整行覆盖误伤其他字段
        await _notificationRep.AsUpdateable(notification).UpdateColumns(u => u.IsRead).ExecuteCommandAsync();
    }

    /// <summary>
    /// 将当前学生账号下所有未读消息一次性标记为已读。
    /// </summary>
    public async Task ReadAllNotifications()
    {
        var userId = _userManager.UserId;
        // 批量已读限定本人 + 未读 + 未删除，条件更新避免误伤已删除记录
        await _notificationRep.AsUpdateable()
            .SetColumns(u => u.IsRead == true)
            .Where(u => u.UserId == userId && !u.IsRead && !u.IsDelete)
            .ExecuteCommandAsync();
    }

    /// <summary>
    /// 获取星尘兑换商品目录、当前可用星尘余额与历史兑换记录（申报书 WP2.2.2）。
    /// </summary>
    public async Task<object> StardustRewards()
    {
        var participant = await _gate.RequireStudentAccess();
        // SqlSugar Scoped 连接不支持同连接并发 Task.WhenAll，顺次执行避免并发异常
        var balance = await _pointLedgerRep.AsQueryable().ClearFilter()
            .Where(u => u.ParticipantId == participant.Id && !u.IsDelete)
            .SumAsync(u => u.Points);
        var rawRedemptions = await _pointLedgerRep.AsQueryable().ClearFilter()
            .Where(u => u.ParticipantId == participant.Id && !u.IsDelete && u.SourceType == XyStardustCatalog.RedeemSourceType)
            .OrderByDescending(u => u.CreateTime)
            .Take(20)
            .Select(u => new
            {
                u.Id,
                u.Points,
                u.SourceId,
                u.CreateTime
            })
            .ToListAsync();
        var redeemedCountById = rawRedemptions
            .Where(u => u.SourceId.HasValue)
            .GroupBy(u => u.SourceId!.Value)
            .ToDictionary(g => g.Key, g => g.Count());
        var redemptions = rawRedemptions.Select(u =>
        {
            var matched = u.SourceId.HasValue ? XyStardustCatalog.FindById(u.SourceId.Value) : null;
            return new
            {
                id = u.Id,
                rewardCode = matched?.Code ?? string.Empty,
                rewardName = matched?.Name ?? "历史星尘兑换项",
                category = matched?.Category ?? "星尘文创",
                points = Math.Abs(u.Points),
                sourceId = u.SourceId,
                createTime = u.CreateTime
            };
        }).ToList();
        return new
        {
            balance,
            items = XyStardustCatalog.Items.Select(item => new
            {
                id = item.Id,
                code = item.Code,
                name = item.Name,
                category = item.Category,
                costPoints = item.CostPoints,
                description = item.Description,
                canRedeem = balance >= item.CostPoints,
                redeemedCount = redeemedCountById.GetValueOrDefault(item.Id, 0)
            }).ToList(),
            redemptions
        };
    }

    /// <summary>
    /// 使用星尘兑换星球皮肤、头像框或实体文创（防透支扣减并写入合规审计日志）。
    /// </summary>
    public async Task<object> RedeemStardust(XyStardustRedeemInput input)
    {
        var reward = XyStardustCatalog.Find(input?.RewardCode)
            ?? throw Oops.Oh("兑换项不存在");
        var participant = await _gate.RequireStudentAccess();
        var balance = await _pointLedgerRep.AsQueryable().ClearFilter()
            .Where(u => u.ParticipantId == participant.Id && !u.IsDelete)
            .SumAsync(u => u.Points);
        if (balance < reward.CostPoints)
            throw Oops.Oh($"当前星尘不足（需要 {reward.CostPoints}，当前 {balance}）");

        var ledger = await _pointLedgerRep.AsInsertable(new XyPointLedger
        {
            ParticipantId = participant.Id,
            Points = -reward.CostPoints,
            SourceType = XyStardustCatalog.RedeemSourceType,
            SourceId = reward.Id
        }).ExecuteReturnEntityAsync();

        await _auditRep.InsertAsync(XyAuditWriter.CreateEvent(
            _userManager.UserId,
            "StardustRedeem",
            participant.Id,
            participant.ProjectId,
            $"星尘兑换：{reward.Name}（{reward.Code}），消耗 {reward.CostPoints} 星尘，流水Id={ledger.Id}"));

        return new
        {
            ledgerId = ledger.Id,
            rewardCode = reward.Code,
            rewardName = reward.Name,
            costPoints = reward.CostPoints,
            remainingBalance = balance - reward.CostPoints,
            message = $"已申请兑换「{reward.Name}」，实体文创将由心理委员或项目组统筹发放。"
        };
    }

    /// <summary>
    /// 生成当前学生的《个人信息处理报告》（申报书 3.4.4：知情权、存储期限与销毁承诺）。
    /// </summary>
    public async Task<XyClientPrivacyReportOutput> PrivacyReport()
    {
        var participant = await _gate.RequireStudentAccess();
        var sessionCount = await _sessionRep.AsQueryable().ClearFilter()
            .Where(u => u.ParticipantId == participant.Id && !u.IsDelete && u.Status == XySessionStatusEnum.Finished)
            .CountAsync();
        var scaleCount = await _scaleResponseRep.AsQueryable().ClearFilter()
            .Where(u => u.ParticipantId == participant.Id && !u.IsDelete)
            .CountAsync();
        var consentCount = await _auditRep.AsQueryable().ClearFilter()
            .Where(u => u.ParticipantId == participant.Id && u.Action == "ConsentSign")
            .CountAsync();
        var requestCount = await _dataRequestRep.AsQueryable().ClearFilter()
            .Where(u => u.ParticipantId == participant.Id && !u.IsDelete)
            .CountAsync();

        return new XyClientPrivacyReportOutput
        {
            EthicsApprovalNo = "SDNU2025-011-PSY",
            SupportHotline = "0531-86180038",
            ParticipantNo = participant.ParticipantNo,
            DataMinimizationSummary = "遵循最小可用原则，仅采集匿名被试编号、年级/班级、训练反应时与正确率、情绪日志及研究量表得分，不采集身份证号与家庭住址。",
            EncryptionAndDesensitization = "全站 HTTPS 传输 + JWT 鉴权；导出与研究分析采用去标识化假名与 AES-256 加密流，学生匿名排行不展示真实姓名。",
            RetentionPolicy = "研究项目结束后 90 天内自动销毁原始训练日志，仅保留脱敏聚合统计数据用于学术研究与教育改进。",
            ErasureRightsSummary = "您可随时在本页提交个人数据导出、去标识化删除或退出研究申请；删除/注销申请审核通过后 48 小时内完成清除。",
            FinishedTrainingSessions = sessionCount,
            SubmittedScaleResponses = scaleCount,
            SignedConsentRecords = consentCount,
            SubmittedDataRequests = requestCount,
            GeneratedAt = DateTime.Now
        };
    }
}
