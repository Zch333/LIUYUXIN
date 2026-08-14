using System.ComponentModel;
using Furion.FriendlyException;
using Mapster;
using Microsoft.AspNetCore.Mvc;
using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// ResearchAppService — 研究项目与成员能力分部：项目 CRUD / 成员授权。
/// </summary>
public partial class ResearchAppService
{
    /// <summary>
    /// 获取科研项目分页列表。
    /// 仅展示当前登录人在项目成员中被明确授权的项目，包含项目内在册被试数与成员数的计数统计。
    /// </summary>
    /// <param name="input">分页与关键字参数</param>
    /// <returns>项目信息分页包装实体</returns>
    [HttpPost("project/page"), DisplayName("心忆轻训研究项目分页")]
    [XyAuthorize(XyRole.Research)]
    // 项目分页的权限语义：以成员表为授权白名单，未获授权的项目对科研用户完全不可见。
    public async Task<SqlSugarPagedList<XyProjectOutput>> ProjectPage(XyPageInput input)
    {
        var projectIds = await GetAuthorizedProjectIds();
        var status = input.Status.HasValue ? (XyReviewStatusEnum)input.Status.Value : default;

        // 查询条件逐项收敛：授权范围、状态、名称/编号关键字三者叠加，未授权项目经 WhereIF 直接过滤。
        var page = await _projectRep.AsQueryable()
            .WhereIF(projectIds != null, u => projectIds.Contains(u.Id))
            .WhereIF(input.Status.HasValue, u => u.Status == status)
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword), u => u.ProjectName.Contains(input.Keyword) || u.ProjectCode.Contains(input.Keyword))
            .OrderByDescending(u => u.CreateTime)
            .Select(u => new XyProjectOutput
            {
                Id = u.Id,
                ProjectName = u.ProjectName,
                ProjectCode = u.ProjectCode,
                PiUserId = u.PiUserId,
                SchoolId = u.SchoolId,
                StartDate = u.StartDate,
                EndDate = u.EndDate,
                SampleTarget = u.SampleTarget,
                TimePointConfigJson = u.TimePointConfigJson,
                Status = u.Status,
                CreateTime = u.CreateTime
            })
            .ToPagedListAsync(input.Page, input.PageSize);

        var pageProjectIds = page.Items.Select(item => item.Id).ToList();
        // 受试人数走批量分组聚合而非逐行查询，避免 N+1；空页短路跳过聚合查询。
        var participantCounts = pageProjectIds.Count == 0
            ? new Dictionary<long, int>()
            : (await _participantRep.AsQueryable()
                    .Where(item => pageProjectIds.Contains(item.ProjectId))
                    .GroupBy(item => item.ProjectId)
                    .Select(item => new { ProjectId = item.ProjectId, Count = SqlFunc.AggregateCount(item.Id) })
                    .ToListAsync())
                .ToDictionary(item => item.ProjectId, item => item.Count);
        // 成员数按同一批量聚合口径统计，与受试人数一并组装进分页输出，避免额外查询往返。
        var memberCounts = pageProjectIds.Count == 0
            ? new Dictionary<long, int>()
            : (await _projectMemberRep.AsQueryable()
                    .Where(item => pageProjectIds.Contains(item.ProjectId))
                    .GroupBy(item => item.ProjectId)
                    .Select(item => new { ProjectId = item.ProjectId, Count = SqlFunc.AggregateCount(item.Id) })
                    .ToListAsync())
                .ToDictionary(item => item.ProjectId, item => item.Count);

        // 批量填充项目下的受试人数与团队成员数量。
        foreach (var item in page.Items)
        {
            item.ParticipantCount = participantCounts.GetValueOrDefault(item.Id);
            item.MemberCount = memberCounts.GetValueOrDefault(item.Id);
        }
        return page;
    }

    /// <summary>
    /// 新增科研研究项目。
    /// 仅限科研管理员或更高权限操作。创建人将被自动授权为该项目的 PI 角色。
    /// </summary>
    /// <param name="input">项目新增数据包</param>
    /// <returns>新增的项目Id</returns>
    [HttpPost("project"), DisplayName("心忆轻训新增研究项目")]
    [XyAuthorize(XyRole.ResearchManager)]
    // 新增项目隐含领域规则：创建人自动成为项目 PI，保证项目自创建起即有法定科学负责人。
    public async Task<long> AddProject(AddXyProjectInput input)
    {
        // 先标准化输入再校验周期与唯一性：脏数据在进入持久化前全部拦截。
        NormalizeProjectInput(input);
        ValidateProjectPeriod(input.StartDate, input.EndDate);

        // 项目编号全库唯一性守卫：编码将进入导出、审计与随机化标识，跨项目冲突会污染证据链。
        if (await _projectRep.IsAnyAsync(u => u.ProjectCode == input.ProjectCode)) throw Oops.Oh("研究项目编号不能重复");

        var entity = input.Adapt<XyProject>();
        // PI 缺省为当前操作者：确保 PI 非空——PI 是成员删除防护、审计归属与数据范围判定的锚点。
        entity.PiUserId ??= _accessGuard.UserId; // 默认为当前操作者

        var newEntity = await _projectRep.AsInsertable(entity).ExecuteReturnEntityAsync();

        // 联动将 PI 自动关联作为该科研项目的项目成员
        await EnsureProjectMember(newEntity.Id, entity.PiUserId.Value, "xinyi_pi");

        await WriteAudit("ResearchProjectCreate", newEntity.Id, $"新增研究项目：{newEntity.ProjectCode}/{newEntity.ProjectName}");
        return newEntity.Id;
    }

    /// <summary>
    /// 更新科研项目的核心元数据。
    /// 仅限科研管理员，且受制于项目的数据防越权限制。
    /// </summary>
    /// <param name="input">项目编辑数据包</param>
    [HttpPut("project"), DisplayName("心忆轻训更新研究项目")]
    [XyAuthorize(XyRole.ResearchManager)]
    // 更新前先过数据范围校验：科研管理员亦只能修改自己被授权访问的项目元数据。
    public async Task UpdateProject(UpdateXyProjectInput input)
    {
        await EnsureResearchProjectAccess(input.Id);

        // 复用与新增一致的标准化与周期校验，保证两条写路径规则等价、不可绕过。
        NormalizeProjectInput(input);
        ValidateProjectPeriod(input.StartDate, input.EndDate);

        // 编号唯一性排除自身：允许原编号回填提交，仅拦截与其他项目的编号冲突。
        if (await _projectRep.IsAnyAsync(u => u.ProjectCode == input.ProjectCode && u.Id != input.Id)) throw Oops.Oh("研究项目编号不能重复");

        // 逐字段白名单赋值：仅核心元数据可改，状态与锁库版本等受控字段不进入更新范围。
        var entity = await _projectRep.GetByIdAsync(input.Id) ?? throw Oops.Oh("研究项目不存在");
        entity.ProjectName = input.ProjectName;
        entity.ProjectCode = input.ProjectCode;
        entity.PiUserId = input.PiUserId;
        entity.SchoolId = input.SchoolId;
        entity.StartDate = input.StartDate;
        entity.EndDate = input.EndDate;
        entity.SampleTarget = input.SampleTarget;
        entity.TimePointConfigJson = input.TimePointConfigJson;

        await _projectRep.AsUpdateable(entity).UpdateColumns(u => new { u.ProjectName, u.ProjectCode, u.PiUserId, u.SchoolId, u.StartDate, u.EndDate, u.SampleTarget, u.TimePointConfigJson }).ExecuteCommandAsync();

        // 如果更换了 PI 关联关系，自动刷新项目成员表中的角色登记
        if (input.PiUserId.HasValue) await EnsureProjectMember(input.Id, input.PiUserId.Value, "xinyi_pi");

        await WriteAudit("ResearchProjectUpdate", input.Id, $"更新研究项目：{input.ProjectCode}/{input.ProjectName}");
    }

    /// <summary>
    /// 归档关闭研究项目（将项目状态置为 Closed）。
    /// </summary>
    /// <param name="input">包含要归档的项目Id</param>
    [HttpPost("project/archive"), DisplayName("心忆轻训归档研究项目")]
    [XyAuthorize(XyRole.ResearchManager)]
    // 归档是幂等状态流转：已 Closed 直接返回，重复调用不产生任何副作用。
    public async Task ArchiveProject(XyIdInput input)
    {
        await EnsureResearchProjectAccess(input.Id);

        var entity = await _projectRep.GetByIdAsync(input.Id) ?? throw Oops.Oh("研究项目不存在");
        if (entity.Status == XyReviewStatusEnum.Closed) return;

        // 项目归档不受锁库拦截：锁库冻结的是原始实验数据，项目生命周期仍可正常收敛。
        entity.Status = XyReviewStatusEnum.Closed;
        await _projectRep.AsUpdateable(entity).UpdateColumns(u => u.Status).ExecuteCommandAsync();

        await WriteAudit("ResearchProjectArchive", input.Id, $"归档研究项目：{entity.ProjectCode}/{entity.ProjectName}");
    }

    /// <summary>
    /// 获取某科研项目下已经被授权加入的全部项目成员及角色分工。
    /// </summary>
    /// <param name="projectId">科研项目主键Id</param>
    /// <returns>项目成员信息列表</returns>
    [HttpGet("project/member/list"), DisplayName("心忆轻训项目成员列表")]
    [XyAuthorize(XyRole.Research)]
    // 成员列表同样收口于数据范围校验：只能查看自己有权访问项目的成员构成与角色分工。
    public async Task<List<XyProjectMemberOutput>> ProjectMemberList([FromQuery] long projectId)
    {
        await EnsureResearchProjectAccess(projectId);

        var members = await _projectMemberRep.AsQueryable()
            .Where(u => u.ProjectId == projectId)
            .OrderBy(u => u.RoleCode)
            .Select(u => new XyProjectMemberOutput
            {
                Id = u.Id,
                ProjectId = u.ProjectId,
                UserId = u.UserId,
                RoleCode = u.RoleCode,
                CreateTime = u.CreateTime
            })
            .ToListAsync();

        var userIds = members.Select(u => u.UserId).Distinct().ToList();
        // 批量补齐用户账号与姓名，姓名在服务端输出前完成脱敏，前端拿到的已是掩码值。
        var userMap = userIds.Count == 0
            ? new Dictionary<long, (string Account, string RealName)>()
            : (await _sysUserRep.AsQueryable()
                    .Where(u => userIds.Contains(u.Id))
                    .Select(u => new { u.Id, u.Account, u.RealName })
                    .ToListAsync())
                .ToDictionary(u => u.Id, u => (u.Account, u.RealName));

        foreach (var member in members)
        {
            if (!userMap.TryGetValue(member.UserId, out var user)) continue;
            member.Account = user.Account;
            member.RealName = XyDataMasker.MaskName(string.IsNullOrWhiteSpace(user.RealName) ? user.Account : user.RealName);
        }

        return members;
    }

    /// <summary>
    /// 保存或修改科研项目的项目成员角色授权。
    /// 成员角色包括：xinyi_project_owner（项目发起人）、xinyi_pi（主要研究者）、xinyi_data_analyst（数据分析师）、xinyi_demo_viewer（仅脱敏演示）。
    /// </summary>
    /// <param name="input">项目成员录入对象</param>
    /// <returns>保存的记录主键Id</returns>
    [HttpPost("project/member"), DisplayName("心忆轻训保存项目成员")]
    [XyAuthorize(XyRole.ResearchManager)]
    // 成员授权的防越权要点：先过项目范围校验，再校验角色词库与用户存在性，最后区分新增/更新两分支。
    public async Task<long> SaveProjectMember(XyProjectMemberInput input)
    {
        await EnsureResearchProjectAccess(input.ProjectId);

        // 角色码先归一化再入词库校验，防止首尾空白绕过受限角色比对。
        input.RoleCode = input.RoleCode.Trim();
        ValidateProjectMemberRole(input.RoleCode); // 验证角色规范

        // 目标用户必须在系统内存在，且同一项目不得重复登记同一用户——授权三元组唯一。
        if (!await _sysUserRep.IsAnyAsync(u => u.Id == input.UserId)) throw Oops.Oh("项目成员用户不存在");
        if (await _projectMemberRep.IsAnyAsync(u => u.ProjectId == input.ProjectId && u.UserId == input.UserId && u.Id != input.Id))
            throw Oops.Oh("该用户已是项目成员，请直接编辑成员角色");

        // 更新分支强制校验成员归属项目：防止借主键篡改把成员记录挪进无权访问的项目。
        if (input.Id > 0)
        {
            var entity = await _projectMemberRep.GetByIdAsync(input.Id) ?? throw Oops.Oh("项目成员不存在");
            if (entity.ProjectId != input.ProjectId) throw Oops.Oh("项目成员不属于所选项目");
            entity.UserId = input.UserId;
            entity.RoleCode = input.RoleCode;
            await _projectMemberRep.AsUpdateable(entity).UpdateColumns(u => new { u.UserId, u.RoleCode }).ExecuteCommandAsync();
            await WriteAudit("ResearchProjectMemberSave", input.ProjectId, $"更新项目成员：UserId={input.UserId}, Role={input.RoleCode}");
            return entity.Id;
        }

        // 新增分支直接建立"项目-用户-角色"授权关系，成为后续所有数据范围校验的判定依据。
        var newEntity = await _projectMemberRep.AsInsertable(new XyProjectMember
        {
            ProjectId = input.ProjectId,
            UserId = input.UserId,
            RoleCode = input.RoleCode
        }).ExecuteReturnEntityAsync();

        await WriteAudit("ResearchProjectMemberSave", input.ProjectId, $"新增项目成员：UserId={input.UserId}, Role={input.RoleCode}");
        return newEntity.Id;
    }

    /// <summary>
    /// 将某位团队成员移出科研项目。
    /// 安全防御：PI 为项目的法定科学负责人，禁止将项目 PI 直接删除，除非在更新项目时指派了其他 PI。
    /// </summary>
    /// <param name="id">项目成员主键Id</param>
    [HttpDelete("project/member/{id:long}"), DisplayName("心忆轻训删除项目成员")]
    [XyAuthorize(XyRole.ResearchManager)]
    // 删除成员的硬约束：先按成员记录反查项目再做范围校验，权限判定基于数据库事实而非入参。
    public async Task DeleteProjectMember(long id)
    {

        var entity = await _projectMemberRep.GetByIdAsync(id) ?? throw Oops.Oh("项目成员不存在");
        await EnsureResearchProjectAccess(entity.ProjectId);

        // 取项目核对 PI 归属：删除前必须确认目标成员是否身兼项目 PI。
        var project = await _projectRep.GetByIdAsync(entity.ProjectId) ?? throw Oops.Oh("研究项目不存在");
        // 锁住 PI 成员删除限制
        if (project.PiUserId == entity.UserId && entity.RoleCode == "xinyi_pi") throw Oops.Oh("不能删除项目PI成员，请先调整项目PI");

        // 解除授权关系并留痕：删除动作写入审计，保证成员变更全程可追溯。
        await _projectMemberRep.DeleteAsync(entity);
        await WriteAudit("ResearchProjectMemberDelete", entity.ProjectId, $"删除项目成员：UserId={entity.UserId}, Role={entity.RoleCode}");
    }

    /// <summary>
    /// 确保某位科研人员被配置进项目成员表，且角色与登记一致。
    /// </summary>
    // 幂等成员登记：已存在则仅在角色漂移时纠正，保证项目创建/更新路径可安全重复执行。
    private async Task EnsureProjectMember(long projectId, long userId, string roleCode)
    {
        var member = await _projectMemberRep.AsQueryable().FirstAsync(u => u.ProjectId == projectId && u.UserId == userId);
        // 首次登记直接建立授权关系；已登记成员仅当角色不一致时才更新，避免无意义写库。
        if (member == null)
        {
            await _projectMemberRep.InsertAsync(new XyProjectMember
            {
                ProjectId = projectId,
                UserId = userId,
                RoleCode = roleCode
            });
            return;
        }

        if (member.RoleCode != roleCode)
        {
            member.RoleCode = roleCode;
            await _projectMemberRep.AsUpdateable(member).UpdateColumns(u => u.RoleCode).ExecuteCommandAsync();
        }
    }

    /// <summary>
    /// 清洗并标准化项目录入的基本文本参数。
    /// </summary>
    private static void NormalizeProjectInput(AddXyProjectInput input)
    {
        input.ProjectName = input.ProjectName?.Trim();
        input.ProjectCode = input.ProjectCode?.Trim();
        input.TimePointConfigJson = input.TimePointConfigJson?.Trim();
        if (input.SampleTarget < 0) throw Oops.Oh("样本目标不能为负数");
        if (string.IsNullOrWhiteSpace(input.ProjectName)) throw Oops.Oh("研究项目名称不能为空");
        if (string.IsNullOrWhiteSpace(input.ProjectCode)) throw Oops.Oh("研究项目编号不能为空");
    }

    /// <summary>
    /// 验证项目活动起止期的逻辑合理性。
    /// </summary>
    private static void ValidateProjectPeriod(DateTime? startDate, DateTime? endDate)
    {
        if (startDate.HasValue && endDate.HasValue && endDate.Value.Date < startDate.Value.Date)
            throw Oops.Oh("项目结束日期不能早于开始日期");
    }

    /// <summary>
    /// 校验添加的项目协作者角色登记是否符合临床系统受限词库要求。
    /// </summary>
    private static void ValidateProjectMemberRole(string roleCode)
    {
        if (!XyResearchAccessPolicy.IsValidProjectMemberRole(roleCode)) throw Oops.Oh("项目成员角色不在允许范围内");
    }
}
