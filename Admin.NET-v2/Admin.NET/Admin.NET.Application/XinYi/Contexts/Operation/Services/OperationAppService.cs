using System.ComponentModel;
using Furion.FriendlyException;
using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 心忆轻训运营端服务。
/// 面向运营管理和试点协调人员，提供宏观受试留存分析（如七天、12周RCT留存率）、匿名积分排行榜、勋章创建与分发等运营指标统计。
/// </summary>
[ApiDescriptionSettings("心忆轻训运营端", Name = "XyOperation", Order = 104)]
[Route("api/xinyi/operation")]
[Authorize]
[XyAuthorize(XyRole.Operation)]
public class OperationAppService : IDynamicApiController, ITransient
{
    /// <summary>被试学生档案仓储</summary>
    private readonly SqlSugarRepository<XyParticipant> _participantRep;
    /// <summary>训练Session会话仓储</summary>
    private readonly SqlSugarRepository<XyTrainingSession> _sessionRep;
    /// <summary>测评答卷仓储</summary>
    private readonly SqlSugarRepository<XyScaleResponse> _scaleResponseRep;
    /// <summary>积分台账明细仓储</summary>
    private readonly SqlSugarRepository<XyPointLedger> _pointLedgerRep;
    /// <summary>积分发放与衰减规则仓储</summary>
    private readonly SqlSugarRepository<XyPointRule> _pointRuleRep;
    /// <summary>勋章配置定义仓储</summary>
    private readonly SqlSugarRepository<XyBadge> _badgeRep;
    /// <summary>用户勋章获得记录仓储</summary>
    private readonly SqlSugarRepository<XyUserBadge> _userBadgeRep;

    /// <summary>
    /// 构造函数，由注入器自动配置依赖仓储
    /// </summary>
    public OperationAppService(
        SqlSugarRepository<XyParticipant> participantRep,
        SqlSugarRepository<XyTrainingSession> sessionRep,
        SqlSugarRepository<XyScaleResponse> scaleResponseRep,
        SqlSugarRepository<XyPointLedger> pointLedgerRep,
        SqlSugarRepository<XyPointRule> pointRuleRep,
        SqlSugarRepository<XyBadge> badgeRep,
        SqlSugarRepository<XyUserBadge> userBadgeRep)
    {
        _participantRep = participantRep;
        _sessionRep = sessionRep;
        _scaleResponseRep = scaleResponseRep;
        _pointLedgerRep = pointLedgerRep;
        _pointRuleRep = pointRuleRep;
        _badgeRep = badgeRep;
        _userBadgeRep = userBadgeRep;
    }

    /// <summary>
    /// 获取试点运营大盘的核心看板指标。
    /// 包含在册被试数、今日完成训练人数、训练依从度指标（如七天留存率、Session完成率、一训完成率）、
    /// 平均训练时长、训练中断率、测评完成率及免责学术说明。
    /// </summary>
    /// <remarks>
    /// 🧠 业务逻辑：
    /// 1. 统计被试规模：在册被试总数、今日训练人数、首次完成训练人数
    /// 2. 训练依从度：Session 完成率、中断率、平均训练时长
    /// 3. 留存指标：7 日留存率（短期）、测评完成率
    /// 4. 趋势分析：按日期分组统计训练人数、完成 Session 数、测评提交数
    ///
    /// 🎯 留存率计算：
    /// - 7 日留存率：近 7 天内有活跃训练记录的被试数 / 总在册被试数
    /// - 这是衡量产品粘性和训练依从性的核心指标
    ///
    /// 🎯 性能考虑：
    /// - 使用 Distinct().CountAsync() 统计去重后的被试数
    /// - 使用 GroupBy + Select 批量统计，避免循环中执行 SQL（N+1 问题）
    /// - 日期范围默认最近 14 天（startDate ?? today.AddDays(-13)）
    /// </remarks>
    /// <returns>匿名统计指标大包</returns>
    [HttpGet("dashboard"), DisplayName("心忆轻训运营看板")]
    public async Task<object> Dashboard([FromQuery] DateTime? startDate = null, [FromQuery] DateTime? endDate = null)
    {
        var today = DateTime.Today;
        // 本周时间范围：最近 7 天（含今天）
        var weekStart = today.AddDays(-7);
        // 查询日期范围：默认最近 14 天，可通过参数自定义
        var rangeStart = (startDate ?? today.AddDays(-13)).Date;
        var rangeEnd = (endDate ?? today).Date;
        if (rangeStart > rangeEnd) throw Oops.Oh("开始日期不能晚于结束日期");
        // 日期范围使用左闭右开区间 [rangeStart, rangeEndExclusive)
        var rangeEndExclusive = rangeEnd.AddDays(1);

        // 统计系统注册激活的全部被试规模
        var totalParticipants = await _participantRep.AsQueryable().CountAsync();

        // 统计今日进行过训练的去重受试者人次（Distinct 去重）
        var todayTrainingUsers = await _sessionRep.AsQueryable().Where(u => u.StartTime >= today).Select(u => u.ParticipantId).Distinct().CountAsync();

        // 统计至少完成过一次训练会话的被试总数，以分析首次转化率
        // GroupBy + Select 去重后计数，避免 Distinct 在大数据量下的性能问题
        var firstTrainingUsers = await _sessionRep.AsQueryable().GroupBy(u => u.ParticipantId).Select(u => u.ParticipantId).CountAsync();

        // 统计已经完成(Finished)的 Session 数量与全部开启过的 Session 的比例，反映依从完整率
        var allSessions = await _sessionRep.AsQueryable()
            .Where(u => u.StartTime >= rangeStart && u.StartTime < rangeEndExclusive)
            .CountAsync();
        var finishedSessions = await _sessionRep.AsQueryable()
            .Where(u => u.StartTime >= rangeStart && u.StartTime < rangeEndExclusive && u.Status == XySessionStatusEnum.Finished)
            .CountAsync();
        var interruptedSessions = await _sessionRep.AsQueryable()
            .Where(u => u.StartTime >= rangeStart && u.StartTime < rangeEndExclusive && u.Status == XySessionStatusEnum.Interrupted)
            .CountAsync();

        // 提取近7天内有活跃训练记录的被试，用于计算7日留存活跃率
        var weekRetentionUsers = await _sessionRep.AsQueryable().Where(u => u.StartTime >= weekStart).Select(u => u.ParticipantId).Distinct().CountAsync();

        var scaleResponses = await _scaleResponseRep.AsQueryable().CountAsync();
        var totalPoints = await _pointLedgerRep.AsQueryable().SumAsync(u => u.Points);

        // 平均训练时长（分钟）：仅统计已完成且有结束时间的 Session
        var avgDurationMinutes = await _sessionRep.AsQueryable()
            .Where(u => u.StartTime >= rangeStart && u.StartTime < rangeEndExclusive && u.Status == XySessionStatusEnum.Finished && u.EndTime != null)
            .AvgAsync(u => SqlFunc.DateDiff(DateType.Minute, u.StartTime, u.EndTime.Value));

        // 测评完成率：至少提交过一次测评的被试 / 总被试
        var scaleSubmittedParticipants = await _scaleResponseRep.AsQueryable().Select(u => u.ParticipantId).Distinct().CountAsync();
        var trendSessions = await _sessionRep.AsQueryable()
            .Where(u => u.StartTime >= rangeStart && u.StartTime < rangeEndExclusive)
            .Select(u => new XyTrainingSession
            {
                ParticipantId = u.ParticipantId,
                StartTime = u.StartTime,
                Status = u.Status
            })
            .ToListAsync();
        var trendScaleResponses = await _scaleResponseRep.AsQueryable()
            .Where(u => u.SubmittedTime >= rangeStart && u.SubmittedTime < rangeEndExclusive)
            .Select(u => new XyScaleResponse { SubmittedTime = u.SubmittedTime })
            .ToListAsync();
        var trainingUsersByDate = trendSessions
            .GroupBy(u => u.StartTime.Date)
            .ToDictionary(u => u.Key, u => u.Select(x => x.ParticipantId).Distinct().Count());
        var finishedSessionsByDate = trendSessions
            .Where(u => u.Status == XySessionStatusEnum.Finished)
            .GroupBy(u => u.StartTime.Date)
            .ToDictionary(u => u.Key, u => u.Count());
        var scaleResponsesByDate = trendScaleResponses
            .GroupBy(u => u.SubmittedTime.Date)
            .ToDictionary(u => u.Key, u => u.Count());
        var dailyTrend = new List<object>();
        for (var day = rangeStart; day <= rangeEnd; day = day.AddDays(1))
        {
            var dailyUsers = trainingUsersByDate.TryGetValue(day.Date, out var userCount) ? userCount : 0;
            var dailyFinished = finishedSessionsByDate.TryGetValue(day.Date, out var finishedCount) ? finishedCount : 0;
            var dailyScaleResponses = scaleResponsesByDate.TryGetValue(day.Date, out var responseCount) ? responseCount : 0;

            dailyTrend.Add(new
            {
                date = day.ToString("yyyy-MM-dd"),
                trainingUsers = dailyUsers,
                finishedSessions = dailyFinished,
                scaleResponses = dailyScaleResponses
            });
        }

        return new
        {
            startDate = rangeStart,
            endDate = rangeEnd,
            totalParticipants,
            todayTrainingUsers,
            firstTrainingCompletionRate = totalParticipants == 0 ? 0 : Math.Round(firstTrainingUsers * 1m / totalParticipants, 4),
            sessionCompletionRate = allSessions == 0 ? 0 : Math.Round(finishedSessions * 1m / allSessions, 4),
            interruptionRate = allSessions == 0 ? 0 : Math.Round(interruptedSessions * 1m / allSessions, 4),
            avgTrainingDurationMinutes = Math.Round((double)avgDurationMinutes, 1),
            sevenDayRetentionRate = totalParticipants == 0 ? 0 : Math.Round(weekRetentionUsers * 1m / totalParticipants, 4),
            scaleCompletionRate = totalParticipants == 0 ? 0 : Math.Round(scaleSubmittedParticipants * 1m / totalParticipants, 4),
            scaleResponses,
            totalPoints,
            dailyTrend,
            message = "运营指标用于试点观察，不构成医学或治疗效果结论。" // 免责运营声名
        };
    }

    /// <summary>
    /// 对试点被试进行周期的留存活跃度深度分析。
    /// 包含近7天的短期活跃度留存率，以及用于12周（84天）认知干预完整依从性的长期MVP指标留存率。
    /// </summary>
    /// <returns>留存留样分析对象</returns>
    [HttpGet("retention"), DisplayName("心忆轻训留存分析")]
    public async Task<object> Retention()
    {
        var today = DateTime.Today;
        var day7 = today.AddDays(-7);
        var day84 = today.AddDays(-84); // 12 周 RCT 的依从周期评估基准线

        var active7 = await _sessionRep.AsQueryable().Where(u => u.StartTime >= day7).Select(u => u.ParticipantId).Distinct().CountAsync();
        var active84 = await _sessionRep.AsQueryable().Where(u => u.StartTime >= day84).Select(u => u.ParticipantId).Distinct().CountAsync();
        var total = await _participantRep.AsQueryable().CountAsync();

        return new
        {
            active7,
            active84,
            retention7 = total == 0 ? 0 : Math.Round(active7 * 1m / total, 4),
            completion12WeekMvp = total == 0 ? 0 : Math.Round(active84 * 1m / total, 4) // 反映完成了12周长周期研究的样本比例
        };
    }

    /// <summary>
    /// 分页获取勋章配置的元数据信息。
    /// </summary>
    /// <param name="input">分页与关键字参数</param>
    /// <returns>勋章列表分页数据</returns>
    [HttpPost("badge/page"), DisplayName("心忆轻训勋章分页")]
    public async Task<SqlSugarPagedList<XyBadgeOutput>> BadgePage(XyPageInput input)
    {
        return await _badgeRep.AsQueryable()
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword), u => u.Name.Contains(input.Keyword))
            .OrderByDescending(u => u.CreateTime)
            .Select(u => new XyBadgeOutput
            {
                Id = u.Id,
                Name = u.Name,
                RuleJson = u.RuleJson,
                IsEnabled = u.IsEnabled
            })
            .ToPagedListAsync(input.Page, input.PageSize);
    }

    /// <summary>
    /// 保存或修改系统勋章定义（如：七日连续挑战勋章、积分大户勋章）。
    /// </summary>
    /// <param name="input">勋章实体对象</param>
    /// <returns>保存成功的勋章Id</returns>
    [HttpPost("badge"), DisplayName("心忆轻训保存勋章")]
    public async Task<long> SaveBadge(XyBadgeInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Name)) throw Oops.Oh("勋章名称不能为空");
        if (input.Id > 0)
        {
            var existing = await _badgeRep.GetByIdAsync(input.Id) ?? throw Oops.Oh("勋章不存在");
            existing.Name = input.Name;
            existing.RuleJson = input.RuleJson;
            existing.IsEnabled = input.IsEnabled;
            await _badgeRep.AsUpdateable(existing)
                .UpdateColumns(u => new { u.Name, u.RuleJson, u.IsEnabled })
                .ExecuteCommandAsync();
            return input.Id;
        }

        var newEntity = await _badgeRep.AsInsertable(new XyBadge
        {
            Name = input.Name,
            RuleJson = input.RuleJson,
            IsEnabled = input.IsEnabled
        }).ExecuteReturnEntityAsync();
        return newEntity.Id;
    }

    /// <summary>
    /// 获取被试学生的匿名积分排行榜。
    /// 隐私保护设计：绝对禁止直接暴露受试学生的 ParticipantNo 或者姓名，排行榜仅输出脱敏混淆昵称（如：同学01、同学02）以维护受试隐私尊严。
    /// </summary>
    /// <returns>前 50 名受试的积分排行榜列表</returns>
    [HttpGet("ranking"), DisplayName("心忆轻训匿名排行榜")]
    public async Task<List<object>> Ranking()
    {
        // 聚合统计每位被试的总积分并降序排列，仅抓取前50名
        var ledgers = await _pointLedgerRep.AsQueryable()
            .GroupBy(u => u.ParticipantId)
            .Select(u => new { ParticipantId = u.ParticipantId, Points = SqlFunc.AggregateSum(u.Points) })
            .OrderByDescending(u => u.Points)
            .Take(50)
            .ToListAsync();

        // 匿名映射，输出安全的DisplayName
        return ledgers.Select((u, index) => (object)new
        {
            rank = index + 1,
            displayName = $"同学{index + 1:00}", // 混淆匿名昵称
            u.Points
        }).ToList();
    }

    /// <summary>
    /// 获取当前勋章及积分发放的整体运营统计数据大盘。
    /// </summary>
    /// <returns>成长指标统计对象</returns>
    [HttpGet("growth"), DisplayName("心忆轻训成长运营统计")]
    public async Task<object> Growth()
    {
        // 勋章总量：已配置勋章数与已发放勋章数对比，反映激励体系覆盖面。
        var badgeCount = await _badgeRep.AsQueryable().CountAsync();
        var earnedBadgeCount = await _userBadgeRep.AsQueryable().CountAsync();
        // 星尘流水总积分：积分账本按来源类型分别统计，发放为正、衰减为负。
        var totalPoints = await _pointLedgerRep.AsQueryable().SumAsync(u => u.Points);
        // 训练奖励积分：来源类型常量由星尘纯函数策略 XyStardustPolicy 统一定义，避免魔法字符串散落。
        var trainingRewardPoints = await _pointLedgerRep.AsQueryable()
            .Where(u => u.SourceType == XyStardustPolicy.TrainingSessionSourceType)
            .SumAsync(u => u.Points);
        // 衰减积分以负数记账（扣减流水），对外展示取绝对值，避免出现负向统计。
        var decayedPoints = await _pointLedgerRep.AsQueryable()
            .Where(u => u.SourceType == XyStardustPolicy.StardustDecaySourceType)
            .SumAsync(u => u.Points);
        // 启用中的积分规则数量：运营据此判断奖励/衰减规则配置是否完备。
        var activePointRuleCount = await _pointRuleRep.AsQueryable().Where(u => u.IsEnabled).CountAsync();

        return new
        {
            badgeCount,
            earnedBadgeCount,
            totalPoints,
            trainingRewardPoints,
            decayedPoints = Math.Abs(decayedPoints),
            activePointRuleCount
        };
    }
}
