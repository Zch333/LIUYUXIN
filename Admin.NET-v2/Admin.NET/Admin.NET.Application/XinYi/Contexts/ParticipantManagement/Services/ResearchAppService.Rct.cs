using System.Collections.Concurrent;
using System.ComponentModel;
using Furion.DatabaseAccessor;
using Furion.FriendlyException;
using Microsoft.AspNetCore.Mvc;
using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// ResearchAppService — RCT 能力分部：组别 / 分层随机 / 平衡报告 / 分组锁定。
/// </summary>
public partial class ResearchAppService
{
    // 固定 64 槽项目级分段锁池（供 RCT 随机化/锁定与数据锁库共用），消除静态字典无限增长
    private static readonly SemaphoreSlim[] ProjectLocks = Enumerable.Range(0, 64).Select(_ => new SemaphoreSlim(1, 1)).ToArray();


    /// <summary>
    /// 获取指定科研项目下的 RCT 分组列表及当前组的被试样本登记计数。
    /// </summary>
    /// <param name="projectId">科研项目主键Id</param>
    /// <returns>RCT组别信息列表</returns>
    [HttpGet("rct/group/list"), DisplayName("心忆轻训RCT组别列表")]
    [XyAuthorize(XyRole.Research)]
    // 组别列表叠加在册分配人数：AssignedCount 让研究者一眼看到各组当前规模与失衡度。
    public async Task<List<XyRctGroupOutput>> RctGroupList([FromQuery] long projectId)
    {
        await EnsureResearchProjectAccess(projectId);

        var groups = await _groupRep.AsQueryable()
            .Where(u => u.ProjectId == projectId)
            .OrderBy(u => u.GroupCode)
            .ToListAsync();

        // 动态统计各组当前已被分配分配的受试人数
        var assignedRows = await _participantRep.AsQueryable()
            .Where(u => u.ProjectId == projectId && u.RctGroupId != null)
            .GroupBy(u => u.RctGroupId)
            .Select(u => new { GroupId = u.RctGroupId, Count = SqlFunc.AggregateCount(u.Id) })
            .ToListAsync();

        var assignedMap = assignedRows.Where(u => u.GroupId.HasValue).ToDictionary(u => u.GroupId!.Value, u => u.Count);

        return groups.Select(u => new XyRctGroupOutput
        {
            Id = u.Id,
            ProjectId = u.ProjectId,
            GroupCode = u.GroupCode,
            BlindLabel = u.BlindLabel,
            Ratio = u.Ratio,
            IsLocked = u.IsLocked,
            AssignedCount = assignedMap.TryGetValue(u.Id, out var count) ? count : 0
        }).ToList();
    }

    /// <summary>
    /// 保存（新增/编辑）科研项目的 RCT 分组。
    /// 如果 RCT 组别已被锁定（IsLocked = true）或项目已锁库，则拒绝任何修改。
    /// </summary>
    /// <param name="input">RCT组别表单输入包</param>
    /// <returns>组别主键Id</returns>
    [HttpPost("rct/group"), DisplayName("心忆轻训保存RCT组别")]
    [XyAuthorize(XyRole.ResearchManager)]
    // 组别是盲态配置载体：保存前必须先过项目范围校验与锁库守卫，锁定后组别配置即固化证据。
    public async Task<long> SaveRctGroup(XyRctGroupInput input)
    {
        await EnsureResearchProjectAccess(input.ProjectId);

        // 锁库与分组锁定拦截
        await EnsureProjectWritable(input.ProjectId);

        input.GroupCode = input.GroupCode.Trim();
        input.BlindLabel = input.BlindLabel.Trim();

        // 组别编码在项目内唯一：编码进入随机化记录与报告，冲突会破坏分配口径与盲态核对。
        if (await _groupRep.IsAnyAsync(u => u.ProjectId == input.ProjectId && u.GroupCode == input.GroupCode && u.Id != input.Id))
            throw Oops.Oh("同一项目下RCT组别编码不能重复");

        // 更新分支双重防线：记录必须归属当前项目，且组别自身未锁定才允许修改。
        if (input.Id > 0)
        {
            var entity = await _groupRep.GetByIdAsync(input.Id) ?? throw Oops.Oh("RCT组别不存在");
            if (entity.ProjectId != input.ProjectId) throw Oops.Oh("RCT组别不属于所选项目");
            if (entity.IsLocked) throw Oops.Oh("RCT组别已锁定，不能修改");

            entity.GroupCode = input.GroupCode;
            entity.BlindLabel = input.BlindLabel;
            entity.Ratio = input.Ratio;
            await _groupRep.AsUpdateable(entity).UpdateColumns(u => new { u.GroupCode, u.BlindLabel, u.Ratio }).ExecuteCommandAsync();
            await WriteAudit("RctGroupSave", input.ProjectId, $"更新RCT组别：{input.GroupCode}/{input.BlindLabel}");
            return entity.Id;
        }

        // 分组已整体锁定（盲态固化）后禁止追加新组别，否则锁定后的组配置与随机化证据链不再一致。
        if (await _groupRep.IsAnyAsync(u => u.ProjectId == input.ProjectId && u.IsLocked))
            throw Oops.Oh("RCT分组已锁定，不能新增组别");

        // 新增组别默认未锁定，等待后续 LockRct 固锁盲态配置后进入证据链。
        var newEntity = await _groupRep.AsInsertable(new XyRctGroup
        {
            ProjectId = input.ProjectId,
            GroupCode = input.GroupCode,
            BlindLabel = input.BlindLabel,
            Ratio = input.Ratio
        }).ExecuteReturnEntityAsync();

        await WriteAudit("RctGroupSave", input.ProjectId, $"新增RCT组别：{input.GroupCode}/{input.BlindLabel}");
        return newEntity.Id;
    }

    /// <summary>
    /// 删除指定项目的某条 RCT 分组（仅限未锁库、未锁组且无任何被试分配到该组别的情况）。
    /// </summary>
    /// <param name="id">组别主键Id</param>
    [HttpDelete("rct/group/{id:long}"), DisplayName("心忆轻训删除RCT组别")]
    [XyAuthorize(XyRole.ResearchManager)]
    // 删除组别的两道不变量：项目未锁库且组别未锁定，同时无任何被试分配到该组。
    public async Task DeleteRctGroup(long id)
    {

        var entity = await _groupRep.GetByIdAsync(id) ?? throw Oops.Oh("RCT组别不存在");
        await EnsureResearchProjectAccess(entity.ProjectId);
        await EnsureProjectWritable(entity.ProjectId);

        // 组锁定后即构成盲态证据，禁止删除；已有分配记录的组删除会撕裂随机化追溯链。
        if (entity.IsLocked) throw Oops.Oh("RCT组别已锁定，不能删除");
        if (await _participantRep.IsAnyAsync(u => u.RctGroupId == id)) throw Oops.Oh("已有被试分配到该组别，不能删除");

        await _groupRep.DeleteAsync(entity);
        await WriteAudit("RctGroupDelete", entity.ProjectId, $"删除RCT组别：{entity.GroupCode}/{entity.BlindLabel}");
    }

    /// <summary>
    /// 分页查询被试的随机洗牌记录详情。
    /// 同理包含无阅览特权用户的被试编码模糊脱敏。
    /// </summary>
    /// <param name="input">分页查询对象</param>
    /// <returns>随机分组历史流水</returns>
    [HttpPost("rct/randomization/page"), DisplayName("心忆轻训随机分组记录分页")]
    [XyAuthorize(XyRole.Research)]
    // 随机化流水是审计证据：查询暴露种子与分层快照，供研究者复核随机过程是否符合方案。
    public async Task<SqlSugarPagedList<XyRctRandomizationOutput>> RandomizationPage(XyPageInput input)
    {

        // 与其余科研分页一致的脱敏口径：无原始数据特权的用户仅见掩码被试编号。
        var canViewRaw = await CanViewRawResearchData();
        var projectIds = await GetAuthorizedProjectIds();

        var page = await _randomRep.AsQueryable()
            .LeftJoin<XyParticipant>((u, p) => u.ParticipantId == p.Id)
            .LeftJoin<XyRctGroup>((u, p, g) => u.GroupId == g.Id)
            .WhereIF(projectIds != null, u => projectIds.Contains(u.ProjectId))
            .WhereIF(input.ProjectId.HasValue, u => u.ProjectId == input.ProjectId)
            .OrderByDescending(u => u.CreateTime)
            .Select((u, p, g) => new XyRctRandomizationOutput
            {
                Id = u.Id,
                ProjectId = u.ProjectId,
                ParticipantId = u.ParticipantId,
                ParticipantNo = p.ParticipantNo,
                GroupId = u.GroupId,
                GroupCode = g.GroupCode,
                BlindLabel = g.BlindLabel,
                RandomSeed = u.RandomSeed,
                StratifyJson = u.StratifyJson,
                CreateTime = u.CreateTime
            })
            .ToPagedListAsync(input.Page, input.PageSize);

        // 输出层按特权掩码被试编号，IsMasked 标记让前端直接呈现脱敏态而非自行判断。
        if (!canViewRaw)
        {
            foreach (var item in page.Items)
            {
                item.ParticipantId = 0;
                item.ParticipantNo = XyDataMasker.MaskCode(item.ParticipantNo);
                item.RandomSeed = "***";
                item.IsMasked = true;
            }
        }

        await WriteAudit("RctRandomizationRead", input.ProjectId, $"读取随机分组记录：Page={input.Page}, PageSize={input.PageSize}, Masked={!canViewRaw}");
        return page;
    }

    /// <summary>
    /// 获取当前研究项目的随机化平衡报告（各组样本比例、未分组与已分组人数分布等）。
    /// </summary>
    /// <param name="projectId">研究项目主键Id</param>
    /// <returns>分组平衡分析报告</returns>
    [HttpGet("rct/balance-report"), DisplayName("心忆轻训RCT分组平衡报告")]
    [XyAuthorize(XyRole.Research)]
    // 平衡报告是只读视图：仅统计与元数据聚合，不改动任何分配状态，可被随机化前后反复调用。
    public async Task<XyRctBalanceReportOutput> BalanceReport([FromQuery] long projectId)
    {
        await EnsureResearchProjectAccess(projectId);

        var report = await BuildBalanceReport(projectId);
        await WriteAudit("RctBalanceReportRead", projectId, $"读取RCT分组平衡报告：Assigned={report.AssignedParticipants}, Unassigned={report.UnassignedParticipants}");
        return report;
    }

    /// <summary>
    /// 执行项目被试的双盲 RCT 随机分组清洗（基于确定性伪随机数发生器）。
    /// 1. 种子防重现性：系统将根据 input.RandomSeed 字符串生成 SHA256 指纹转为唯一的 Random Seed，保障在输入相同种子时洗牌顺序一致（满足可复现要求）；
    /// 2. 比例适配：根据项目内配置的 RCT Group 比率（Ratio）进行人数均衡洗牌分配；
    /// 3. 特殊容错：如果项目下没配任何组别，自动兜底初始化创建 A(1):B(1) 两个均衡试验组。
    /// </summary>
    /// <param name="input">随机参数输入，包含文本种子与目标项目Id</param>
    /// <returns>洗牌平衡分配报告</returns>
    [HttpPost("rct/randomize"), DisplayName("心忆轻训执行RCT随机分组")]
    [UnitOfWork]
    [XyAuthorize(XyRole.ResearchManager)]
    // 分层随机化的核心写路径：区组内独立洗牌、种子确定性、比例加权槽，全程在事务内完成。
    public async Task<XyRctBalanceReportOutput> Randomize(XyRctRandomizeInput input)
    {
        var gate = ProjectLocks[HashCode.Combine(input.ProjectId) & 0x3F];
        await gate.WaitAsync();
        try
        {
            return await RandomizeCore(input);
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task<XyRctBalanceReportOutput> RandomizeCore(XyRctRandomizeInput input)
    {
        // 数据范围守卫：随机化必须限定在研究者被授权的项目内。
        await EnsureResearchProjectAccess(input.ProjectId);
        // 锁库守卫：已锁库项目的分配结构属于冻结数据，禁止重洗。
        await EnsureProjectWritable(input.ProjectId);

        // 随机种子是分配可复现性的唯一输入：归一化后强校验非空，空种子会让随机过程失去审计依据。
        input.RandomSeed = input.RandomSeed?.Trim();
        if (string.IsNullOrWhiteSpace(input.RandomSeed)) throw Oops.Oh("随机种子不能为空");
        // 读取全量组别配置作为分配比例来源；按 Id 升序展开加权槽，保证分配顺序确定。
        var groups = await _groupRep.AsQueryable().Where(u => u.ProjectId == input.ProjectId).OrderBy(u => u.Id).ToListAsync();

        // 自动容错：未建分组时一键初始化临床A/B双对照盲组
        if (groups.Count == 0)
        {
            var groupA = new XyRctGroup { ProjectId = input.ProjectId, GroupCode = "A", BlindLabel = "A组", Ratio = 1 };
            var groupB = new XyRctGroup { ProjectId = input.ProjectId, GroupCode = "B", BlindLabel = "B组", Ratio = 1 };
            await _groupRep.InsertRangeAsync(new List<XyRctGroup> { groupA, groupB });
            groups = await _groupRep.AsQueryable().Where(u => u.ProjectId == input.ProjectId).OrderBy(u => u.Id).ToListAsync();
        }

        // 锁定与比例合法性在洗牌前校验：锁定后重随机破坏盲态，非法比例会让加权槽分配失真。
        if (groups.Any(u => u.IsLocked)) throw Oops.Oh("RCT分组已锁定，不能重新随机");
        if (groups.Any(u => u.Ratio <= 0)) throw Oops.Oh("RCT组别比例必须大于0");

        // 筛选出所有在册活跃、且仍没有分配 RCT 分组的被试进行洗牌（排除已退出/匿名化/失访/冻结/结项被试，防止 PIPL 匿名化后被误重分或触发唯一索引冲突）
        var participants = await _participantRep.AsQueryable()
            .Where(u => u.ProjectId == input.ProjectId
                && u.RctGroupId == null
                && u.Status != XyParticipantStatusEnum.Withdrawn
                && u.Status != XyParticipantStatusEnum.Lost
                && u.Status != XyParticipantStatusEnum.Frozen
                && u.Status != XyParticipantStatusEnum.Completed)
            .OrderBy(u => new { u.CreateTime, u.Id })
            .ToListAsync();

        // 按照组比例展开生成带有加权比重的分组槽
        var weightedGroups = groups.SelectMany(u => Enumerable.Repeat(u, u.Ratio)).ToList();

        // 创建带有抗冲突 SHA256 转换的确定性伪随机数引擎（以保证在多次校验下只要种子固定，洗牌流完全一致）
        var baseSeed = XyHash.DeterministicSeed(input.RandomSeed);
        var records = new List<XyRandomizationRecord>();

        // 分层随机：按分层变量分桶，每桶内独立按 Ratio 加权随机分配
        var stratifyVars = input.StratifyVariables ?? new List<string>();
        var buckets = XyStratify.GroupByStrata(participants, stratifyVars, (p, v) =>
            v.ToLowerInvariant() switch { "gender" => p.Gender, "agerange" => p.AgeRange, "gradename" => p.GradeName, _ => null });

        // 每个分层桶用"全局种子+分层键"派生独立种子：桶间互不干扰，整体仍可复现且基线均衡。
        foreach (var bucket in buckets)
        {
            var bucketSeed = XyHash.DeterministicSeed(input.RandomSeed, bucket.Key);
            var rnd = new Random(bucketSeed);
            // 区组置换随机：每个区组独立洗牌，尾部不足一个区组时随机落组，避免固定偏向首组（单人分层桶尤甚）。
            var allocation = XyStratify.AllocatePermutedBlocks(bucket.Value.Count, weightedGroups, rnd);

            foreach (var (participant, group) in bucket.Value.Zip(allocation))
            {
                participant.RctGroupId = group.Id;

                // 写入分组分配日志，含分层变量快照
                records.Add(new XyRandomizationRecord
                {
                    ProjectId = input.ProjectId,
                    ParticipantId = participant.Id,
                    GroupId = group.Id,
                    RandomSeed = input.RandomSeed,
                    StratifyJson = stratifyVars.Count > 0 ? bucket.Key : null
                });
            }
        }

        // 批量回写分组归属并落随机化流水：同事务提交保证分组与证据要么同生要么同无。
        if (participants.Count > 0)
            await _participantRep.AsUpdateable(participants).UpdateColumns(u => u.RctGroupId).ExecuteCommandAsync();
        if (records.Count > 0) await _randomRep.InsertRangeAsync(records);

        // 审计记录种子与洗牌规模，形成随机化动作的完整证据链，支撑日后盲态复核。
        await WriteAudit("RctRandomize", input.ProjectId, $"执行RCT随机分组：Seed={input.RandomSeed}, Count={participants.Count}");
        return await BuildBalanceReport(input.ProjectId);
    }

    /// <summary>
    /// 锁定当前项目的 RCT 分组。
    /// 锁定后该项目的组比例配置与随机洗牌动作被永久固锁，防止后期违规干预盲态，契合GCP规范。
    /// </summary>
    /// <param name="input">包含项目Id</param>
    [HttpPost("rct/lock"), DisplayName("心忆轻训锁定RCT分组")]
    [UnitOfWork]
    [XyAuthorize(XyRole.ResearchManager)]
    // 分组锁定是盲态保护的终点动作：锁定后组配置与再随机被永久禁绝，契合 GCP 规范。
    public async Task LockRct(XyIdInput input)
    {
        var gate = ProjectLocks[HashCode.Combine(input.Id) & 0x3F];
        await gate.WaitAsync();
        try
        {
            await LockRctCore(input);
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task LockRctCore(XyIdInput input)
    {
        // 数据范围守卫：锁定动作同样限定在授权项目内。
        await EnsureResearchProjectAccess(input.Id);
        // 锁库守卫：数据锁库后组配置视为冻结证据，分组锁定动作亦不可在锁库后执行。
        await EnsureProjectWritable(input.Id);

        var groups = await _groupRep.AsQueryable().Where(u => u.ProjectId == input.Id).ToListAsync();
        // 锁定前强制存在组别：防止"空锁定"留下没有分配依据的固化状态。
        if (groups.Count == 0) throw Oops.Oh("请先配置RCT组别");

        // 整项目组别一次性固锁并审计组数：锁定状态即后续 Save/Delete/Randomize 的拒绝依据。
        foreach (var group in groups) group.IsLocked = true;
        await _groupRep.UpdateRangeAsync(groups);

        await WriteAudit("RctLock", input.Id, $"锁定RCT分组：GroupCount={groups.Count}");
    }

    /// <summary>
    /// 动态整合装配该项目的双盲各组分配平衡度指标报告。
    /// </summary>
    // 平衡报告装配：总量/已分/未分三口径与各组占比，AssignedRate 用于快速识别组间失衡。
    private async Task<XyRctBalanceReportOutput> BuildBalanceReport(long projectId)
    {
        var total = await _participantRep.AsQueryable().Where(u => u.ProjectId == projectId).CountAsync();
        var groups = await RctGroupList(projectId);
        var assigned = groups.Sum(u => u.AssignedCount);

        // 抓取上一轮开展随机化分组的历史记录元数据
        var lastRandom = await _randomRep.AsQueryable()
            .Where(u => u.ProjectId == projectId)
            .OrderByDescending(u => u.CreateTime)
            .Select(u => new { u.RandomSeed, u.CreateTime })
            .FirstAsync();

        // 各组占比以已分配人数为分母：未分配被试不参与占比，避免污染组间均衡读数。
        return new XyRctBalanceReportOutput
        {
            ProjectId = projectId,
            TotalParticipants = total,
            AssignedParticipants = assigned,
            UnassignedParticipants = total - assigned,
            LastRandomSeed = lastRandom?.RandomSeed,
            LastRandomizedTime = lastRandom?.CreateTime,
            Groups = groups.Select(u => new XyRctBalanceGroupOutput
            {
                GroupId = u.Id,
                GroupCode = u.GroupCode,
                BlindLabel = u.BlindLabel,
                Ratio = u.Ratio,
                AssignedCount = u.AssignedCount,
                AssignedRate = assigned == 0 ? 0 : Math.Round(u.AssignedCount * 1m / assigned, 4)
            }).ToList()
        };
    }

    /// <summary>
    /// 科研端分页查询主动对照组阅读内容（仅限已授权研究项目）。
    /// </summary>
    [HttpPost("content/page"), DisplayName("心忆轻训科研对照内容分页")]
    [XyAuthorize(XyRole.Research)]
    public async Task<SqlSugarPagedList<XyControlContentOutput>> ControlContentPage(XyPageInput input)
    {
        var projectIds = await GetAuthorizedProjectIds();
        if (input.ProjectId.HasValue)
            await EnsureResearchProjectAccess(input.ProjectId.Value);

        return await _controlContentRep.AsQueryable()
            .WhereIF(projectIds != null, u => projectIds.Contains(u.ProjectId))
            .WhereIF(input.ProjectId.HasValue, u => u.ProjectId == input.ProjectId)
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword), u => u.Title.Contains(input.Keyword) || u.Content.Contains(input.Keyword))
            .OrderByDescending(u => u.CreateTime)
            .Select(u => new XyControlContentOutput
            {
                Id = u.Id,
                ProjectId = u.ProjectId,
                Title = u.Title,
                Content = u.Content,
                IsEnabled = u.IsEnabled,
                CreateTime = u.CreateTime
            })
            .ToPagedListAsync(input.Page, input.PageSize);
    }

    /// <summary>
    /// 科研管理员保存或更新主动对照组阅读内容（校验项目权限并写审计日志）。
    /// </summary>
    [HttpPost("content"), DisplayName("心忆轻训科研保存对照内容")]
    [XyAuthorize(XyRole.ResearchManager)]
    public async Task<long> SaveControlContent(XyControlContentInput input)
    {
        if (input.ProjectId <= 0) throw Oops.Oh("项目不能为空");
        await EnsureResearchProjectAccess(input.ProjectId);
        await EnsureProjectWritable(input.ProjectId);
        var title = input.Title?.Trim();
        var content = input.Content?.Trim();
        if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(content))
            throw Oops.Oh("标题和内容不能为空");

        if (input.Id > 0)
        {
            var existing = await _controlContentRep.GetByIdAsync(input.Id) ?? throw Oops.Oh("对照内容不存在");
            await EnsureResearchProjectAccess(existing.ProjectId);
            await EnsureProjectWritable(existing.ProjectId);
            existing.ProjectId = input.ProjectId;
            existing.Title = title;
            existing.Content = content;
            existing.IsEnabled = input.IsEnabled;
            await _controlContentRep.AsUpdateable(existing)
                .UpdateColumns(u => new { u.ProjectId, u.Title, u.Content, u.IsEnabled })
                .ExecuteCommandAsync();
            await WriteAudit("ResearchControlContentSave", input.ProjectId, $"更新对照内容：{input.Title}");
            return input.Id;
        }

        var newEntity = await _controlContentRep.AsInsertable(new XyControlContent
        {
            ProjectId = input.ProjectId,
            Title = title,
            Content = content,
            IsEnabled = input.IsEnabled
        }).ExecuteReturnEntityAsync();
        await WriteAudit("ResearchControlContentSave", input.ProjectId, $"新增对照内容：{input.Title}");
        return newEntity.Id;
    }
}
