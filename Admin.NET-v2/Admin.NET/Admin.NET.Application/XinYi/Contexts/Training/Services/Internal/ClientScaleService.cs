using System.Collections.Concurrent;
using System.Text.Json;
using Admin.NET.Core.Service;
using Furion.FriendlyException;
using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 学生端量表测评协作服务。无 HTTP 路由；由 ClientAppService 门面委托。
/// ScaleTodo / ScaleDetail / SubmitScale + 风险规则评估 + 量表计分辅助。
/// </summary>
public sealed class ClientScaleService : ITransient
{
    private readonly ClientGateService _gate;
    private readonly UserManager _userManager;
    private readonly SqlSugarRepository<XyParticipant> _participantRep;
    private readonly SqlSugarRepository<XyProject> _projectRep;
    private readonly SqlSugarRepository<XyClass> _classRep;
    private readonly SqlSugarRepository<XyScale> _scaleRep;
    private readonly SqlSugarRepository<XyScaleResponse> _scaleResponseRep;
    private readonly SqlSugarRepository<XyScaleAnswer> _scaleAnswerRep;
    private readonly SqlSugarRepository<XyScaleQuestion> _scaleQuestionRep;
    private readonly SqlSugarRepository<XyScaleOption> _scaleOptionRep;
    private readonly SqlSugarRepository<XyAuditEvent> _auditRep;
    private readonly SqlSugarRepository<XyRiskRule> _riskRuleRep;
    private readonly SqlSugarRepository<XyRiskAlert> _riskAlertRep;
    private readonly SqlSugarRepository<XyNotification> _notificationRep;
    private readonly SysMessageService _messageService;

    public ClientScaleService(
        ClientGateService gate,
        UserManager userManager,
        SqlSugarRepository<XyParticipant> participantRep,
        SqlSugarRepository<XyProject> projectRep,
        SqlSugarRepository<XyClass> classRep,
        SqlSugarRepository<XyScale> scaleRep,
        SqlSugarRepository<XyScaleResponse> scaleResponseRep,
        SqlSugarRepository<XyScaleAnswer> scaleAnswerRep,
        SqlSugarRepository<XyScaleQuestion> scaleQuestionRep,
        SqlSugarRepository<XyScaleOption> scaleOptionRep,
        SqlSugarRepository<XyAuditEvent> auditRep,
        SqlSugarRepository<XyRiskRule> riskRuleRep,
        SqlSugarRepository<XyRiskAlert> riskAlertRep,
        SqlSugarRepository<XyNotification> notificationRep,
        SysMessageService messageService)
    {
        _gate = gate;
        _userManager = userManager;
        _participantRep = participantRep;
        _projectRep = projectRep;
        _classRep = classRep;
        _scaleRep = scaleRep;
        _scaleResponseRep = scaleResponseRep;
        _scaleAnswerRep = scaleAnswerRep;
        _scaleQuestionRep = scaleQuestionRep;
        _scaleOptionRep = scaleOptionRep;
        _auditRep = auditRep;
        _riskRuleRep = riskRuleRep;
        _riskAlertRep = riskAlertRep;
        _notificationRep = notificationRep;
        _messageService = messageService;
    }

    /// <summary>
    /// 获取当前被试待完成的心理健康与认知功能测评量表列表。
    /// 时点由 Domain 纯函数 <see cref="XyScaleScheduler"/> 判定（周测可重复 + 阶段时点按训练周）。
    /// </summary>
    public async Task<List<XyClientScaleTodoOutput>> ScaleTodo()
    {
        var participant = await _gate.RequireStudentAccess();
        // 调度上下文组装业务日 + 训练周 + 项目时点配置，Domain 纯函数只消费值不读库
        var scheduleContext = await BuildScheduleContextAsync(participant);

        // 已提交记录用于判定「阶段时点终身一次 / 周测可重复」，按量表聚合时点与最近周测日期
        var submittedRows = await _scaleResponseRep.AsQueryable().ClearFilter()
            .Where(u => u.ParticipantId == participant.Id)
            .Select(u => new { u.ScaleId, u.TimePoint, u.SubmittedTime })
            .ToListAsync();
        var submittedMap = submittedRows
            .GroupBy(u => u.ScaleId)
            .ToDictionary(
                g => g.Key,
                g => (
                    TimePoints: (IReadOnlySet<XyScaleTimePointEnum>)g.Select(x => x.TimePoint).ToHashSet(),
                    LastWeekly: g.Where(x => x.TimePoint == XyScaleTimePointEnum.Weekly)
                        .Select(x => (DateOnly?)DateOnly.FromDateTime(x.SubmittedTime))
                        .DefaultIfEmpty(null)
                        .Max()));

        // 量表目录与题数为只读元数据，走 30s L1 缓存（后台增改删量表时即时失效）
        var (scales, questionCounts) = await XyMetadataCache.GetOrAddAsync(
            "xy:meta:scale:enabled_catalog",
            async () =>
            {
                var enabledScales = await _scaleRep.AsQueryable().ClearFilter()
                    .Where(u => u.IsEnabled && u.IsDelete == false)
                    .ToListAsync();
                if (enabledScales.Count == 0)
                    return (enabledScales, new Dictionary<long, int>());
                var ids = enabledScales.Select(u => u.Id).ToList();
                var counts = (await _scaleAnswerRep.Context.Queryable<XyScaleQuestion>().ClearFilter()
                        .Where(u => ids.Contains(u.ScaleId))
                        .GroupBy(u => u.ScaleId)
                        .Select(u => new { u.ScaleId, Count = SqlFunc.AggregateCount(u.Id) })
                        .ToListAsync())
                    .ToDictionary(u => u.ScaleId, u => u.Count);
                return (enabledScales, counts);
            });
        if (scales.Count == 0) return new List<XyClientScaleTodoOutput>();

        // 逐量表交 XyScaleScheduler 纯函数解析待做时点，无待做时点的量表自然过滤
        return scales
            .Select(u =>
            {
                submittedMap.TryGetValue(u.Id, out var submitted);
                var timePoint = XyScaleScheduler.ResolvePendingTimePoint(
                    participant.Status,
                    scheduleContext.Today,
                    submitted.TimePoints ?? new HashSet<XyScaleTimePointEnum>(),
                    submitted.LastWeekly,
                    scheduleContext.TrainingWeek,
                    scheduleContext.Config);
                return new { Scale = u, TimePoint = timePoint };
            })
            .Where(u => u.TimePoint.HasValue)
            .Select(u => new XyClientScaleTodoOutput
            {
                ScaleId = u.Scale.Id,
                Name = u.Scale.Name,
                Code = u.Scale.Code,
                TimePoint = u.TimePoint!.Value,
                QuestionCount = questionCounts.TryGetValue(u.Scale.Id, out var count) ? count : 0
            }).ToList();
    }

    /// <summary>
    /// 获取指定量表的题目和选项详情，供学生端逐题作答。
    /// </summary>
    public async Task<XyClientScaleDetailOutput> ScaleDetail(long id)
    {
        var participant = await _gate.RequireStudentAccess();
        return await XyMetadataCache.GetOrAddAsync($"xy:meta:scale:detail:{id}", async () =>
        {
            // 门控：量表不存在或未启用即 Fail Fast，不向学生端下发失效题目
            var scale = await _scaleRep.AsQueryable().ClearFilter()
                .Where(u => u.Id == id && u.IsDelete == false)
                .Take(1).ToListAsync();
            if (scale.Count == 0) throw Oops.Oh("量表不存在");
            if (!scale[0].IsEnabled) throw Oops.Oh("量表未启用");

            var questions = await _scaleQuestionRep.AsQueryable().ClearFilter()
                .Where(u => u.ScaleId == id)
                .OrderBy(u => u.SortNo)
                .ToListAsync();

            var questionIds = questions.Select(u => u.Id).ToList();
            var options = questionIds.Count == 0 ? new List<XyScaleOption>() :
                await _scaleOptionRep.AsQueryable().ClearFilter()
                    .Where(u => questionIds.Contains(u.QuestionId))
                    .OrderBy(u => u.SortNo)
                    .ToListAsync();
            var optionsByQuestion = options.ToLookup(o => o.QuestionId);

            return new XyClientScaleDetailOutput
            {
                ScaleId = scale[0].Id,
                Name = scale[0].Name,
                Code = scale[0].Code,
                Version = scale[0].Version,
                // 非诊断化红线：作答引导语限定训练反馈与自我观察，不构成医学诊断
                Instruction = "请根据最近一段时间的真实感受作答。本测评仅用于训练反馈和自我观察，不构成医学诊断。",
                Questions = questions.Select(q => new XyClientScaleQuestionOutput
                {
                    QuestionId = q.Id,
                    SortNo = q.SortNo,
                    QuestionText = q.QuestionText,
                    Dimension = q.Dimension,
                    Options = optionsByQuestion[q.Id].Select(o => new XyClientScaleOptionOutput
                    {
                        OptionId = o.Id,
                        OptionText = o.OptionText,
                        Score = o.Score,
                        SortNo = o.SortNo
                    }).ToList()
                }).ToList()
            };
        });
    }

    /// <summary>
    /// 被试提交心理测量量表答卷，自动计算量表总得分，并驱动被试流转阶段（如T0基线完成升级至正式训练）。
    /// UnitOfWork 由门面 HTTP 方法承载。
    /// </summary>
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> ScaleSubmitLocks = new();

    public async Task<long> SubmitScale(XyScaleSubmitInput input)
    {
        var lockKey = $"{_userManager.UserId}:{input.ScaleId}:{(int)input.TimePoint}";
        var gate = ScaleSubmitLocks.GetOrAdd(lockKey, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync();
        try
        {
            return await SubmitScaleCore(input);
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task<long> SubmitScaleCore(XyScaleSubmitInput input)
    {
        var participant = await _gate.RequireSignedParticipant();
        // 入参门控：空答卷直接 Fail Fast；身份门控要求已签署知情同意（RequireSignedParticipant）
        if (input.Answers == null || input.Answers.Count == 0) throw Oops.Oh("测评答案不能为空");

        // 锁库保护，严禁修改已封存的实验阶段数据
        await _gate.EnsureProjectWritable(participant.ProjectId);

        // 量表有效性门控：不存在或未启用一律拒收答卷
        var scaleRows = await _scaleRep.AsQueryable().ClearFilter()
            .Where(u => u.Id == input.ScaleId && u.IsDelete == false).Take(1).ToListAsync();
        if (scaleRows.Count == 0) throw Oops.Oh("量表不存在");
        var scale = scaleRows[0];
        if (!scale.IsEnabled) throw Oops.Oh("量表未启用");

        // 复用调度上下文重算该量表的待做时点，作为提交合法性的权威判定
        var scheduleContext = await BuildScheduleContextAsync(participant);
        var submittedRows = await _scaleResponseRep.AsQueryable().ClearFilter()
            .Where(u => u.ParticipantId == participant.Id && u.ScaleId == input.ScaleId)
            .Select(u => new { u.TimePoint, u.SubmittedTime })
            .ToListAsync();
        var submittedTimePoints = submittedRows.Select(u => u.TimePoint).ToHashSet();
        var lastWeekly = submittedRows
            .Where(u => u.TimePoint == XyScaleTimePointEnum.Weekly)
            .Select(u => (DateOnly?)DateOnly.FromDateTime(u.SubmittedTime))
            .DefaultIfEmpty(null)
            .Max();
        var pendingTimePoint = XyScaleScheduler.ResolvePendingTimePoint(
            participant.Status,
            scheduleContext.Today,
            submittedTimePoints,
            lastWeekly,
            scheduleContext.TrainingWeek,
            scheduleContext.Config);
        // 时点门控：提交时点必须与调度纯函数解析的待做时点一致，防止绕过调度规则补交
        if (!pendingTimePoint.HasValue || pendingTimePoint.Value != input.TimePoint)
            throw Oops.Oh("当前不在该测评时点，请刷新测评中心后重试");

        // Weekly 可重复：仅拦截「同日」重复；阶段时点（T0/T1…）仍终身一次
        if (input.TimePoint == XyScaleTimePointEnum.Weekly)
        {
            var todayStart = DateTime.Today;
            var weeklyToday = await _scaleResponseRep.IsAnyAsync(u =>
                u.ParticipantId == participant.Id &&
                u.ScaleId == input.ScaleId &&
                u.TimePoint == XyScaleTimePointEnum.Weekly &&
                u.SubmittedTime >= todayStart);
            if (weeklyToday) throw Oops.Oh("今日周测已提交，请勿重复提交");
        }
        else
        {
            // 阶段时点（T0/T1…）终身一次：存在任何历史提交即拦截
            var alreadySubmitted = await _scaleResponseRep.IsAnyAsync(u =>
                u.ParticipantId == participant.Id &&
                u.ScaleId == input.ScaleId &&
                u.TimePoint == input.TimePoint);
            if (alreadySubmitted) throw Oops.Oh("该测评在当前时间点已提交，请勿重复提交");
        }

        // 计分权威在后端：按题目选项重算得分，拒绝信任前端传入的任何得分
        var scoredAnswers = await RecalculateScaleAnswers(input.ScaleId, input.Answers);

        // 创建测评答卷主表，分值由后端按题目选项重算，拒绝信任前端传入得分。
        var response = new XyScaleResponse
        {
            ParticipantId = participant.Id,
            ScaleId = input.ScaleId,
            TimePoint = input.TimePoint,
            TotalScore = scoredAnswers.Sum(u => u.Score),
            // 时点反馈由 Domain 纯函数生成，禁止硬编码诊断性文案（#15）
            Feedback = XyFeedbackGenerator.ScaleFeedback(input.TimePoint),
            SubmittedTime = DateTime.Now
        };

        var newEntity = await _scaleResponseRep.AsInsertable(response).ExecuteReturnEntityAsync();
        var responseId = newEntity.Id;

        // 批量持久化各题的选项及得分细项
        await _scaleAnswerRep.InsertRangeAsync(scoredAnswers.Select(u => new XyScaleAnswer
        {
            ResponseId = responseId,
            QuestionId = u.QuestionId,
            OptionId = u.OptionId,
            Score = u.Score
        }).ToList());

        // 核心被试阶段状态流转驱动：若处于待基线状态，且完成提交了T0基线量表，则自动将其晋升进入正式训练阶段
        if (participant.Status == XyParticipantStatusEnum.PendingBaseline && input.TimePoint == XyScaleTimePointEnum.T0)
        {
            participant.Status = XyParticipantStatusEnum.Training;
            await _participantRep.AsUpdateable(participant).UpdateColumns(u => u.Status).ExecuteCommandAsync();
        }

        // 风险规则评估：根据量表总分检查是否触发风险规则，自动生成预警并更新被试风险等级
        await EvaluateRiskRules(participant, response.TotalScore, responseId, scoredAnswers);

        return responseId;
    }

    /// <summary>
    /// 量表提交后风险规则评估：检查启用的风险规则，按总分或逐题条件触发预警并更新被试风险等级。
    /// </summary>
    private async Task EvaluateRiskRules(XyParticipant participant, decimal totalScore, long responseId, IReadOnlyCollection<ScoredScaleAnswer> scoredAnswers)
    {
        // 风险门控：无启用规则即静默跳过，不产生噪声预警
        var rules = await _riskRuleRep.AsQueryable().Where(u => u.IsEnabled).ToListAsync();
        if (rules.Count == 0) return;

        var questionScores = BuildQuestionScoreMap(scoredAnswers);
        var maxLevel = XyRiskLevelEnum.Green;
        var triggeredRule = (XyRiskRule)null;

        // 遍历规则取命中等级最高者：多规则同时命中时按最高风险等级预警
        foreach (var rule in rules)
        {
            var conditions = XyRiskRuleEngine.ParseRuleJson(rule.RuleJson);
            if (XyRiskRuleEngine.IsHit(conditions, totalScore, questionScores) && rule.RiskLevel > maxLevel)
            {
                maxLevel = rule.RiskLevel;
                triggeredRule = rule;
            }
        }

        if (triggeredRule == null) return;

        // 创建风险预警记录
        var alert = await _riskAlertRep.AsInsertable(new XyRiskAlert
        {
            ParticipantId = participant.Id,
            RuleId = triggeredRule.Id,
            RiskLevel = maxLevel,
            TriggerReason = $"量表总分 {totalScore} 达到规则「{triggeredRule.Name}」阈值",
            Status = XyReviewStatusEnum.Pending,
            TriggerTime = DateTime.Now
        }).ExecuteReturnEntityAsync();

        // 更新被试风险等级（只升不降，降级由教师处理后显式操作）
        if (participant.RiskLevel < maxLevel)
        {
            participant.RiskLevel = maxLevel;
            await _participantRep.AsUpdateable(participant).UpdateColumns(u => u.RiskLevel).ExecuteCommandAsync();
        }

        // 写入审计事件
        await _auditRep.InsertAsync(new XyAuditEvent
        {
            UserId = _userManager.UserId,
            ParticipantId = participant.Id,
            ProjectId = participant.ProjectId,
            Action = "RiskRuleTriggered",
            Summary = $"量表提交触发风险规则：{triggeredRule.Name}，等级 {maxLevel}，总分 {totalScore}",
            EventTime = DateTime.Now
        });

        // 预警送达：站内通知 + 系统消息双通道触达班主任/导师
        await PublishRiskAlert(participant, alert);
    }

    private sealed record ScoredScaleAnswer(long QuestionId, int SortNo, string Dimension, long OptionId, decimal Score);

    /// <summary>
    /// 应用层组装调度上下文：业务日 + 训练周 + 项目时点配置（Domain 纯函数只消费值，不读库）。
    /// </summary>
    private sealed record ScaleScheduleContext(DateOnly Today, int TrainingWeek, XyScaleScheduleConfig Config);

    private async Task<ScaleScheduleContext> BuildScheduleContextAsync(XyParticipant participant)
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        // T0 起点与项目配置独立，并行读（2×RTT → 1×wall-clock）
        var t0Task = _scaleResponseRep.AsQueryable().ClearFilter()
            .Where(u => u.ParticipantId == participant.Id && u.TimePoint == XyScaleTimePointEnum.T0)
            .OrderBy(u => u.SubmittedTime)
            .Select(u => u.SubmittedTime)
            .Take(1)
            .ToListAsync();
        var configTask = _projectRep.AsQueryable().ClearFilter()
            .Where(u => u.Id == participant.ProjectId && u.IsDelete == false)
            .Select(u => u.TimePointConfigJson)
            .Take(1)
            .ToListAsync();
        await Task.WhenAll(t0Task, configTask);

        var t0Times = await t0Task;
        // 训练周由 T0 提交日推导，与调度纯函数共享口径；无 T0 记录视为尚未开始训练
        DateOnly? trainingStart = t0Times.Count > 0 ? DateOnly.FromDateTime(t0Times[0]) : null;
        var trainingWeek = XyScaleScheduler.ComputeTrainingWeek(today, trainingStart);
        // 时点配置 JSON 解析为强类型配置，缺省时按空配置走纯函数默认行为
        var configRows = await configTask;
        var configJson = configRows.Count > 0 ? configRows[0] : null;
        var config = XyScaleScheduleConfig.ParseFromJson(configJson);
        return new ScaleScheduleContext(today, trainingWeek, config);
    }

    private static Dictionary<string, decimal> BuildQuestionScoreMap(IReadOnlyCollection<ScoredScaleAnswer> scoredAnswers)
    {
        // 同时暴露题目 Id、题序、维度三种键，兼容风险规则 JSON 的不同引用方式
        var map = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
        foreach (var answer in scoredAnswers)
        {
            map[$"Question:{answer.QuestionId}"] = answer.Score;
            map[$"Q{answer.SortNo}"] = answer.Score;
            if (!string.IsNullOrWhiteSpace(answer.Dimension))
                map[answer.Dimension] = map.TryGetValue(answer.Dimension, out var current) ? current + answer.Score : answer.Score;
        }

        return map;
    }

    private async Task<List<ScoredScaleAnswer>> RecalculateScaleAnswers(long scaleId, List<XyScaleAnswerInput> answers)
    {
        // 防重：同一题重复作答立即 Fail Fast，杜绝双份计分
        var answerMap = answers
            .GroupBy(u => u.QuestionId)
            .ToDictionary(u => u.Key, u => u.Count() == 1 ? u.First() : throw Oops.Oh("同一道题不能重复作答"));

        // 全量作答门控：答卷题数必须与量表配置题数一致，缺答一律拒收
        var questions = await _scaleQuestionRep.AsQueryable()
            .Where(u => u.ScaleId == scaleId)
            .Select(u => new { u.Id, u.SortNo, u.Dimension })
            .ToListAsync();
        if (questions.Count == 0) throw Oops.Oh("量表尚未配置题目");
        if (answerMap.Count != questions.Count || questions.Any(u => !answerMap.ContainsKey(u.Id)))
            throw Oops.Oh("请完成全部测评题目后再提交");

        // 选项隶属校验：选项必须真实存在且归属该题，杜绝前端伪造选项 Id
        var questionIds = questions.Select(u => u.Id).ToList();
        var options = await _scaleOptionRep.AsQueryable()
            .Where(u => questionIds.Contains(u.QuestionId))
            .Select(u => new { u.Id, u.QuestionId, u.Score })
            .ToListAsync();
        var optionMap = options.ToDictionary(u => u.Id);

        return questions.Select(q =>
        {
            var answer = answerMap[q.Id];
            if (!answer.OptionId.HasValue || !optionMap.TryGetValue(answer.OptionId.Value, out var option) || option.QuestionId != q.Id)
                throw Oops.Oh("测评选项与题目不匹配，请刷新后重试");

            return new ScoredScaleAnswer(q.Id, q.SortNo, q.Dimension, option.Id, option.Score);
        }).ToList();
    }

    /// <summary>
    /// 从风险规则JSON中解析总分阈值。支持 {"minScore": 20} 格式。
    /// </summary>
    private static decimal? TryParseRiskThreshold(string ruleJson)
    {
        if (string.IsNullOrWhiteSpace(ruleJson)) return null;
        try
        {
            using var doc = JsonDocument.Parse(ruleJson);
            if (doc.RootElement.TryGetProperty("minScore", out var el) && el.TryGetDecimal(out var val))
                return val;
        }
        catch (JsonException)
        {
            throw Oops.Oh("风险规则JSON格式错误，请检查规则配置");
        }
        return null;
    }

    private async Task PublishRiskAlert(XyParticipant participant, XyRiskAlert alert)
    {
        // 收件人收敛：仅班主任/导师，空收件人时静默跳过通知
        var xyClass = await _classRep.GetByIdAsync(participant.ClassId);
        var teacherUserIds = new[] { xyClass?.TeacherUserId, xyClass?.AdvisorUserId }
            .Where(u => u.HasValue && u.Value > 0)
            .Select(u => u!.Value)
            .Distinct()
            .ToList();
        if (teacherUserIds.Count == 0) return;

        // 文案分级：红色风险用强提醒标题；被试点仅脱敏编号，不泄露实名
        var title = alert.RiskLevel >= XyRiskLevelEnum.Red ? "心忆轻训红色风险预警" : "心忆轻训风险预警";
        var content = $"被试 {XyDataMasker.MaskCode(participant.ParticipantNo)} 触发{alert.RiskLevel}预警，请及时进入教师端处理。";

        await _notificationRep.InsertRangeAsync(teacherUserIds.Select(userId => new XyNotification
        {
            UserId = userId,
            Title = title,
            Content = content,
            IsRead = false
        }).ToList());

        // 双通道送达：站内通知落库 + 系统消息推送，保证教师在驾驶舱与消息中心均可见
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
