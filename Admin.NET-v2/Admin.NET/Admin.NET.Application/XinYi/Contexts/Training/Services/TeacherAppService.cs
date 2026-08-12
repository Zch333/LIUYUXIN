using System.ComponentModel;
using Furion.DatabaseAccessor;
using Furion.FriendlyException;
using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 心忆轻训教师端服务。
/// 面向学校心理老师或班主任，提供班级干预情况看板、预警学生随访处理与专业心理机构转介记录管理。
/// 包含多重行级数据安全阻断保护机制，确保老师只能看到自己授权班级内被试的数据。
/// </summary>
[ApiDescriptionSettings("心忆轻训教师端", Name = "XyTeacher", Order = 102)]
[Route("api/xinyi/teacher")]
[Authorize]
[XyAuthorize(XyRole.Teacher)]
public class TeacherAppService : IDynamicApiController, ITransient
{
    /// <summary>当前操作人上下文管理器</summary>
    private readonly UserManager _userManager;
    /// <summary>班级基本信息仓储</summary>
    private readonly SqlSugarRepository<XyClass> _classRep;
    /// <summary>受试学生基本档案仓储</summary>
    private readonly SqlSugarRepository<XyParticipant> _participantRep;
    /// <summary>学生训练Session实验主表仓储</summary>
    private readonly SqlSugarRepository<XyTrainingSession> _sessionRep;
    /// <summary>学生测评答卷仓储，用于统计本周测评完成情况</summary>
    private readonly SqlSugarRepository<XyScaleResponse> _scaleResponseRep;
    /// <summary>危机自动识别触发的风险预警记录仓储</summary>
    private readonly SqlSugarRepository<XyRiskAlert> _riskAlertRep;
    /// <summary>教师对受试者的随访与危机访谈记录仓储</summary>
    private readonly SqlSugarRepository<XyFollowupRecord> _followupRep;
    /// <summary>教师开具的心理转介外部机构记录仓储</summary>
    private readonly SqlSugarRepository<XyReferralRecord> _referralRep;
    /// <summary>权限守卫，用于角色和班级范围数据权限校验</summary>
    private readonly XyAccessGuard _accessGuard;

    /// <summary>
    /// 构造函数，由 Furion 注入服务依赖
    /// </summary>
    public TeacherAppService(
        UserManager userManager,
        SqlSugarRepository<XyClass> classRep,
        SqlSugarRepository<XyParticipant> participantRep,
        SqlSugarRepository<XyTrainingSession> sessionRep,
        SqlSugarRepository<XyScaleResponse> scaleResponseRep,
        SqlSugarRepository<XyRiskAlert> riskAlertRep,
        SqlSugarRepository<XyFollowupRecord> followupRep,
        SqlSugarRepository<XyReferralRecord> referralRep,
        XyAccessGuard accessGuard)
    {
        _userManager = userManager;
        _classRep = classRep;
        _participantRep = participantRep;
        _sessionRep = sessionRep;
        _scaleResponseRep = scaleResponseRep;
        _riskAlertRep = riskAlertRep;
        _followupRep = followupRep;
        _referralRep = referralRep;
        _accessGuard = accessGuard;
    }

    /// <summary>
    /// 获取当前教师管辖范围内的首页综合统计指标。
    /// 包含总受试数、本周训练活跃受试、待处理危机预警数量及重度预警关注人数等。
    /// </summary>
    /// <remarks>
    /// 🧠 业务逻辑：
    /// 1. 通过 BuildTeacherParticipantQuery 构建教师数据范围（ABAC 行级过滤）
    /// 2. 统计授权范围内的被试总数、本周活跃数、待处理预警数等关键指标
    /// 3. 所有统计都基于授权范围，确保教师只能看到自己管辖的班级数据
    ///
    /// 🎯 数据范围控制：
    /// BuildTeacherParticipantQuery 通过 XyAccessGuard 校验当前用户的角色和授权班级，
    /// 返回一个已过滤的 IQueryable，后续所有统计都基于此范围执行。
    ///
    /// 🎯 性能考虑：
    /// - 使用 Distinct().CountAsync() 统计去重后的被试数
    /// - 使用 Where + CountAsync 而非 ToListAsync()，避免加载大量数据到内存
    /// - 本周时间范围：DateTime.Today.AddDays(-6) 表示最近 7 天（含今天）
    /// </remarks>
    /// <returns>包含各项统计指标大屏的匿名包装对象</returns>
    [HttpGet("dashboard"), DisplayName("心忆轻训教师首页")]
    public async Task<XyTeacherDashboardOutput> Dashboard()
    {
        // 动态构建受权限控制保护的受试基本查询（ABAC 行级过滤）
        var participantQuery = await BuildTeacherParticipantQuery();
        var total = await participantQuery.CountAsync();

        // 提取该老师所管辖的所有被试Id集合，用于后续关系统计
        var participantIds = await participantQuery.Select(u => u.Id).ToListAsync();
        // 本周时间范围：最近 7 天（含今天）
        var weekStart = DateTime.Today.AddDays(-6);

        // 统计本周完成过训练的活跃被试数（去重）
        var active = participantIds.Count == 0
            ? 0
            : await _sessionRep.AsQueryable().Where(u => participantIds.Contains(u.ParticipantId) && u.StartTime >= weekStart).Select(u => u.ParticipantId).Distinct().CountAsync();

        // 统计当前管辖范围内仍处于"待处理(Pending)"状态的危机预警个数
        var pendingRisk = participantIds.Count == 0
            ? 0
            : await _riskAlertRep.AsQueryable().Where(u => participantIds.Contains(u.ParticipantId) && u.Status == XyReviewStatusEnum.Pending).CountAsync();

        // 统计本周完成过测评的被试数（去重）
        var weeklyScaleFinished = participantIds.Count == 0
            ? 0
            : await _scaleResponseRep.AsQueryable()
                .Where(u => participantIds.Contains(u.ParticipantId) && u.SubmittedTime >= weekStart)
                .Select(u => u.ParticipantId)
                .Distinct()
                .CountAsync();

        return new XyTeacherDashboardOutput
        {
            SchoolParticipants = total,
            ClassParticipants = total,
            // 活跃率 = 本周活跃数 / 总数，保留 2 位小数
            WeeklyActiveRate = total == 0 ? 0 : Math.Round(active * 1m / total, 2),
            // 完成率与活跃率相同（此处简化为同一指标，实际项目可能需要区分）
            AverageCompletionRate = total == 0 ? 0 : Math.Round(active * 1m / total, 2),
            // 安全合规：重点统计橙色及红色高危机等级的受检者数量以做出必要提醒
            AttentionCount = await participantQuery.Where(u => u.RiskLevel >= XyRiskLevelEnum.Orange).CountAsync(),
            // 未活跃数 = 总数 - 活跃数，确保不为负数
            InactiveCount = Math.Max(total - active, 0),
            // 本周测评完成率 = 本周完成测评数 / 总数
            WeeklyScaleCompletionRate = total == 0 ? 0 : Math.Round(weeklyScaleFinished * 1m / total, 2),
            PendingRisk = pendingRisk
        };
    }

    [HttpGet("class/options"), DisplayName("心忆轻训教师班级选项")]
    public async Task<List<XyTeacherClassOptionOutput>> ClassOptions()
    {
        var participantQuery = await BuildTeacherParticipantQuery();
        var classIds = await participantQuery.Select(u => u.ClassId).Distinct().ToListAsync();
        if (classIds.Count == 0) return new List<XyTeacherClassOptionOutput>();

        var counts = (await participantQuery
                .GroupBy(u => u.ClassId)
                .Select(u => new { ClassId = u.ClassId, Count = SqlFunc.AggregateCount(u.Id) })
                .ToListAsync())
            .ToDictionary(u => u.ClassId, u => u.Count);

        var classes = await _classRep.AsQueryable()
            .Where(u => classIds.Contains(u.Id))
            .OrderBy(u => u.SchoolId)
            .OrderBy(u => u.Name)
            .ToListAsync();

        return classes.Select(u => new XyTeacherClassOptionOutput
        {
            ClassId = u.Id,
            ClassName = u.Name,
            SchoolId = u.SchoolId,
            ParticipantCount = counts.TryGetValue(u.Id, out var count) ? count : 0
        }).ToList();
    }

    /// <summary>
    /// 获取班级级统计概览。
    /// </summary>
    /// <param name="id">班级Id</param>
    /// <returns>班级受试总人数、高危机警戒人数、及免责学术声明</returns>
    [HttpGet("class/{id:long}/summary"), DisplayName("心忆轻训班级概览")]
    public async Task<object> ClassSummary(long id)
    {

        // 行级数据权限防越权校验：必须为该老师被授权管理的班级
        await EnsureTeacherClassAccess(id);

        var count = await _participantRep.AsQueryable().Where(u => u.ClassId == id).CountAsync();

        // 统计当前班级橙色及以上危机等级的受试者总数
        var risk = await _participantRep.AsQueryable().Where(u => u.ClassId == id && u.RiskLevel >= XyRiskLevelEnum.Orange).CountAsync();

        return new
        {
            classId = id,
            participantCount = count,
            attentionCount = risk,
            suggestion = "教师端提示仅用于关怀和转介参考，不输出诊断结论。" // 临床合规免责声明
        };
    }

    /// <summary>
    /// 获取班级内具有 Yellow（黄色）及以上中重度预警的受试者名单。
    /// 包含危机推荐行为说明、已完成训练次数、最新训练会话时间。
    /// </summary>
    /// <param name="id">班级主键Id</param>
    /// <returns>班级预警名单列表</returns>
    [HttpGet("class/{id:long}/risk-list"), DisplayName("心忆轻训班级风险名单")]
    public async Task<List<XyTeacherRiskListOutput>> ClassRiskList(long id)
    {
        await EnsureTeacherClassAccess(id);

        // 仅抓取预警等级在 Yellow 黄色级及以上的班级受试者
        var participants = await _participantRep.AsQueryable()
            .Where(u => u.ClassId == id && u.RiskLevel >= XyRiskLevelEnum.Yellow)
            .ToListAsync();

        var pIds = participants.Select(p => p.Id).ToList();

        // 批量拉取受试者已经完成的 Finished 状态的训练次数，防止在循环中执行 SQL 造成 N+1 查询
        var sessionCounts = pIds.Count == 0 ? new Dictionary<long, int>() :
            (await _sessionRep.AsQueryable()
                .Where(u => pIds.Contains(u.ParticipantId) && u.Status == XySessionStatusEnum.Finished)
                .GroupBy(u => u.ParticipantId)
                .Select(u => new { u.ParticipantId, Count = SqlFunc.AggregateCount(u.Id) })
                .ToListAsync())
            .ToDictionary(u => u.ParticipantId, u => u.Count);

        // 批量提取最新的 Finished 状态训练时间，用于反映被试当前的系统粘性与服从度
        var lastDates = pIds.Count == 0 ? new Dictionary<long, DateTime>() :
            (await _sessionRep.AsQueryable()
                .Where(u => pIds.Contains(u.ParticipantId) && u.Status == XySessionStatusEnum.Finished)
                .GroupBy(u => u.ParticipantId)
                .Select(u => new { u.ParticipantId, LastDate = SqlFunc.AggregateMax(u.StartTime) })
                .ToListAsync())
            .ToDictionary(u => u.ParticipantId, u => u.LastDate);

        var pendingAlerts = pIds.Count == 0 ? new Dictionary<long, long>() :
            (await _riskAlertRep.AsQueryable()
                .Where(u => pIds.Contains(u.ParticipantId) && u.Status == XyReviewStatusEnum.Pending)
                .OrderByDescending(u => u.TriggerTime)
                .Select(u => new { u.ParticipantId, u.Id })
                .ToListAsync())
            .GroupBy(u => u.ParticipantId)
            .ToDictionary(u => u.Key, u => u.First().Id);

        return participants.Select(p => new XyTeacherRiskListOutput
        {
            AlertId = pendingAlerts.TryGetValue(p.Id, out var alertId) ? alertId : null,
            ParticipantId = p.Id,
            ParticipantNo = p.ParticipantNo,
            RiskLevel = p.RiskLevel,
            Status = p.Status,
            // 依据预警级别智能提示老师采取合适力度的干预举措（微干预）
            SuggestedAction = p.RiskLevel >= XyRiskLevelEnum.Orange ? "建议及时关怀访谈，必要时启动转介流程" : "建议持续关注，保持日常关怀",
            FinishedSessionCount = sessionCounts.TryGetValue(p.Id, out var cnt) ? cnt : 0,
            LastTrainingDate = lastDates.TryGetValue(p.Id, out var dt) ? dt : null
        }).ToList();
    }

    /// <summary>
    /// 获取某位被试学生的摘要基本信息与完成的训练Session总次数。
    /// </summary>
    /// <param name="id">受试档案主键Id</param>
    /// <returns>受试基础档案详情及训练成果总计</returns>
    [HttpGet("participant/{id:long}/summary"), DisplayName("心忆轻训学生摘要")]
    public async Task<XyTeacherParticipantSummaryOutput> ParticipantSummary(long id)
    {

        var participant = await _participantRep.GetByIdAsync(id) ?? throw Oops.Oh("被试不存在");

        // 越权阻断：检查该学生是否属于本教师有权管辖的班级
        await EnsureTeacherClassAccess(participant.ClassId);

        var sessions = await _sessionRep.AsQueryable()
            .Where(u => u.ParticipantId == id && u.Status == XySessionStatusEnum.Finished)
            .CountAsync();
        return new XyTeacherParticipantSummaryOutput
        {
            Id = participant.Id,
            ParticipantNo = participant.ParticipantNo,
            RiskLevel = participant.RiskLevel,
            Status = participant.Status,
            FinishedSessions = sessions
        };
    }

    /// <summary>
    /// 教师处理心理或认知风险预警预警个案。
    /// 将访谈摘要、沟通渠道、复查周期录入系统并存档，关闭该条风险预警记录。
    /// 若勾选了"启动转介"，将自动于系统中创建关联的转介处方单。
    /// </summary>
    /// <param name="input">处理记录参数详情，包含转介联动配置</param>
    [HttpPost("risk/handle"), DisplayName("心忆轻训风险处理")]
    [UnitOfWork]
    public async Task HandleRisk(XyRiskHandleInput input)
    {
        if (input.IsReferralTriggered && string.IsNullOrWhiteSpace(input.ReferralTo)) throw Oops.Oh("启动转介时必须填写转介去向");

        var alert = await _riskAlertRep.GetByIdAsync(input.AlertId) ?? throw Oops.Oh("风险预警不存在");
        if (alert.Status == XyReviewStatusEnum.Closed) throw Oops.Oh("风险预警已处理，请勿重复提交");

        var participant = await _participantRep.GetByIdAsync(alert.ParticipantId) ?? throw Oops.Oh("风险预警被试不存在");
        var recheckDays = input.RecheckDays <= 0 ? 7 : Math.Min(input.RecheckDays, 90);

        // 数据权限校验：所涉学生必须在有权范围内
        await EnsureTeacherClassAccess(participant.ClassId);

        // 录入防线随访关怀记录
        await _followupRep.InsertAsync(new XyFollowupRecord
        {
            AlertId = alert.Id,
            ParticipantId = alert.ParticipantId,
            FollowupMethod = input.FollowupMethod,
            InterviewSummary = input.InterviewSummary,
            RecheckTime = DateTime.Now.AddDays(recheckDays) // 计算下一次跟踪关怀的具体时间节点
        });

        // 联动业务：如果预警等级高或评估需外部临床介入，在此一键触发转介
        if (input.IsReferralTriggered)
        {
            await _referralRep.InsertAsync(new XyReferralRecord
            {
                AlertId = alert.Id,
                ParticipantId = alert.ParticipantId,
                ReferralTo = input.ReferralTo.Trim(),
                Remark = "教师处理风险预警时触发转介"
            });
        }

        // 归档关闭该预警事件，完成风险控制闭环
        alert.Status = XyReviewStatusEnum.Closed;
        alert.ProcessedTime = DateTime.Now;
        await _riskAlertRep.AsUpdateable(alert).UpdateColumns(u => new { u.Status, u.ProcessedTime }).ExecuteCommandAsync();

        var hasPendingHighRiskAlert = await _riskAlertRep.AsQueryable()
            .Where(u => u.ParticipantId == participant.Id
                        && u.Id != alert.Id
                        && u.Status == XyReviewStatusEnum.Pending
                        && u.RiskLevel >= XyRiskLevelEnum.Orange)
            .AnyAsync();

        if (!input.IsReferralTriggered && !hasPendingHighRiskAlert && participant.RiskLevel >= XyRiskLevelEnum.Orange)
        {
            participant.RiskLevel = XyRiskLevelEnum.Yellow;
            await _participantRep.AsUpdateable(participant).UpdateColumns(u => new { u.RiskLevel }).ExecuteCommandAsync();
        }
    }

    /// <summary>
    /// 获取当前老师管辖范围内的外部医疗/专业机构心理转介列表。
    /// </summary>
    /// <param name="input">分页与搜索关键字入参</param>
    /// <returns>转介记录的分页列表</returns>
    [HttpPost("referral/page"), DisplayName("心忆轻训转介记录分页")]
    public async Task<SqlSugarPagedList<XyTeacherReferralOutput>> ReferralPage(XyPageInput input)
    {

        // 拉取被授权的被试Id过滤集，确保没有越权泄漏
        var participantIds = await GetTeacherParticipantIds();

        return await _referralRep.AsQueryable()
            .LeftJoin<XyParticipant>((u, p) => u.ParticipantId == p.Id)
            .WhereIF(participantIds != null, (u, p) => participantIds.Contains(u.ParticipantId))
            .WhereIF(input.ParticipantId.HasValue, (u, p) => u.ParticipantId == input.ParticipantId)
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword), (u, p) => p.ParticipantNo.Contains(input.Keyword) || u.ReferralTo.Contains(input.Keyword) || u.Remark.Contains(input.Keyword))
            .OrderByDescending(u => u.CreateTime)
            .Select((u, p) => new XyTeacherReferralOutput
            {
                Id = u.Id,
                ParticipantId = u.ParticipantId,
                ParticipantNo = p.ParticipantNo,
                AlertId = u.AlertId,
                ReferralTo = u.ReferralTo,
                Remark = u.Remark,
                CreateTime = u.CreateTime
            })
            .ToPagedListAsync(input.Page, input.PageSize);
    }

    /// <summary>科研/教学分析中的被试不活跃时限判定（3天未开展训练计为断训）</summary>
    private const int InactiveDaysThreshold = 3;

    /// <summary>
    /// 获取某个受管辖班级在近N天（通常为一周7天）以来的日均训练完成走势，辅助分析合规依从度。
    /// </summary>
    /// <param name="id">班级Id</param>
    /// <param name="days">统计天数，上限 30 天</param>
    /// <returns>包含每日训练统计的包装对象</returns>
    [HttpGet("class/{id:long}/training-trend"), DisplayName("心忆轻训班级训练趋势")]
    public async Task<XyTeacherClassTrainingTrendOutput> ClassTrainingTrend(long id, [FromQuery] int days = 7)
    {
        await EnsureTeacherClassAccess(id);

        // 控制时间跨度范围，防止恶意的长周期查询导致数据库资源耗尽
        if (days < 1) days = 7;
        if (days > 30) days = 30;

        var total = await _participantRep.AsQueryable().Where(u => u.ClassId == id).CountAsync();
        var pIds = await _participantRep.AsQueryable().Where(u => u.ClassId == id).Select(u => u.Id).ToListAsync();
        var startDate = DateTime.Today.AddDays(-days + 1);
        var endExclusive = DateTime.Today.AddDays(1);
        var finishedSessions = pIds.Count == 0
            ? new List<XyTrainingSession>()
            : await _sessionRep.AsQueryable()
                .Where(u => pIds.Contains(u.ParticipantId) && u.StartTime >= startDate && u.StartTime < endExclusive && u.Status == XySessionStatusEnum.Finished)
                .Select(u => new XyTrainingSession { ParticipantId = u.ParticipantId, StartTime = u.StartTime })
                .ToListAsync();
        var trainedByDate = finishedSessions
            .GroupBy(u => u.StartTime.Date)
            .ToDictionary(u => u.Key, u => u.Select(x => x.ParticipantId).Distinct().Count());
        var dailyStats = new List<XyTeacherDailyTrainingStat>();

        // 循环构建日期数组，查询每天已完成训练的人数以绘制趋势图表
        for (var d = 0; d < days; d++)
        {
            var date = startDate.AddDays(d);
            var trained = trainedByDate.TryGetValue(date.Date, out var count) ? count : 0;

            dailyStats.Add(new XyTeacherDailyTrainingStat
            {
                Date = date,
                TrainedCount = trained,
                TotalCount = total,
                CompletionRate = total == 0 ? 0 : Math.Round(trained * 1m / total, 2)
            });
        }
        return new XyTeacherClassTrainingTrendOutput { ClassId = id, TotalParticipants = total, DailyStats = dailyStats };
    }

    /// <summary>
    /// 获取当前需要紧急关注的被试人员名单。
    /// 关注规则：1. 被试的危机风险预警达 Yellow 黄色及以上级别；2. 被试超过 InactiveDaysThreshold 天（通常3天）没有开展任何训练。
    /// </summary>
    /// <returns>急需关注及访谈的学生名单（按危机程度与断训时间降序排序）</returns>
    [HttpGet("attention-list"), DisplayName("心忆轻训关注名单")]
    public async Task<List<XyTeacherAttentionListOutput>> AttentionList([FromQuery] long? classId = null)
    {
        if (classId.HasValue) await EnsureTeacherClassAccess(classId.Value);

        var query = await BuildTeacherParticipantQuery();
        query = query.WhereIF(classId.HasValue, u => u.ClassId == classId.Value);

        // 剔除已退组(Withdrawn)与已彻底完成(Completed)的被试归档用户
        var participants = await query.Where(u => u.Status != XyParticipantStatusEnum.Withdrawn && u.Status != XyParticipantStatusEnum.Completed).ToListAsync();
        var pIds = participants.Select(p => p.Id).ToList();

        // 批量读入受试者的最新 Finished 时间
        var lastDates = pIds.Count == 0 ? new Dictionary<long, DateTime>() :
            (await _sessionRep.AsQueryable()
                .Where(u => pIds.Contains(u.ParticipantId) && u.Status == XySessionStatusEnum.Finished)
                .GroupBy(u => u.ParticipantId)
                .Select(u => new { u.ParticipantId, LastDate = SqlFunc.AggregateMax(u.StartTime) })
                .ToListAsync())
            .ToDictionary(u => u.ParticipantId, u => u.LastDate);

        var today = DateTime.Today;
        var result = new List<XyTeacherAttentionListOutput>();

        foreach (var p in participants)
        {
            var lastDate = lastDates.TryGetValue(p.Id, out var ld) ? ld : (DateTime?)null;
            var inactiveDays = lastDate.HasValue ? (int)(today - lastDate.Value.Date).TotalDays : int.MaxValue;

            var isRisk = p.RiskLevel >= XyRiskLevelEnum.Yellow;
            var isInactive = inactiveDays >= InactiveDaysThreshold;

            // 如果既无心理危机预警，又按时参加了训练，则不予以列入教师关注名单
            if (!isRisk && !isInactive) continue;

            var reasons = new List<string>();
            if (isRisk) reasons.Add(string.Format("风险等级：{0}", p.RiskLevel));
            if (isInactive) reasons.Add(string.Format("连续{0}",
                inactiveDays == int.MaxValue ? "从未训练" : string.Format("{0}天未训练", inactiveDays)));

            result.Add(new XyTeacherAttentionListOutput
            {
                ParticipantId = p.Id,
                ParticipantNo = p.ParticipantNo,
                RiskLevel = p.RiskLevel,
                AttentionReason = string.Join("；", reasons),
                InactiveDays = inactiveDays == int.MaxValue ? -1 : inactiveDays,
                LastTrainingDate = lastDate
            });
        }

        // 排序规则：危机值越高的靠前，断训时间更长的靠前
        return result.OrderByDescending(u => u.RiskLevel).ThenByDescending(u => u.InactiveDays).ToList();
    }

    /// <summary>
    /// 获取当前连续 3 天及以上未参加系统自适应认知干预的被试断训人员名单。
    /// </summary>
    /// <returns>不活跃受试分页或集合列表</returns>
    [HttpGet("inactive-list"), DisplayName("心忆轻训连续未训练名单")]
    public async Task<List<XyTeacherAttentionListOutput>> InactiveList([FromQuery] long? classId = null)
    {
        var all = await AttentionList(classId);
        // 过滤提取单纯不活跃天数超限或从未开启过训练的用户
        return all.Where(u => u.InactiveDays >= InactiveDaysThreshold || u.InactiveDays == -1).ToList();
    }

    /// <summary>
    /// 获取即将到期或已经逾期的复查提醒列表。
    /// 只输出复查调度与匿名编号，不暴露敏感访谈摘要。
    /// </summary>
    [HttpGet("recheck-reminders"), DisplayName("心忆轻训复查提醒")]
    public async Task<List<XyTeacherRecheckReminderOutput>> RecheckReminders([FromQuery] int days = 7)
    {
        if (days < 1) days = 7;
        if (days > 30) days = 30;

        var participantIds = await GetTeacherParticipantIds();
        var today = DateTime.Today;
        var dueEnd = today.AddDays(days);

        var rows = await _followupRep.AsQueryable()
            .LeftJoin<XyParticipant>((u, p) => u.ParticipantId == p.Id)
            .LeftJoin<XyRiskAlert>((u, p, a) => u.AlertId == a.Id)
            .WhereIF(participantIds != null, (u, p, a) => participantIds.Contains(u.ParticipantId))
            .Where((u, p, a) => u.RecheckTime != null && u.RecheckTime <= dueEnd)
            .OrderBy((u, p, a) => u.RecheckTime)
            .Select((u, p, a) => new XyTeacherRecheckReminderOutput
            {
                FollowupId = u.Id,
                ParticipantId = u.ParticipantId,
                ParticipantNo = p.ParticipantNo,
                AlertId = u.AlertId,
                RiskLevel = p.RiskLevel,
                RecheckTime = u.RecheckTime.Value
            })
            .ToListAsync();

        foreach (var item in rows)
        {
            item.IsOverdue = item.RecheckTime.Date < today;
            item.OverdueDays = item.IsOverdue ? (int)(today - item.RecheckTime.Date).TotalDays : 0;
            item.SuggestedAction = ResolveRecheckSuggestedAction(item.RiskLevel, item.IsOverdue);
        }

        return rows;
    }

    /// <summary>
    /// 教师手动为某些危机严重的受试人员创建心理转介。
    /// </summary>
    /// <param name="input">包含转介对象与关联预警信息及去向医院的输入包</param>
    /// <returns>新生成的转介表自增主键Id</returns>
    [HttpPost("referral/create"), DisplayName("心忆轻训创建转介")]
    public async Task<long> CreateReferral(AddXyReferralInput input)
    {

        var participant = await _participantRep.GetByIdAsync(input.ParticipantId) ?? throw Oops.Oh("被试不存在");

        // 行级范围校验阻止越权
        await EnsureTeacherClassAccess(participant.ClassId);

        var entity = new XyReferralRecord
        {
            AlertId = input.AlertId,
            ParticipantId = input.ParticipantId,
            ReferralTo = input.ReferralTo,
            Remark = input.Remark
        };

        var newEntity = await _referralRep.AsInsertable(entity).ExecuteReturnEntityAsync();
        return newEntity.Id;
    }

    /// <summary>
    /// 获取教师本周对于班级管辖的工作汇总简报。
    /// 包含班级周活跃度、累积随访处理数量、转介事件总量等并给予心理管理层相应的引导文案。
    /// </summary>
    /// <returns>教师工作周报总结包装对象</returns>
    [HttpGet("weekly-report"), DisplayName("心忆轻训教师周报")]
    public async Task<XyTeacherWeeklyReportOutput> WeeklyReport()
    {

        var weekEnd = DateTime.Today;
        var weekStart = weekEnd.AddDays(-6);

        var query = await BuildTeacherParticipantQuery();
        var total = await query.CountAsync();
        var pIds = await query.Select(u => u.Id).ToListAsync();

        // 本周参与训练的去重受试人数
        var trained = pIds.Count == 0 ? 0 : await _sessionRep.AsQueryable()
            .Where(u => pIds.Contains(u.ParticipantId) && u.StartTime >= weekStart && u.Status == XySessionStatusEnum.Finished)
            .Select(u => u.ParticipantId).Distinct().CountAsync();

        // 本周已随访并关闭预警卡片的记录个数
        var riskHandled = pIds.Count == 0 ? 0 : await _riskAlertRep.AsQueryable()
            .Where(u => pIds.Contains(u.ParticipantId) && u.Status == XyReviewStatusEnum.Closed && u.ProcessedTime >= weekStart)
            .CountAsync();

        // 本周创建的新转介记录数
        var referralCount = pIds.Count == 0 ? 0 : await _referralRep.AsQueryable()
            .Where(u => pIds.Contains(u.ParticipantId) && u.CreateTime >= weekStart)
            .CountAsync();

        // 当前仍剩余挂起的危机案件数
        var pendingRisk = pIds.Count == 0 ? 0 : await _riskAlertRep.AsQueryable()
            .Where(u => pIds.Contains(u.ParticipantId) && u.Status == XyReviewStatusEnum.Pending)
            .CountAsync();

        return new XyTeacherWeeklyReportOutput
        {
            WeekStart = weekStart,
            WeekEnd = weekEnd,
            TotalParticipants = total,
            TrainedParticipants = trained,
            TrainingCompletionRate = total == 0 ? 0 : Math.Round(trained * 1m / total, 2),
            RiskHandledCount = riskHandled,
            ReferralCount = referralCount,
            PendingRiskCount = pendingRisk,
            Suggestion = pendingRisk > 0 ? "有待处理的风险预警，建议及时关怀和处理。" : "本周整体状况良好，继续保持关注。"
        };
    }

    /// <summary>
    /// 数据授权查询器：构建当前教师角色的底层被试过滤逻辑。
    /// </summary>
    /// <returns>附带行级范围过滤的 SqlSugar 查询器</returns>
    private async Task<ISugarQueryable<XyParticipant>> BuildTeacherParticipantQuery()
    {
        var classIds = await GetTeacherClassIds();
        return _participantRep.AsQueryable().WhereIF(classIds != null, u => classIds.Contains(u.ClassId));
    }

    /// <summary>
    /// 获取当前登录人被配置授信管理的所有班级主键集合。
    /// 普通班主任或心理老师在 `XyClass` 中登记了 TeacherUserId 或 AdvisorUserId 即可访问对应的受试。
    /// 若为学校或系统管理员，则直接返回 null 表明不作任何过滤，查询全校或全系统数据。
    /// </summary>
    /// <returns>班级主键Id列表，全特权账号返回 null</returns>
    private async Task<List<long>?> GetTeacherClassIds()
    {
        if (await _accessGuard.HasAnyRole(XyResearchAccessPolicy.AdminRoleCodes)) return null;

        return await _classRep.AsQueryable()
            .Where(u => u.TeacherUserId == _userManager.UserId || u.AdvisorUserId == _userManager.UserId)
            .Select(u => u.Id)
            .ToListAsync();
    }

    /// <summary>
    /// 获取当前老师管辖范围内的全部被试学生Id集合。
    /// </summary>
    /// <returns>受管辖的被试Id列表，全权限账号返回 null</returns>
    private async Task<List<long>?> GetTeacherParticipantIds()
    {
        var classIds = await GetTeacherClassIds();
        if (classIds == null) return null;
        if (classIds.Count == 0) return new List<long>();
        return await _participantRep.AsQueryable().Where(u => classIds.Contains(u.ClassId)).Select(u => u.Id).ToListAsync();
    }

    /// <summary>
    /// 班级级别防越权关卡：校验操作的班级是否在当前教师的授信范围内。
    /// </summary>
    /// <param name="classId">待检测的班级主键Id</param>
    private async Task EnsureTeacherClassAccess(long classId)
    {
        var classIds = await GetTeacherClassIds();
        if (classIds != null && !classIds.Contains(classId)) throw Oops.Oh("无该班级数据访问权限");
    }

    private static string ResolveRecheckSuggestedAction(XyRiskLevelEnum riskLevel, bool isOverdue)
    {
        if (isOverdue) return "复查已逾期，建议尽快完成一次关怀跟进";
        return riskLevel >= XyRiskLevelEnum.Orange ? "建议按期复查，必要时联系学校心理中心" : "建议按期观察并记录近况";
    }
}
