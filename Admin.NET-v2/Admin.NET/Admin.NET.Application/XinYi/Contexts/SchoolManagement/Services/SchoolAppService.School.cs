using System.ComponentModel;
using Furion.FriendlyException;
using Mapster;
using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// SchoolAppService — 学校/班级/教师候选分部。
/// 负责学校基本信息的管理、班级与教师关联配置的分页查询与 CRUD。
/// </summary>
public partial class SchoolAppService
{
    /// <summary>
    /// 获取学校分页列表。
    /// 支持按学校名称或编码关键字模糊搜索，默认按创建时间倒序排列。
    /// </summary>
    /// <param name="input">分页查询输入参数，含 Keyword（关键字）、Page、PageSize</param>
    /// <returns>学校分页列表，每条记录附带该学校下的班级数量（ClassCount）</returns>
    [HttpPost("school/page"), DisplayName("心忆轻训学校分页")]
    public async Task<SqlSugarPagedList<XyAdminSchoolOutput>> SchoolPage(XyPageInput input)
    {
        // 管理端列表默认按创建时间倒序，让最新配置优先出现在前面。
        var page = await _schoolRep.AsQueryable()
            // WhereIF：当条件满足时加入 WHERE 子句，是 SqlSugar 的条件查询语法糖
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword), u => u.Name.Contains(input.Keyword) || u.Code.Contains(input.Keyword))
            .OrderByDescending(u => u.CreateTime)
            .Select(u => new XyAdminSchoolOutput
            {
                Id = u.Id,
                Name = u.Name,
                Code = u.Code,
                ContactName = u.ContactName,
                ContactPhone = u.ContactPhone,
                Remark = u.Remark,
                CreateTime = u.CreateTime
            })
            .ToPagedListAsync(input.Page, input.PageSize);

        var schoolIds = page.Items.Select(item => item.Id).ToList();
        var classCounts = schoolIds.Count == 0
            ? new Dictionary<long, int>()
            : (await _classRep.AsQueryable()
                    .Where(item => schoolIds.Contains(item.SchoolId))
                    .GroupBy(item => item.SchoolId)
                    .Select(item => new { SchoolId = item.SchoolId, Count = SqlFunc.AggregateCount(item.Id) })
                    .ToListAsync())
                .ToDictionary(item => item.SchoolId, item => item.Count);

        foreach (var item in page.Items)
            item.ClassCount = classCounts.GetValueOrDefault(item.Id);
        return page;
    }

    /// <summary>
    /// 新增学校。
    /// 先校验学校编码唯一性，再执行插入操作并返回新记录的 Id。
    /// </summary>
    /// <param name="input">新增学校参数实体</param>
    /// <returns>新增学校的自增主键 Id</returns>
    [HttpPost("school"), DisplayName("心忆轻训新增学校")]
    public async Task<long> AddSchool(AddXySchoolInput input)
    {
        // 校验学校编码唯一性：数据库层面有唯一索引，业务层也做一次友好提示
        if (await _schoolRep.IsAnyAsync(u => u.Code == input.Code))
            throw Oops.Oh("学校编码已存在");

        // 📘 Adapt&lt;T&gt;() 是 Mapster 的扩展方法，用于将源对象映射到目标类型的新实例。
        // Mapster 是 Furion 默认集成的对象映射工具，性能优于 AutoMapper。
        var entity = input.Adapt<XySchool>();
        var newEntity = await _schoolRep.AsInsertable(entity).ExecuteReturnEntityAsync();
        return newEntity.Id;
    }

    /// <summary>
    /// 更新学校信息。
    /// 先校验编码唯一性（排除自身），再执行更新。
    /// </summary>
    /// <param name="input">更新学校参数实体</param>
    [HttpPut("school"), DisplayName("心忆轻训更新学校")]
    public async Task UpdateSchool(UpdateXySchoolInput input)
    {
        if (!await _schoolRep.IsAnyAsync(u => u.Id == input.Id))
            throw Oops.Oh("学校不存在");
        // 校验编码唯一性（排除自身当前记录）
        if (await _schoolRep.IsAnyAsync(u => u.Code == input.Code && u.Id != input.Id))
            throw Oops.Oh("学校编码已存在");

        // 📘 IgnoreColumns(true)：SqlSugar 的更新方法，
        // true 表示忽略实体中标记为 Ignore 的列以及 IsFirst、TenantId 等公共字段，
        // 只更新业务字段，保证租户和时间戳字段不被覆盖。
        await _schoolRep.AsUpdateable(input.Adapt<XySchool>()).IgnoreColumns(true).ExecuteCommandAsync();
    }

    /// <summary>
    /// 删除学校（仅限管理员）。
    /// 执行逻辑删除（标记 IsDelete = true），实际数据仍保留在数据库中。
    /// </summary>
    /// <param name="id">待删除学校的唯一主键 Id</param>
    [HttpDelete("school/{id:long}"), DisplayName("心忆轻训删除学校")]
    public async Task DeleteSchool(long id)
    {
        // 校验学校实体存在性
        var entity = await _schoolRep.GetByIdAsync(id) ?? throw Oops.Oh("学校不存在");

        // 引用保护（规范 1.3）：存在关联班级、科研项目或在册被试时禁止删除学校，防止子表数据孤儿化
        if (await _classRep.IsAnyAsync(u => u.SchoolId == id))
            throw Oops.Oh("学校下仍有班级，请先删除或迁移班级后再删除");
        if (await _projectRep.IsAnyAsync(u => u.SchoolId == id))
            throw Oops.Oh("学校下仍有科研项目关联，请先迁移或解绑项目后再删除");
        if (await _participantRep.IsAnyAsync(u => u.SchoolId == id))
            throw Oops.Oh("学校已有被试关联，请先迁移被试后再删除");

        // 📘 DeleteAsync()：SqlSugar 的删除方法。
        // 由于 EntityBaseTenantOrgDel 基类中 IsDelete 字段标记了 [SugarColumn(IsDelete = true)]，
        // SqlSugar 会自动执行 UPDATE SET IsDelete=1 而非 DELETE FROM。
        await _schoolRep.DeleteAsync(entity);
    }

    /// <summary>
    /// 获取班级分页列表。
    /// 支持按学校筛选和关键字搜索，展示教师名称（脱敏）和被试学生数量。
    /// </summary>
    /// <param name="input">分页查询入参，含 SchoolId、Keyword、Page、PageSize</param>
    /// <returns>班级分页列表，包含教师脱敏名称和在册被试数量</returns>
    [HttpPost("class/page"), DisplayName("心忆轻训班级分页")]
    public async Task<SqlSugarPagedList<XyAdminClassOutput>> ClassPage(XyPageInput input)
    {
        // 基础分页查询，不做 JOIN 以避免大数据量性能问题
        var page = await _classRep.AsQueryable()
            .WhereIF(input.SchoolId.HasValue, u => u.SchoolId == input.SchoolId)
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword), u => u.Name.Contains(input.Keyword))
            .OrderByDescending(u => u.CreateTime)
            .Select(u => new XyAdminClassOutput
            {
                Id = u.Id,
                SchoolId = u.SchoolId,
                GradeId = u.GradeId,
                Name = u.Name,
                TeacherUserId = u.TeacherUserId,
                AdvisorUserId = u.AdvisorUserId,
                CreateTime = u.CreateTime
            })
            .ToPagedListAsync(input.Page, input.PageSize);

        // 收集所有教师/班主任的 UserId，一次性查询用户名称（减少 N+1 查询）
        var userIds = page.Items
            .SelectMany(u => new[] { u.TeacherUserId, u.AdvisorUserId })
            .Where(u => u.HasValue && u.Value > 0)
            .Select(u => u!.Value)
            .Distinct()
            .ToList();

        // 查询系统用户表，将 Id 映射为脱敏后的显示名称
        var userNameMap = userIds.Count == 0
            ? new Dictionary<long, string>()
            : (await _sysUserRep.AsQueryable()
                    .Where(u => userIds.Contains(u.Id))
                    .Select(u => new { u.Id, u.RealName, u.Account })
                    .ToListAsync())
                .ToDictionary(u => u.Id, u => XyDataMasker.MaskName(string.IsNullOrWhiteSpace(u.RealName) ? u.Account : u.RealName));

        var classIds = page.Items.Select(item => item.Id).ToList();
        var participantCounts = classIds.Count == 0
            ? new Dictionary<long, int>()
            : (await _participantRep.AsQueryable()
                    .Where(item => classIds.Contains(item.ClassId))
                    .GroupBy(item => item.ClassId)
                    .Select(item => new { ClassId = item.ClassId, Count = SqlFunc.AggregateCount(item.Id) })
                    .ToListAsync())
                .ToDictionary(item => item.ClassId, item => item.Count);

        // 批量填充每个班级的在册被试总人数和脱敏后的教师/班主任名称。
        // 📘 XyDataMasker.MaskName：对姓名进行脱敏处理，如"张三"→"张*"，保护个人隐私。
        foreach (var item in page.Items)
        {
            item.ParticipantCount = participantCounts.GetValueOrDefault(item.Id);
            if (item.TeacherUserId.HasValue && userNameMap.TryGetValue(item.TeacherUserId.Value, out var teacherName))
                item.TeacherName = teacherName;
            if (item.AdvisorUserId.HasValue && userNameMap.TryGetValue(item.AdvisorUserId.Value, out var advisorName))
                item.AdvisorName = advisorName;
        }
        return page;
    }

    /// <summary>
    /// 新增班级。
    /// 先校验学校及教师引用有效性，再执行插入操作。
    /// </summary>
    /// <param name="input">新增班级参数实体</param>
    /// <returns>新增班级的自动递增主键 Id</returns>
    [HttpPost("class"), DisplayName("心忆轻训新增班级")]
    public async Task<long> AddClass(AddXyClassInput input)
    {
        // 校验学校 Id 和教师用户 Id 的引用有效性
        await ValidateClassReferences(input.SchoolId, input.TeacherUserId, input.AdvisorUserId);

        // 映射入参为实体并执行插入，返回包含自增 Id 的新实体
        var newEntity = await _classRep.AsInsertable(input.Adapt<XyClass>()).ExecuteReturnEntityAsync();
        return newEntity.Id;
    }

    /// <summary>
    /// 更新班级信息。
    /// 校验引用有效性后更新，自动忽略审计字段。
    /// </summary>
    /// <param name="input">更新班级参数实体</param>
    [HttpPut("class"), DisplayName("心忆轻训更新班级")]
    public async Task UpdateClass(UpdateXyClassInput input)
    {
        if (!await _classRep.IsAnyAsync(u => u.Id == input.Id))
            throw Oops.Oh("班级不存在");
        await ValidateClassReferences(input.SchoolId, input.TeacherUserId, input.AdvisorUserId);

        // 使用 IgnoreColumns(true) 忽略覆盖公共元数据审计列
        await _classRep.AsUpdateable(input.Adapt<XyClass>()).IgnoreColumns(true).ExecuteCommandAsync();
    }

    /// <summary>
    /// 删除班级。
    /// 已有被试关联时拒绝删除，避免破坏教师端和科研端的历史归属关系。
    /// </summary>
    /// <param name="id">待删除班级的唯一主键 Id</param>
    [HttpDelete("class/{id:long}"), DisplayName("心忆轻训删除班级")]
    public async Task DeleteClass(long id)
    {
        // 校验班级实体存在性
        var entity = await _classRep.GetByIdAsync(id) ?? throw Oops.Oh("班级不存在");
        
        // 检查班级下是否有在册被试，有则阻止删除防止数据孤立
        var participantCount = await _participantRep.AsQueryable().Where(u => u.ClassId == id).CountAsync();
        if (participantCount > 0)
            throw Oops.Oh("班级已有被试关联，请先迁移被试后再删除");

        await _classRep.DeleteAsync(entity);
    }

    /// <summary>
    /// 查询可分配为心理教师或班主任的系统用户候选项。
    /// 支持按账号或真实姓名模糊搜索，最多返回 50 条。
    /// </summary>
    /// <param name="keyword">搜索关键字（可选），匹配账号或真实姓名</param>
    /// <returns>用户候选列表，展示格式为"真实姓名（账号）"</returns>
    [HttpGet("user/options"), DisplayName("心忆轻训教师候选用户")]
    public async Task<List<XyAdminUserOptionOutput>> UserOptions([FromQuery] string keyword = null)
    {
        // 📘 LINQ 链式查询：
        // Take(50) 限制最大返回条数，避免前端下拉框数据量过大。
        // Select 投影到 DTO 类型，只查询需要的字段，减少网络传输。
        return await _sysUserRep.AsQueryable()
            .WhereIF(!string.IsNullOrWhiteSpace(keyword), u => u.Account.Contains(keyword) || u.RealName.Contains(keyword))
            .OrderBy(u => u.Account)
            .Take(50)
            .Select(u => new XyAdminUserOptionOutput
            {
                Id = u.Id,
                Account = u.Account,
                RealName = u.RealName,
                DisplayName = u.RealName + "（" + u.Account + "）"
            })
            .ToListAsync();
    }

    /// <summary>
    /// 分页获取轻训任务定义列表（如 N-back 任务参数、Stroop 难度规则）。
    /// </summary>
    // （更多方法在 split files 中实现）

    /// <summary>
    /// 校验班级关联的学校与教师账号存在，防止裸 ID 误填造成不可用班级。
    /// </summary>
    /// <param name="schoolId">学校 Id</param>
    /// <param name="teacherUserId">心理教师用户 Id（可选）</param>
    /// <param name="advisorUserId">班主任用户 Id（可选）</param>
    /// <exception cref="Furion.FriendlyException.FriendlyException">引用不存在时抛出</exception>
    /// <remarks>
    /// 📘 防御式校验：
    /// 虽然数据库外键可以强制引用完整性，但 SQL 级别的错误提示对用户不友好。
    /// 业务层做显式校验并给出中文描述，提供更好的用户体验。
    /// </remarks>
    private async Task ValidateClassReferences(long schoolId, long? teacherUserId, long? advisorUserId)
    {
        if (!await _schoolRep.IsAnyAsync(u => u.Id == schoolId))
            throw Oops.Oh("学校不存在");
        if (teacherUserId.HasValue && teacherUserId.Value > 0 && !await _sysUserRep.IsAnyAsync(u => u.Id == teacherUserId.Value))
            throw Oops.Oh("心理教师账号不存在");
        if (advisorUserId.HasValue && advisorUserId.Value > 0 && !await _sysUserRep.IsAnyAsync(u => u.Id == advisorUserId.Value))
            throw Oops.Oh("班主任/辅导员账号不存在");
    }
}
