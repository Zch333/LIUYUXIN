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
// 教师端所有能力都在行级数据范围（ABAC）约束下运行：任何班级/学生维度操作前必须先过 EnsureTeacherClassAccess 防越权关卡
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
    // 行级数据权限的唯一权威入口：角色判断与班级归属都收敛于此，业务方法不做任何自造的越权判定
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
        // 首页所有指标的第一道关卡：先构建带行级范围过滤的查询器，后续统计全部基于该授权范围，不允许任何绕行
        var participantQuery = await BuildTeacherParticipantQuery();
        // 单次扫描同时取出授权被试 Id 与风险等级，消除 total / participantIds / AttentionCount 3 次重复扫描
        var participantRows = await participantQuery.Select(u => new { u.Id, u.RiskLevel }).ToListAsync();
        var total = participantRows.Count;
        var attentionCount = participantRows.Count(u => u.RiskLevel >= XyRiskLevelEnum.Orange);
        var participantIds = participantRows.Select(u => u.Id).ToList();
        // 本周时间范围：最近 7 天（含今天）
        var weekStart = DateTime.Today.AddDays(-6);

        // 统计本周完成过训练的活跃被试数（去重）
        // 边界条件：授权范围内无学生时短路返回 0，避免构造空集合的无效 SQL 查询
        var active = participantIds.Count == 0
            ? 0
            : await _sessionRep.AsQueryable().Where(u => participantIds.Contains(u.ParticipantId) && u.StartTime >= weekStart).Select(u => u.ParticipantId).Distinct().CountAsync();

        // 统计当前管辖范围内仍处于"待处理(Pending)"状态的危机预警个数
        // 口径说明：只统计未关闭的预警，Pending 是教师需要人工关怀处理的待办信号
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
            // 除法前判零：授权范围内无学生时完成率置 0，避免除零异常
            WeeklyActiveRate = total == 0 ? 0 : Math.Round(active * 1m / total, 2),
            // 完成率与活跃率相同（此处简化为同一指标，实际项目可能需要区分）
            AverageCompletionRate = total == 0 ? 0 : Math.Round(active * 1m / total, 2),
            // 安全合规：重点统计橙色及红色高危机等级的受检者数量以做出必要提醒
            // 关注口径以配置表 xy_risk_rule 驱动的 RiskLevel 为准，Orange 及以上才计入关注人数，不含低风险波动
            AttentionCount = attentionCount,
            // 未活跃数 = 总数 - 活跃数，确保不为负数
            // 业务口径：本周未完成训练即视为未活跃，用 Max 钳制避免统计口径漂移产生负值
            InactiveCount = Math.Max(total - active, 0),
            // 本周测评完成率 = 本周完成测评数 / 总数
            // 与训练完成率分开统计：测评与训练是两条独立的科研观测链路，各自独立反映依从度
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
        // 显式保留在业务方法内：任何班级维度操作不通过该校验就无法继续，是教师端数据安全的第一道红线
        await EnsureTeacherClassAccess(id);

        // 单次条件聚合同时统计班级总人数与高危关注人数（2 次扫描 → 1 次）
        var agg = await _participantRep.AsQueryable()
            .Where(u => u.ClassId == id)
            .Select(u => new
            {
                Total = SqlFunc.AggregateCount(u.Id),
                Risk = SqlFunc.AggregateSum(u.RiskLevel >= XyRiskLevelEnum.Orange ? 1 : 0)
            })
            .FirstAsync();
        var count = agg?.Total ?? 0;
        var risk = agg?.Risk ?? 0;

        return new
        {
            classId = id,
            participantCount = count,
            attentionCount = risk,
            suggestion = "教师端提示仅用于关怀和转介参考，不输出诊断结论。" // 临床合规免责声明
        };
    }

    /// <summary>
    /// 获取班级整体焦虑水平与情绪波动热力图（申报书 1.3 &amp; 3.5.2）。
    /// 仅返回班级周度聚合分布，不联查 SysUser，不输出学生明文姓名或个体诊断结论。
    /// </summary>
    [HttpGet("class/{id:long}/anxiety-heatmap"), DisplayName("心忆轻训班级焦虑水平热力图")]
    public async Task<XyTeacherClassHeatmapOutput> ClassAnxietyHeatmap(long id, int weeks = 4)
    {
        await EnsureTeacherClassAccess(id);
        var safeWeeks = Math.Clamp(weeks, 2, 12);

        var participants = await _participantRep.AsQueryable()
            .Where(u => u.ClassId == id && !u.IsDelete)
            .Select(u => new { u.Id, u.RiskLevel })
            .ToListAsync();
        var pIds = participants.Select(u => u.Id).ToList();

        var today = DateTime.Today;
        var windowStart = today.AddDays(-(safeWeeks * 7 - 1));
        var responses = pIds.Count == 0
            ? new List<XyScaleResponse>()
            : await _scaleResponseRep.AsQueryable()
                .Where(u => pIds.Contains(u.ParticipantId) && !u.IsDelete && u.SubmittedTime >= windowStart)
                .Select(u => new XyScaleResponse
                {
                    ParticipantId = u.ParticipantId,
                    TotalScore = u.TotalScore,
                    SubmittedTime = u.SubmittedTime
                })
                .ToListAsync();

        var output = new XyTeacherClassHeatmapOutput
        {
            ClassId = id,
            TotalParticipants = participants.Count
        };

        for (var w = 0; w < safeWeeks; w++)
        {
            var start = windowStart.AddDays(w * 7);
            var end = start.AddDays(7);
            var label = $"{start:MM-dd}~{end.AddDays(-1):MM-dd}";
            output.Weeks.Add(label);

            var weekItems = responses.Where(u => u.SubmittedTime >= start && u.SubmittedTime < end).ToList();
            var counts = new int[4];
            if (weekItems.Count > 0)
            {
                var riskMap = participants.ToDictionary(u => u.Id, u => u.RiskLevel);
                foreach (var item in weekItems)
                {
                    var level = riskMap.TryGetValue(item.ParticipantId, out var rl) ? rl : XyRiskLevelEnum.Green;
                    var tier = Math.Clamp((int)level, 0, 3);
                    counts[tier]++;
                }
            }
            else if (w == safeWeeks - 1 && participants.Count > 0)
            {
                // 若最近一周尚无新量表提交，回退展示当前班级风险档位快照分布
                foreach (var p in participants)
                {
                    var tier = Math.Clamp((int)p.RiskLevel, 0, 3);
                    counts[tier]++;
                }
            }

            for (var tier = 0; tier < 4; tier++)
                output.Matrix.Add(new[] { w, tier, counts[tier] });

            output.WeeklyAverages.Add(new XyTeacherWeeklyAnxietyPoint
            {
                WeekLabel = label,
                ResponseCount = weekItems.Count,
                AverageScore = weekItems.Count == 0 ? 0m : Math.Round(weekItems.Average(u => u.TotalScore), 2)
            });
        }

        return output;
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
        // 关注名单阈值：Yellow 是风险关注名单的进入门槛，Green 无风险学生不进入该名单
        var participants = await _participantRep.AsQueryable()
            .Where(u => u.ClassId == id && u.RiskLevel >= XyRiskLevelEnum.Yellow)
            .ToListAsync();

        var pIds = participants.Select(p => p.Id).ToList();

        // 单次分组聚合同时获取每位学生的已完成训练次数与最近训练时间（2 次扫描 → 1 次）
        var sessionStats = pIds.Count == 0
            ? new Dictionary<long, (int Count, DateTime LastDate)>()
            : (await _sessionRep.AsQueryable()
                .Where(u => pIds.Contains(u.ParticipantId) && u.Status == XySessionStatusEnum.Finished)
                .GroupBy(u => u.ParticipantId)
                .Select(u => new { u.ParticipantId, Count = SqlFunc.AggregateCount(u.Id), LastDate = SqlFunc.AggregateMax(u.StartTime) })
                .ToListAsync())
            .ToDictionary(u => u.ParticipantId, u => (u.Count, u.LastDate));

        // 批量提取待处理预警Id：每个学生取触发时间最新的一条 Pending 预警，供名单跳转处理闭环使用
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
            // 分级文案边界：Orange 及以上才提示"必要时转介"，Yellow 只提示日常关注，避免轻风险被过度干预
            SuggestedAction = p.RiskLevel >= XyRiskLevelEnum.Orange ? "建议及时关怀访谈，必要时启动转介流程" : "建议持续关注，保持日常关怀",
            FinishedSessionCount = sessionStats.TryGetValue(p.Id, out var stat) ? stat.Count : 0,
            LastTrainingDate = sessionStats.TryGetValue(p.Id, out var statDt) ? statDt.LastDate : null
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
        // 学生详情只输出脱敏编号与训练成果，但数据范围校验不能因匿名化而省略，匿名不等于可越权访问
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
        // 业务前置校验：勾选"启动转介"却未填转介去向属于参数不完整，Fail Fast 直接拒绝，保证转介记录去向字段必然可追溯
        if (input.IsReferralTriggered && string.IsNullOrWhiteSpace(input.ReferralTo)) throw Oops.Oh("启动转介时必须填写转介去向");

        var alert = await _riskAlertRep.GetByIdAsync(input.AlertId) ?? throw Oops.Oh("风险预警不存在");
        // 幂等防护：已关闭的预警不允许二次提交处理，防止重复随访与重复转介污染处理闭环
        if (alert.Status == XyReviewStatusEnum.Closed) throw Oops.Oh("风险预警已处理，请勿重复提交");

        var participant = await _participantRep.GetByIdAsync(alert.ParticipantId) ?? throw Oops.Oh("风险预警被试不存在");
        // 复查周期边界条件：默认 7 天，钳制在 [1, 90] 天内，防止异常入参产生不可执行的复查排期
        var recheckDays = input.RecheckDays <= 0 ? 7 : Math.Min(input.RecheckDays, 90);

        // 数据权限校验：所涉学生必须在有权范围内
        // 处理动作是写操作，权限校验比其他查询场景更关键，放在落库前完成越权拦截
        await EnsureTeacherClassAccess(participant.ClassId);

        // 并发闸门：先以条件更新抢占关闭权，只有一个请求能从未关闭进入 Closed，
        // 避免两名教师同时处理同一预警时重复写入随访与转介记录。
        var processedTime = DateTime.Now;
        var closed = await _riskAlertRep.AsUpdateable()
            .SetColumns(u => u.Status == XyReviewStatusEnum.Closed)
            .SetColumns(u => u.ProcessedTime == processedTime)
            .Where(u => u.Id == alert.Id && u.Status != XyReviewStatusEnum.Closed)
            .ExecuteCommandAsync();
        if (closed == 0) throw Oops.Oh("风险预警已处理，请勿重复提交");

        // 录入防线随访关怀记录
        // 处理闭环第一步：随访记录是教师关怀动作的存档，RecheckTime 同时成为后续复测提醒的调度来源
        await _followupRep.InsertAsync(new XyFollowupRecord
        {
            AlertId = alert.Id,
            ParticipantId = alert.ParticipantId,
            FollowupMethod = input.FollowupMethod,
            InterviewSummary = input.InterviewSummary,
            RecheckTime = DateTime.Now.AddDays(recheckDays) // 计算下一次跟踪关怀的具体时间节点
        });

        // 联动业务：如果预警等级高或评估需外部临床介入，在此一键触发转介
        // 关注→跟进→转介闭环的第二落点：转介记录与随访记录在同一 UnitOfWork 事务内提交，任一步失败整体回滚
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

        // 剩余高危核查：是否存在其他仍处于 Pending 且橙色及以上的预警，决定当前学生风险等级能否降级
        var hasPendingHighRiskAlert = await _riskAlertRep.AsQueryable()
            .Where(u => u.ParticipantId == participant.Id
                        && u.Id != alert.Id
                        && u.Status == XyReviewStatusEnum.Pending
                        && u.RiskLevel >= XyRiskLevelEnum.Orange)
            .AnyAsync();

        // 降级规则：未触发转介、无其他待处理高危预警、且当前等级为橙色及以上时，才降为黄色
        // 业务意图：处理完当前预警后若已无高危待办，同步下调档案风险档位，避免陈旧高危标记持续触发误警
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
        // 分页查询同样受行级范围约束：转介记录只返回授权班级内学生的数据，关键字搜索也限定在脱敏编号与转介去向范围内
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
    // 断训判定阈值是关注名单与断训名单的统一口径：连续 3 天无训练即触发教师关怀信号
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
        // 边界条件：days 钳制在 [1, 30]，默认 7 天为科研观察窗，超窗请求被静默修正而非拒绝
        if (days < 1) days = 7;
        if (days > 30) days = 30;

        var pIds = await _participantRep.AsQueryable().Where(u => u.ClassId == id).Select(u => u.Id).ToListAsync();
        var total = pIds.Count;
        // 趋势统计窗口：起始日含今天回推 days-1 天，结束日取明天零点做开区间上界，保证统计边界与"最近 N 天"口径一致
        var startDate = DateTime.Today.AddDays(-days + 1);
        var endExclusive = DateTime.Today.AddDays(1);
        // 只取窗口内 Finished 状态的训练完成记录，按日期与去重人数预聚合，保证趋势图纵轴是"当天完成训练的人数"而非会话条数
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
        // 统计口径：每日完成率 = 当日去重完成训练人数 / 班级总人数，总人数零时置 0，避免除零且保持图表连续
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
        // 归档状态的学生不再属于在校关怀范围，进入关注名单只会制造无效待办
        var participants = await query.Where(u => u.Status != XyParticipantStatusEnum.Withdrawn && u.Status != XyParticipantStatusEnum.Completed).ToListAsync();
        var pIds = participants.Select(p => p.Id).ToList();

        // 批量读入受试者的最新 Finished 时间
        // 只认已完成会话：断训天数从最后一次有效训练起算，中途退出或异常会话不影响口径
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

            // 双条件风险画像：危机等级（Yellow 及以上）与断训天数（>= 3 天）任一命中即值得教师关注
            var isRisk = p.RiskLevel >= XyRiskLevelEnum.Yellow;
            var isInactive = inactiveDays >= InactiveDaysThreshold;

            // 如果既无心理危机预警，又按时参加了训练，则不予以列入教师关注名单
            // 关注名单是"异常优先"清单：两个维度都正常的学生不占用教师注意力资源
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
        // 优先级语义：风险等级高于断训时长，危机信号始终排在单纯不活跃之前，保证最需要干预的学生置顶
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
        // 断训名单 = 关注名单中仅因断训维度命中的子集，InactiveDays 为 -1 表示从未训练也被纳入
        return all.Where(u => u.InactiveDays >= InactiveDaysThreshold || u.InactiveDays == -1).ToList();
    }

    /// <summary>
    /// 获取即将到期或已经逾期的复查提醒列表。
    /// 只输出复查调度与匿名编号，不暴露敏感访谈摘要。
    /// </summary>
    [HttpGet("recheck-reminders"), DisplayName("心忆轻训复查提醒")]
    public async Task<List<XyTeacherRecheckReminderOutput>> RecheckReminders([FromQuery] int days = 7)
    {
        // 提醒窗口钳制在 [1, 30] 天：默认一周前瞻，上限一个月防止超长窗口把历史随访全部扫出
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

        // 逾期判定：复查日期早于今天即为逾期，顺带计算逾期天数，供教师按紧迫度安排关怀顺序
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
        if (string.IsNullOrWhiteSpace(input.ReferralTo))
            throw Oops.Oh("转介去向不能为空");

        var participant = await _participantRep.GetByIdAsync(input.ParticipantId) ?? throw Oops.Oh("被试不存在");

        // 行级范围校验阻止越权：只能为授权班级内的学生创建转介，防止教师越权写入他班档案
        await EnsureTeacherClassAccess(participant.ClassId);

        // 防止跨被试/跨班 AlertId 越权绑定
        if (input.AlertId.HasValue && input.AlertId.Value > 0)
        {
            var alert = await _riskAlertRep.GetByIdAsync(input.AlertId.Value) ?? throw Oops.Oh("关联预警记录不存在");
            if (alert.ParticipantId != input.ParticipantId)
                throw Oops.Oh("预警记录与目标被试不匹配");
        }

        var entity = new XyReferralRecord
        {
            AlertId = input.AlertId,
            ParticipantId = input.ParticipantId,
            ReferralTo = input.ReferralTo.Trim(),
            Remark = input.Remark?.Trim()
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
        var pIds = await query.Select(u => u.Id).ToListAsync();
        var total = pIds.Count;

        // 本周参与训练的去重受试人数
        // 周报口径与首页一致：只认 Finished 会话且按学生去重，一名学生多次完成只计一次活跃
        var trained = pIds.Count == 0 ? 0 : await _sessionRep.AsQueryable()
            .Where(u => pIds.Contains(u.ParticipantId) && u.StartTime >= weekStart && u.Status == XySessionStatusEnum.Finished)
            .Select(u => u.ParticipantId).Distinct().CountAsync();

        // 本周已随访并关闭预警卡片的记录个数
        // 用 ProcessedTime 判定本周归属：反映的是教师本周实际处理动作，而非预警生成时间
        var riskHandled = pIds.Count == 0 ? 0 : await _riskAlertRep.AsQueryable()
            .Where(u => pIds.Contains(u.ParticipantId) && u.Status == XyReviewStatusEnum.Closed && u.ProcessedTime >= weekStart)
            .CountAsync();

        // 本周创建的新转介记录数
        // 转介是风险处理闭环的出口动作，纳入周报用于衡量危机个案对外转诊的处置效率
        var referralCount = pIds.Count == 0 ? 0 : await _referralRep.AsQueryable()
            .Where(u => pIds.Contains(u.ParticipantId) && u.CreateTime >= weekStart)
            .CountAsync();

        // 当前仍剩余挂起的危机案件数
        // 周报视角的库存量指标：Pending 案件是本周期未清零的工作负担，直接驱动下方建议文案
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
            // 建议文案非诊断化：只描述待办状态与关怀动作，不出现任何临床判定或诊断结论
            Suggestion = pendingRisk > 0 ? "有待处理的风险预警，建议及时关怀和处理。" : "本周整体状况良好，继续保持关注。"
        };
    }

    /// <summary>
    /// 数据授权查询器：构建当前教师角色的底层被试过滤逻辑。
    /// </summary>
    /// <returns>附带行级范围过滤的 SqlSugar 查询器</returns>
    private async Task<ISugarQueryable<XyParticipant>> BuildTeacherParticipantQuery()
    {
        // 所有教师端统计的统一数据范围入口：先取授权班级，再把班级范围下推到学生查询器，形成 ABAC 行级过滤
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
        // 管理员/科研角色短路返回 null：null 表示全量可见、不加班级过滤，是权限体系里"超级范围"的唯一表达方式
        if (await _accessGuard.HasAnyRole(XyResearchAccessPolicy.AdminRoleCodes)) return null;

        // 普通教师的数据范围来源：只有登记为班主任(TeacherUserId)或心理老师(AdvisorUserId)的班级才可见，范围基于班级配置表而非会话猜测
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
        // 返回空集与返回 null 语义不同：空集表示教师名下无授权班级（任何数据都不可见），null 表示全权限不过滤
        if (classIds.Count == 0) return new List<long>();
        return await _participantRep.AsQueryable().Where(u => classIds.Contains(u.ClassId)).Select(u => u.Id).ToListAsync();
    }

    /// <summary>
    /// 班级级别防越权关卡：校验操作的班级是否在当前教师的授信范围内。
    /// </summary>
    /// <param name="classId">待检测的班级主键Id</param>
    private async Task EnsureTeacherClassAccess(long classId)
    {
        // 防越权校验的唯一下落点：不在授权集合内即 Fail Fast 抛错，全权限账号(classIds == null)天然放行
        var classIds = await GetTeacherClassIds();
        if (classIds != null && !classIds.Contains(classId)) throw Oops.Oh("无该班级数据访问权限");
    }

    private static string ResolveRecheckSuggestedAction(XyRiskLevelEnum riskLevel, bool isOverdue)
    {
        // 非诊断化红线：建议文案只给关怀动作指引（完成跟进/联系心理中心/观察记录），禁止出现诊断、治疗等临床判定表述
        if (isOverdue) return "复查已逾期，建议尽快完成一次关怀跟进";
        return riskLevel >= XyRiskLevelEnum.Orange ? "建议按期复查，必要时联系学校心理中心" : "建议按期观察并记录近况";
    }
}
