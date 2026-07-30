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
    /// <summary>
    /// 获取指定科研项目下的 RCT 分组列表及当前组的被试样本登记计数。
    /// </summary>
    /// <param name="projectId">科研项目主键Id</param>
    /// <returns>RCT组别信息列表</returns>
    [HttpGet("rct/group/list"), DisplayName("心忆轻训RCT组别列表")]
    [XyAuthorize(XyRole.Research)]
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
    public async Task<long> SaveRctGroup(XyRctGroupInput input)
    {
        await EnsureResearchProjectAccess(input.ProjectId);

        // 锁库与分组锁定拦截
        await EnsureProjectWritable(input.ProjectId);

        input.GroupCode = input.GroupCode.Trim();
        input.BlindLabel = input.BlindLabel.Trim();

        if (await _groupRep.IsAnyAsync(u => u.ProjectId == input.ProjectId && u.GroupCode == input.GroupCode && u.Id != input.Id))
            throw Oops.Oh("同一项目下RCT组别编码不能重复");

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
    public async Task DeleteRctGroup(long id)
    {

        var entity = await _groupRep.GetByIdAsync(id) ?? throw Oops.Oh("RCT组别不存在");
        await EnsureResearchProjectAccess(entity.ProjectId);
        await EnsureProjectWritable(entity.ProjectId);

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
    public async Task<SqlSugarPagedList<XyRctRandomizationOutput>> RandomizationPage(XyPageInput input)
    {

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

        if (!canViewRaw)
        {
            foreach (var item in page.Items)
            {
                item.ParticipantNo = XyDataMasker.MaskCode(item.ParticipantNo);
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
    public async Task<XyRctBalanceReportOutput> Randomize(XyRctRandomizeInput input)
    {
        await EnsureResearchProjectAccess(input.ProjectId);
        await EnsureProjectWritable(input.ProjectId);

        input.RandomSeed = input.RandomSeed?.Trim();
        if (string.IsNullOrWhiteSpace(input.RandomSeed)) throw Oops.Oh("随机种子不能为空");
        var groups = await _groupRep.AsQueryable().Where(u => u.ProjectId == input.ProjectId).OrderBy(u => u.Id).ToListAsync();

        // 自动容错：未建分组时一键初始化临床A/B双对照盲组
        if (groups.Count == 0)
        {
            var groupA = new XyRctGroup { ProjectId = input.ProjectId, GroupCode = "A", BlindLabel = "A组", Ratio = 1 };
            var groupB = new XyRctGroup { ProjectId = input.ProjectId, GroupCode = "B", BlindLabel = "B组", Ratio = 1 };
            await _groupRep.InsertRangeAsync(new List<XyRctGroup> { groupA, groupB });
            groups = await _groupRep.AsQueryable().Where(u => u.ProjectId == input.ProjectId).OrderBy(u => u.Id).ToListAsync();
        }

        if (groups.Any(u => u.IsLocked)) throw Oops.Oh("RCT分组已锁定，不能重新随机");
        if (groups.Any(u => u.Ratio <= 0)) throw Oops.Oh("RCT组别比例必须大于0");

        // 筛选出所有在册、且仍没有分配 RCT 分组的被试学生进行洗牌
        var participants = await _participantRep.AsQueryable()
            .Where(u => u.ProjectId == input.ProjectId && u.RctGroupId == null)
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

        foreach (var bucket in buckets)
        {
            var bucketSeed = XyHash.DeterministicSeed(input.RandomSeed, bucket.Key);
            var rnd = new Random(bucketSeed);
            var shuffled = FisherYatesShuffle(bucket.Value, rnd);

            foreach (var item in shuffled.Select((value, index) => new { value, index }))
            {
                var group = weightedGroups[item.index % weightedGroups.Count];
                item.value.RctGroupId = group.Id;

                // 写入分组分配日志，含分层变量快照
                records.Add(new XyRandomizationRecord
                {
                    ProjectId = input.ProjectId,
                    ParticipantId = item.value.Id,
                    GroupId = group.Id,
                    RandomSeed = input.RandomSeed,
                    StratifyJson = stratifyVars.Count > 0 ? bucket.Key : null
                });
            }
        }

        if (participants.Count > 0)
            await _participantRep.AsUpdateable(participants).UpdateColumns(u => u.RctGroupId).ExecuteCommandAsync();
        if (records.Count > 0) await _randomRep.InsertRangeAsync(records);

        await WriteAudit("RctRandomize", input.ProjectId, $"执行RCT随机分组：Seed={input.RandomSeed}, Count={participants.Count}");
        return await BuildBalanceReport(input.ProjectId);
    }

    private static List<T> FisherYatesShuffle<T>(IEnumerable<T> source, Random random)
    {
        var items = source.ToList();
        for (var i = items.Count - 1; i > 0; i--)
        {
            var j = random.Next(i + 1);
            (items[i], items[j]) = (items[j], items[i]);
        }
        return items;
    }

    /// <summary>
    /// 锁定当前项目的 RCT 分组。
    /// 锁定后该项目的组比例配置与随机洗牌动作被永久固锁，防止后期违规干预盲态，契合GCP规范。
    /// </summary>
    /// <param name="input">包含项目Id</param>
    [HttpPost("rct/lock"), DisplayName("心忆轻训锁定RCT分组")]
    [XyAuthorize(XyRole.ResearchManager)]
    public async Task LockRct(XyIdInput input)
    {
        await EnsureResearchProjectAccess(input.Id);
        await EnsureProjectWritable(input.Id);

        var groups = await _groupRep.AsQueryable().Where(u => u.ProjectId == input.Id).ToListAsync();
        if (groups.Count == 0) throw Oops.Oh("请先配置RCT组别");

        foreach (var group in groups) group.IsLocked = true;
        await _groupRep.UpdateRangeAsync(groups);

        await WriteAudit("RctLock", input.Id, $"锁定RCT分组：GroupCount={groups.Count}");
    }

    /// <summary>
    /// 动态整合装配该项目的双盲各组分配平衡度指标报告。
    /// </summary>
    private async Task<XyRctBalanceReportOutput> BuildBalanceReport(long projectId)
    {
        var total = await _participantRep.AsQueryable().Where(u => u.ProjectId == projectId).CountAsync();
        var assigned = await _participantRep.AsQueryable().Where(u => u.ProjectId == projectId && u.RctGroupId != null).CountAsync();
        var groups = await RctGroupList(projectId);

        // 抓取上一轮开展随机化分组的历史记录元数据
        var lastRandom = await _randomRep.AsQueryable()
            .Where(u => u.ProjectId == projectId)
            .OrderByDescending(u => u.CreateTime)
            .Select(u => new { u.RandomSeed, u.CreateTime })
            .FirstAsync();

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
}
