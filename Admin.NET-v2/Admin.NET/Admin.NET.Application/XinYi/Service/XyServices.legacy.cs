#if false
using Admin.NET.Core;
using Admin.NET.Core.Service;
using Furion.DependencyInjection;
using Furion.DynamicApiController;
using Furion.FriendlyException;
using Mapster;
using Microsoft.AspNetCore.Mvc;
using SqlSugar;
using System.ComponentModel;
using System.Text.Json;
using Yitter.IdGenerator;

namespace Admin.NET.Application;

/// <summary>
/// 心忆轻训管理端服务。
/// 提供学校管理、班级管理、学生账号管理（生命周期与密码管理）、量表定义、任务和计划配置、知情同意等功能。
/// 仅允许具有 "xinyi_school_admin" 或 "xinyi_system_admin" 角色的特权用户通过 AccessGuard 进行访问。
/// </summary>
[ApiDescriptionSettings("心忆轻训管理端", Name = "XyAdmin", Order = 100)]
[Route("api/xinyi/admin")]
public class XyAdminService : IDynamicApiController, ITransient
{
    /// <summary>学校实体仓储</summary>
    private readonly SqlSugarRepository<XySchool> _schoolRep;
    /// <summary>班级实体仓储</summary>
    private readonly SqlSugarRepository<XyClass> _classRep;
    /// <summary>研究项目实体仓储</summary>
    private readonly SqlSugarRepository<XyProject> _projectRep;
    /// <summary>训练任务实体仓储</summary>
    private readonly SqlSugarRepository<XyTrainingTask> _taskRep;
    /// <summary>训练计划实体仓储</summary>
    private readonly SqlSugarRepository<XyTrainingPlan> _trainingPlanRep;
    /// <summary>量表定义实体仓储</summary>
    private readonly SqlSugarRepository<XyScale> _scaleRep;
    /// <summary>量表题目实体仓储</summary>
    private readonly SqlSugarRepository<XyScaleQuestion> _scaleQuestionRep;
    /// <summary>知情同意书模板实体仓储</summary>
    private readonly SqlSugarRepository<XyConsentTemplate> _consentTemplateRep;
    /// <summary>家长知情授权实体仓储</summary>
    private readonly SqlSugarRepository<XyGuardianConsent> _guardianConsentRep;
    /// <summary>训练刺激材料实体仓储</summary>
    private readonly SqlSugarRepository<XyStimulusMaterial> _stimulusRep;
    /// <summary>对照阅读内容实体仓储</summary>
    private readonly SqlSugarRepository<XyControlContent> _controlContentRep;
    /// <summary>危机风险等级规则仓储</summary>
    private readonly SqlSugarRepository<XyRiskRule> _riskRuleRep;
    /// <summary>操作安全审计日志仓储</summary>
    private readonly SqlSugarRepository<XyAuditEvent> _auditRep;
    /// <summary>被试学生档案实体仓储</summary>
    private readonly SqlSugarRepository<XyParticipant> _participantRep;
    /// <summary>导入账号批次记录仓储</summary>
    private readonly SqlSugarRepository<XyAccountBatch> _accountBatchRep;
    /// <summary>系统用户仓储，用于处理底层的登录名及加密凭证</summary>
    private readonly SqlSugarRepository<SysUser> _sysUserRep;
    /// <summary>系统内置用户管理服务</summary>
    private readonly SysUserService _sysUserService;
    /// <summary>当前操作人上下文管理器</summary>
    private readonly UserManager _userManager;
    /// <summary>权限守卫，用于校验访问控制角色及项目数据级别阻断</summary>
    private readonly XyAccessGuard _accessGuard;

    /// <summary>
    /// 构造函数，由 Furion 框架执行依赖注入
    /// </summary>
    public XyAdminService(
        SqlSugarRepository<XySchool> schoolRep,
        SqlSugarRepository<XyClass> classRep,
        SqlSugarRepository<XyProject> projectRep,
        SqlSugarRepository<XyTrainingTask> taskRep,
        SqlSugarRepository<XyTrainingPlan> trainingPlanRep,
        SqlSugarRepository<XyScale> scaleRep,
        SqlSugarRepository<XyScaleQuestion> scaleQuestionRep,
        SqlSugarRepository<XyConsentTemplate> consentTemplateRep,
        SqlSugarRepository<XyGuardianConsent> guardianConsentRep,
        SqlSugarRepository<XyStimulusMaterial> stimulusRep,
        SqlSugarRepository<XyControlContent> controlContentRep,
        SqlSugarRepository<XyRiskRule> riskRuleRep,
        SqlSugarRepository<XyAuditEvent> auditRep,
        SqlSugarRepository<XyParticipant> participantRep,
        SqlSugarRepository<XyAccountBatch> accountBatchRep,
        SqlSugarRepository<SysUser> sysUserRep,
        SysUserService sysUserService,
        UserManager userManager,
        XyAccessGuard accessGuard)
    {
        _schoolRep = schoolRep;
        _classRep = classRep;
        _projectRep = projectRep;
        _taskRep = taskRep;
        _trainingPlanRep = trainingPlanRep;
        _scaleRep = scaleRep;
        _scaleQuestionRep = scaleQuestionRep;
        _consentTemplateRep = consentTemplateRep;
        _guardianConsentRep = guardianConsentRep;
        _stimulusRep = stimulusRep;
        _controlContentRep = controlContentRep;
        _riskRuleRep = riskRuleRep;
        _auditRep = auditRep;
        _participantRep = participantRep;
        _accountBatchRep = accountBatchRep;
        _sysUserRep = sysUserRep;
        _sysUserService = sysUserService;
        _userManager = userManager;
        _accessGuard = accessGuard;
    }

    /// <summary>
    /// 获取学校分页列表。
    /// </summary>
    /// <param name="input">包含搜索关键字的分页查询输入参数</param>
    /// <returns>学校分页列表，包含关联班级数量统计</returns>
    [HttpPost("school/page"), DisplayName("心忆轻训学校分页")]
    public async Task<SqlSugarPagedList<XyAdminSchoolOutput>> SchoolPage(XyPageInput input)
    {
        // 查找满足关键字搜索的学校记录，按学校Id升序排序
        var page = await _schoolRep.AsQueryable()
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword), u => u.Name.Contains(input.Keyword) || u.Code.Contains(input.Keyword))
            .OrderBy(u => new { u.Id })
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

        // 遍历每所学校，动态查询班级表中该学校下的班级数量
        foreach (var item in page.Items)
            item.ClassCount = await _classRep.AsQueryable().Where(c => c.SchoolId == item.Id).CountAsync();
        return page;
    }

    /// <summary>
    /// 新增学校。
    /// </summary>
    /// <param name="input">新增学校参数实体</param>
    /// <returns>新学校的Id</returns>
    [HttpPost("school"), DisplayName("心忆轻训新增学校")]
    public async Task<long> AddSchool(AddXySchoolInput input)
    {
        // 校验唯一学校编码是否已经被占用
        if (await _schoolRep.IsAnyAsync(u => u.Code == input.Code)) throw Oops.Oh("学校编码已存在");
        
        // 映射入参到实体并执行插入
        var entity = input.Adapt<XySchool>();
        var newEntity = await _schoolRep.AsInsertable(entity).ExecuteReturnEntityAsync();
        return newEntity.Id;
    }

    /// <summary>
    /// 更新学校信息。
    /// </summary>
    /// <param name="input">更新学校参数实体</param>
    [HttpPut("school"), DisplayName("心忆轻训更新学校")]
    public async Task UpdateSchool(UpdateXySchoolInput input)
    {
        // 校验编码是否在其他学校记录中存在，防止重复
        if (await _schoolRep.IsAnyAsync(u => u.Code == input.Code && u.Id != input.Id)) throw Oops.Oh("学校编码已存在");
        
        // 使用 IgnoreColumns(true) 忽略租户、创建时间等底层系统审计字段的覆盖更新
        await _schoolRep.AsUpdateable(input.Adapt<XySchool>()).IgnoreColumns(true).ExecuteCommandAsync();
    }

    /// <summary>
    /// 删除学校（仅限管理员）。
    /// </summary>
    /// <param name="id">待删除学校的主键Id</param>
    [HttpDelete("school/{id:long}"), DisplayName("心忆轻训删除学校")]
    public async Task DeleteSchool(long id)
    {
        // 校验是否拥有管理员访问控制权限
        await _accessGuard.RequireAdminAccess();
        
        // 获取学校实体并检验存在性
        var entity = await _schoolRep.GetByIdAsync(id) ?? throw Oops.Oh("学校不存在");
        
        // 执行删除指令（如果是逻辑删除会自动标记 IsDelete 为 1）
        await _schoolRep.DeleteAsync(entity);
    }

    /// <summary>
    /// 获取班级分页列表。
    /// </summary>
    /// <param name="input">分页查询入参，支持根据学校Id筛选</param>
    /// <returns>班级分页列表，包含心理老师及班主任名称，及在册被试学生数量</returns>
    [HttpPost("class/page"), DisplayName("心忆轻训班级分页")]
    public async Task<SqlSugarPagedList<XyAdminClassOutput>> ClassPage(XyPageInput input)
    {
        // 通过左连接 SysUser 关联教师表与班主任表，以输出他们的真实姓名
        var page = await _classRep.AsQueryable()
            .LeftJoin<SysUser>((u, t) => u.TeacherUserId == t.Id)
            .LeftJoin<SysUser>((u, t, a) => u.AdvisorUserId == a.Id)
            .WhereIF(input.SchoolId.HasValue, u => u.SchoolId == input.SchoolId)
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword), u => u.Name.Contains(input.Keyword))
            .OrderBy(u => new { u.SchoolId, u.Id })
            .Select((u, t, a) => new XyAdminClassOutput
            {
                Id = u.Id,
                SchoolId = u.SchoolId,
                GradeId = u.GradeId,
                Name = u.Name,
                TeacherUserId = u.TeacherUserId,
                TeacherName = t.RealName,
                AdvisorUserId = u.AdvisorUserId,
                AdvisorName = a.RealName,
                CreateTime = u.CreateTime
            })
            .ToPagedListAsync(input.Page, input.PageSize);

        // 动态统计每个班级的在册被试总人数
        foreach (var item in page.Items)
            item.ParticipantCount = await _participantRep.AsQueryable().Where(p => p.ClassId == item.Id).CountAsync();
        return page;
    }

    /// <summary>
    /// 新增班级。
    /// </summary>
    /// <param name="input">新增班级参数实体</param>
    /// <returns>新增班级主键Id</returns>
    [HttpPost("class"), DisplayName("心忆轻训新增班级")]
    public async Task<long> AddClass(AddXyClassInput input)
    {
        // 映射班级实体并插入数据库返回新生成实体
        var newEntity = await _classRep.AsInsertable(input.Adapt<XyClass>()).ExecuteReturnEntityAsync();
        return newEntity.Id;
    }

    /// <summary>
    /// 更新班级信息。
    /// </summary>
    /// <param name="input">更新班级参数实体</param>
    [HttpPut("class"), DisplayName("心忆轻训更新班级")]
    public Task UpdateClass(UpdateXyClassInput input)
    {
        // 忽略公共元数据审计列进行更新
        return _classRep.AsUpdateable(input.Adapt<XyClass>()).IgnoreColumns(true).ExecuteCommandAsync();
    }

    /// <summary>
    /// 单个创建学生账号并开通对应的被试档案。
    /// </summary>
    /// <param name="input">包含账号名、姓名、关联项目与班级等信息</param>
    /// <returns>返回自动生成的账号密码凭证及被试编号</returns>
    [HttpPost("account/create"), DisplayName("心忆轻训创建学生账号")]
    public async Task<XyAccountProvisionOutput> CreateStudentAccount(CreateXyStudentAccountInput input)
    {
        // 鉴权：需要管理员权限
        await _accessGuard.RequireAdminAccess();
        
        // 调用核心私有逻辑生成系统用户与被试档案
        var output = await CreateStudentAccountCore(input, 1);
        
        // 写入安全审计日志
        await WriteAdminAudit("AccountCreate", output.ParticipantId, input.ProjectId, $"创建学生账号：{output.Account}/{output.ParticipantNo}");
        return output;
    }

    /// <summary>
    /// 批量导入学生账号并自动开通被试档案。
    /// 支持局部失败（例如单行格式校验或编号重复），汇总结果后返回给前端展示。
    /// </summary>
    /// <param name="input">包含要批量导入的行数据集合</param>
    /// <returns>导入的批次流水号，以及成功、失败的名单详情</returns>
    [HttpPost("account/import"), DisplayName("心忆轻训批量导入学生账号")]
    public async Task<XyAccountImportOutput> ImportStudentAccounts(XyStudentAccountImportInput input)
    {
        // 校验访问权限
        await _accessGuard.RequireAdminAccess();
        if (input.Rows.Count == 0) throw Oops.Oh("导入行不能为空");

        // 构造批次号：XYB前缀 + 时间戳 + 三位随机数
        var batchNo = $"XYB{DateTime.Now:yyyyMMddHHmmss}{Random.Shared.Next(100, 999)}";
        var output = new XyAccountImportOutput
        {
            BatchNo = batchNo,
            TotalCount = input.Rows.Count
        };

        // 迭代每行记录并尝试插入，记录结果
        foreach (var row in input.Rows.Select((value, index) => new { Value = value, Index = index }))
        {
            var rowNo = row.Value.RowNo > 0 ? row.Value.RowNo : row.Index + 1;
            try
            {
                // 将导入格式转换为通用开户输入结构并插入
                var provision = await CreateStudentAccountCore(ToCreateInput(row.Value), rowNo);
                output.SuccessRows.Add(provision);
            }
            catch (Exception ex)
            {
                // 如果单行发生异常（比如账号重复或项目不匹配），不阻断其他行，将其归入失败行
                output.FailedRows.Add(new XyAccountImportFailureOutput
                {
                    RowNo = rowNo,
                    Account = row.Value.Account,
                    ParticipantNo = row.Value.ParticipantNo,
                    ErrorMessage = ex.Message
                });
            }
        }

        output.SuccessCount = output.SuccessRows.Count;
        output.FailedCount = output.FailedRows.Count;
        var firstRow = input.Rows.First();
        
        // 落地本次导入的批次档案，方便日后整批管理或回滚
        var batch = await _accountBatchRep.AsInsertable(new XyAccountBatch
        {
            BatchNo = batchNo,
            ProjectId = firstRow.ProjectId,
            SchoolId = firstRow.SchoolId,
            TotalCount = output.TotalCount,
            SuccessCount = output.SuccessCount,
            FailedCount = output.FailedCount,
            OrgId = _userManager.OrgId,
            TenantId = _userManager.TenantId
        }).ExecuteReturnEntityAsync();
        output.BatchId = batch.Id;

        // 记录大表审计行为
        await WriteAdminAudit("AccountImport", null, firstRow.ProjectId, $"批量导入学生账号：成功{output.SuccessCount}，失败{output.FailedCount}",
            new { output.BatchNo, output.TotalCount, output.SuccessCount, output.FailedCount, output.FailedRows });
        return output;
    }

    /// <summary>
    /// 批量重置学生登录密码。
    /// 针对密码丢失的学生生成全新的10位去混淆初始随机密码。
    /// </summary>
    /// <param name="input">需要重置密码的被试档案Id集合</param>
    /// <returns>每个被试账号对应的新生成初始密码列表</returns>
    [HttpPost("account/reset-password"), DisplayName("心忆轻训重置学生密码")]
    public async Task<List<XyAccountProvisionOutput>> ResetStudentPasswords(XyAccountLifecycleInput input)
    {
        await _accessGuard.RequireAdminAccess();
        var participants = await GetLifecycleParticipants(input);
        var outputs = new List<XyAccountProvisionOutput>();
        
        foreach (var participant in participants)
        {
            // 检验被试是否在系统中有对应的账户映射
            var user = await _sysUserRep.GetByIdAsync(participant.UserId) ?? throw Oops.Oh($"被试{participant.ParticipantNo}关联账号不存在");
            
            // 重置底层系统账号的哈希密码，并获取明文随机码返回给前台分发
            var password = await _sysUserService.ResetPwd(new ResetPwdUserInput { Id = participant.UserId });
            outputs.Add(ToProvisionOutput(participant, user, password, "PasswordReset"));
            
            // 写入个案安全重置审计
            await WriteAdminAudit("AccountResetPassword", participant.Id, participant.ProjectId, $"重置学生密码：{user.Account}/{participant.ParticipantNo}");
        }
        return outputs;
    }

    /// <summary>
    /// 批量启用选中的学生账号。
    /// </summary>
    /// <param name="input">选中的被试档案Id集合</param>
    [HttpPost("account/enable"), DisplayName("心忆轻训启用学生账号")]
    public async Task EnableStudentAccounts(XyAccountLifecycleInput input)
    {
        await SetStudentAccountStatus(input, StatusEnum.Enable);
    }

    /// <summary>
    /// 批量禁用选中的学生账号并冻结其心理轻训状态。
    /// </summary>
    /// <param name="input">选中的被试档案Id集合</param>
    [HttpPost("account/disable"), DisplayName("心忆轻训禁用学生账号")]
    public async Task DisableStudentAccounts(XyAccountLifecycleInput input)
    {
        await SetStudentAccountStatus(input, StatusEnum.Disable);
    }

    /// <summary>
    /// 分页查询被试档案及登录账号（管理端专用）。
    /// </summary>
    /// <param name="input">包含项目Id、学校Id、班级Id及关键字的多维搜索入参</param>
    /// <returns>返回包含知情签署状态、心理危机风险等级的被试分页对象</returns>
    [HttpPost("participant/page"), DisplayName("心忆轻训被试分页")]
    public Task<SqlSugarPagedList<XyParticipantAccountOutput>> ParticipantPage(XyPageInput input)
    {
        return _participantRep.AsQueryable()
            .LeftJoin<SysUser>((u, a) => u.UserId == a.Id)
            .WhereIF(input.ProjectId.HasValue, u => u.ProjectId == input.ProjectId)
            .WhereIF(input.SchoolId.HasValue, u => u.SchoolId == input.SchoolId)
            .WhereIF(input.ClassId.HasValue, u => u.ClassId == input.ClassId)
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword), (u, a) => u.ParticipantNo.Contains(input.Keyword) || a.Account.Contains(input.Keyword) || a.RealName.Contains(input.Keyword))
            .OrderByDescending(u => u.CreateTime)
            .Select((u, a) => new XyParticipantAccountOutput
            {
                Id = u.Id,
                UserId = u.UserId,
                Account = a.Account,
                RealName = a.RealName,
                AccountStatus = a.Status,
                ParticipantNo = u.ParticipantNo,
                ProjectId = u.ProjectId,
                SchoolId = u.SchoolId,
                ClassId = u.ClassId,
                GradeName = u.GradeName,
                Gender = u.Gender,
                AgeRange = u.AgeRange,
                IsMinor = u.IsMinor,
                ConsentStatus = u.ConsentStatus,
                GuardianConsentStatus = u.GuardianConsentStatus,
                RiskLevel = u.RiskLevel,
                Status = u.Status
            })
            .ToPagedListAsync(input.Page, input.PageSize);
    }

    /// <summary>
    /// 开通系统登录账号及初始化被试档案的核心方法。
    /// </summary>
    /// <param name="input">注册参数输入实体</param>
    /// <param name="rowNo">Excel导入时的行号，方便定位校验错误；手动单个录入默认为1</param>
    /// <returns>开通成功后的账号详细凭证</returns>
    private async Task<XyAccountProvisionOutput> CreateStudentAccountCore(CreateXyStudentAccountInput input, int rowNo)
    {
        input.Account = input.Account?.Trim();
        input.RealName = input.RealName?.Trim();
        if (string.IsNullOrWhiteSpace(input.Account)) throw Oops.Oh("账号不能为空");
        if (string.IsNullOrWhiteSpace(input.RealName)) throw Oops.Oh("姓名不能为空");

        // 强校验关联的项目、学校、班级实体是否存在，确保数据完整性
        var project = await _projectRep.GetByIdAsync(input.ProjectId) ?? throw Oops.Oh("研究项目不存在");
        var school = await _schoolRep.GetByIdAsync(input.SchoolId) ?? throw Oops.Oh("学校不存在");
        var clazz = await _classRep.GetByIdAsync(input.ClassId) ?? throw Oops.Oh("班级不存在");
        
        // 校验层级逻辑：确保班级和项目都归属于目标学校下
        if (clazz.SchoolId != input.SchoolId) throw Oops.Oh("班级不属于所选学校");
        if (project.SchoolId.HasValue && project.SchoolId.Value != input.SchoolId) throw Oops.Oh("研究项目不属于所选学校");

        // 被试编号（去标识化）唯一码的生成及占位检查
        var participantNo = string.IsNullOrWhiteSpace(input.ParticipantNo)
            ? GenerateParticipantNo(project.ProjectCode)
            : input.ParticipantNo.Trim();
        if (await _participantRep.IsAnyAsync(u => u.ParticipantNo == participantNo && u.ProjectId == input.ProjectId))
            throw Oops.Oh("同一项目下被试编号已存在");

        // 确认初始密码（未提供时调用随机生成策略）
        var initialPassword = string.IsNullOrWhiteSpace(input.Password) ? GenerateInitialPassword() : input.Password.Trim();
        
        // 核心SysUser表入库，绑定内置学生角色权限
        var userId = await _sysUserService.AddUser(new AddUserInput
        {
            Account = input.Account,
            RealName = input.RealName,
            Password = initialPassword,
            OrgId = _userManager.OrgId,
            TenantId = _userManager.TenantId,
            RoleIdList = new List<long> { XyAccessGuard.StudentRoleId },
            ExtOrgIdList = new List<SysUserExtOrg>(),
            Status = StatusEnum.Enable,
            AccountType = AccountTypeEnum.NormalUser,
            OrderNo = 100
        });

        // 落地心忆轻训特有的被试档案
        var participant = new XyParticipant
        {
            UserId = userId,
            ParticipantNo = participantNo,
            ProjectId = input.ProjectId,
            SchoolId = input.SchoolId,
            ClassId = input.ClassId,
            GradeName = input.GradeName,
            Gender = input.Gender,
            AgeRange = input.AgeRange,
            IsMinor = input.IsMinor,
            // 未成年被试必须标记为 GuardianPending，等待监护人在移动端或者管理端线下补充纸质授权
            GuardianConsentStatus = input.IsMinor ? XyConsentStatusEnum.GuardianPending : XyConsentStatusEnum.OfflineGuardianConfirmed,
            OrgId = _userManager.OrgId,
            TenantId = _userManager.TenantId,
            Status = XyParticipantStatusEnum.PendingConsent
        };
        var newEntity = await _participantRep.AsInsertable(participant).ExecuteReturnEntityAsync();
        
        return new XyAccountProvisionOutput
        {
            RowNo = rowNo,
            Account = input.Account,
            RealName = input.RealName,
            UserId = userId,
            ParticipantId = newEntity.Id,
            ParticipantNo = newEntity.ParticipantNo,
            InitialPassword = initialPassword,
            Status = "Created"
        };
    }

    /// <summary>
    /// 将批量导入的原始Excel行转化为标准账号注册输入模型的映射方法。
    /// </summary>
    private static CreateXyStudentAccountInput ToCreateInput(XyStudentAccountImportRowInput input)
    {
        return new CreateXyStudentAccountInput
        {
            Account = input.Account,
            RealName = input.RealName,
            Password = input.Password,
            ProjectId = input.ProjectId,
            SchoolId = input.SchoolId,
            ClassId = input.ClassId,
            ParticipantNo = input.ParticipantNo,
            GradeName = input.GradeName,
            Gender = input.Gender,
            AgeRange = input.AgeRange,
            IsMinor = input.IsMinor
        };
    }

    /// <summary>
    /// 查询并检验生命周期变更所需的被试档案。
    /// </summary>
    private async Task<List<XyParticipant>> GetLifecycleParticipants(XyAccountLifecycleInput input)
    {
        if (input.ParticipantIds.Count == 0) throw Oops.Oh("请选择被试");
        var ids = input.ParticipantIds.Distinct().ToList();
        var participants = await _participantRep.AsQueryable().Where(u => ids.Contains(u.Id)).ToListAsync();
        if (participants.Count != ids.Count) throw Oops.Oh("部分被试不存在");
        return participants;
    }

    /// <summary>
    /// 协同控制系统登录账号状态与被试科研状态。
    /// 如果账号被禁用，对应的被试将被永久强制为 Frozen 状态，直到重新启用。
    /// </summary>
    private async Task SetStudentAccountStatus(XyAccountLifecycleInput input, StatusEnum status)
    {
        await _accessGuard.RequireAdminAccess();
        var participants = await GetLifecycleParticipants(input);
        
        foreach (var participant in participants)
        {
            // 修改系统底层的可登录状态
            await _sysUserService.SetStatus(new UserInput { Id = participant.UserId, Status = status });
            
            if (status == StatusEnum.Disable)
            {
                // 系统被禁，被试冻结
                participant.Status = XyParticipantStatusEnum.Frozen;
            }
            else if (participant.Status == XyParticipantStatusEnum.Frozen)
            {
                // 账号解除禁用，根据知情同意书的在线签署情况回退被试状态
                participant.Status = participant.ConsentStatus == XyConsentStatusEnum.Signed
                    ? XyParticipantStatusEnum.PendingBaseline
                    : XyParticipantStatusEnum.PendingConsent;
            }
            
            await _participantRep.AsUpdateable(participant).UpdateColumns(u => new { u.Status }).ExecuteCommandAsync();
            
            // 写入个案审计痕迹
            await WriteAdminAudit(status == StatusEnum.Enable ? "AccountEnable" : "AccountDisable", participant.Id, participant.ProjectId,
                $"{(status == StatusEnum.Enable ? "启用" : "禁用")}学生账号：{participant.ParticipantNo}");
        }
    }

    /// <summary>
    /// 创建开户输出凭证的映射模型。
    /// </summary>
    private static XyAccountProvisionOutput ToProvisionOutput(XyParticipant participant, SysUser user, string initialPassword, string status)
    {
        return new XyAccountProvisionOutput
        {
            Account = user.Account,
            RealName = user.RealName,
            UserId = participant.UserId,
            ParticipantId = participant.Id,
            ParticipantNo = participant.ParticipantNo,
            InitialPassword = initialPassword,
            Status = status
        };
    }

    /// <summary>
    /// 自动生成包含大小写和数字的 10 位强密码，剔除 0、O、I、L、1 等易混淆字符。
    /// </summary>
    private static string GenerateInitialPassword()
    {
        const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnpqrstuvwxyz23456789";
        return new string(Enumerable.Repeat(chars, 10).Select(s => s[Random.Shared.Next(s.Length)]).ToArray());
    }

    /// <summary>
    /// 基于科研项目编码 + 雪花高精度唯一ID，构造被试脱敏编号（以确保被试临床数据的去标识化）。
    /// </summary>
    private static string GenerateParticipantNo(string projectCode)
    {
        var prefix = new string((projectCode ?? "XY").Where(char.IsLetterOrDigit).Take(12).ToArray()).ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(prefix)) prefix = "XY";
        return $"{prefix}-{YitIdHelper.NextId()}";
    }

    /// <summary>
    /// 插入管理员层面的操作审计记录。
    /// </summary>
    private Task WriteAdminAudit(string action, long? participantId, long? projectId, string summary, object payload = null)
    {
        return _auditRep.InsertAsync(new XyAuditEvent
        {
            UserId = _userManager.UserId,
            ParticipantId = participantId,
            ProjectId = projectId,
            Action = action,
            Summary = summary,
            PayloadJson = payload == null ? null : JsonSerializer.Serialize(payload),
            EventTime = DateTime.Now
        });
    }

    /// <summary>
    /// 分页获取轻训任务定义列表（如 N-back 任务参数、Stroop 难度规则）。
    /// </summary>
    [HttpPost("task/page"), DisplayName("心忆轻训训练任务分页")]
    public Task<SqlSugarPagedList<XyAdminTaskOutput>> TaskPage(XyPageInput input)
    {
        return _taskRep.AsQueryable()
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword), u => u.Name.Contains(input.Keyword))
            .OrderByDescending(u => u.CreateTime)
            .Select(u => new XyAdminTaskOutput
            {
                Id = u.Id,
                Name = u.Name,
                TaskType = u.TaskType,
                Version = u.Version,
                IsEnabled = u.IsEnabled,
                CreateTime = u.CreateTime
            })
            .ToPagedListAsync(input.Page, input.PageSize);
    }

    /// <summary>
    /// 保存或修改训练任务定义（包含交互参数与自适应规则配置）。
    /// </summary>
    [HttpPost("task"), DisplayName("心忆轻训保存训练任务")]
    public async Task<long> SaveTask(XyTrainingTask input)
    {
        if (string.IsNullOrWhiteSpace(input.Name)) throw Oops.Oh("任务名称不能为空");
        if (input.Id > 0)
        {
            // 已有任务执行属性更新，自动忽略基类审计相关元数据列
            await _taskRep.AsUpdateable(input).IgnoreColumns(true).ExecuteCommandAsync();
            return input.Id;
        }
        // 执行新增并返回新创建的实体Id
        var newEntity = await _taskRep.AsInsertable(input).ExecuteReturnEntityAsync();
        return newEntity.Id;
    }

    /// <summary>
    /// 分页获取训练日程干预计划（支持按项目和被试过滤）。
    /// </summary>
    [HttpPost("training-plan/page"), DisplayName("心忆轻训训练计划分页")]
    public Task<SqlSugarPagedList<XyTrainingPlan>> TrainingPlanPage(XyPageInput input)
    {
        return _trainingPlanRep.AsQueryable()
            .WhereIF(input.ProjectId.HasValue, u => u.ProjectId == input.ProjectId)
            .WhereIF(input.ParticipantId.HasValue, u => u.ParticipantId == input.ParticipantId)
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword), u => u.Name.Contains(input.Keyword))
            .OrderByDescending(u => u.CreateTime)
            .ToPagedListAsync(input.Page, input.PageSize);
    }

    /// <summary>
    /// 保存或修改研究项目的训练干预计划。
    /// </summary>
    [HttpPost("training-plan"), DisplayName("心忆轻训保存训练计划")]
    public async Task<long> SaveTrainingPlan(XyTrainingPlan input)
    {
        if (input.ProjectId <= 0) throw Oops.Oh("项目不能为空");
        if (string.IsNullOrWhiteSpace(input.Name)) throw Oops.Oh("计划名称不能为空");
        if (input.Id > 0)
        {
            // 更新已有的计划配置
            await _trainingPlanRep.AsUpdateable(input).IgnoreColumns(true).ExecuteCommandAsync();
            return input.Id;
        }
        // 新建计划
        var newEntity = await _trainingPlanRep.AsInsertable(input).ExecuteReturnEntityAsync();
        return newEntity.Id;
    }

    /// <summary>
    /// 分页获取心理筛查量表列表，展示各量表附带的题目总数。
    /// </summary>
    [HttpPost("scale/page"), DisplayName("心忆轻训量表分页")]
    public async Task<SqlSugarPagedList<XyAdminScaleOutput>> ScalePage(XyPageInput input)
    {
        var page = await _scaleRep.AsQueryable()
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword), u => u.Name.Contains(input.Keyword) || u.Code.Contains(input.Keyword))
            .OrderByDescending(u => u.CreateTime)
            .Select(u => new XyAdminScaleOutput
            {
                Id = u.Id,
                Name = u.Name,
                Code = u.Code,
                Version = u.Version,
                IsEnabled = u.IsEnabled,
                CreateTime = u.CreateTime
            })
            .ToPagedListAsync(input.Page, input.PageSize);
        
        // 动态统计各量表当前包含的题目数
        foreach (var item in page.Items)
            item.QuestionCount = await _scaleQuestionRep.AsQueryable().Where(q => q.ScaleId == item.Id).CountAsync();
        return page;
    }

    /// <summary>
    /// 保存或修改心理筛查量表（包含计算维度配置JSON）。
    /// </summary>
    [HttpPost("scale"), DisplayName("心忆轻训保存量表")]
    public async Task<long> SaveScale(XyScale input)
    {
        if (string.IsNullOrWhiteSpace(input.Name) || string.IsNullOrWhiteSpace(input.Code)) throw Oops.Oh("量表名称和编码不能为空");
        if (input.Id > 0)
        {
            // 更新量表属性
            await _scaleRep.AsUpdateable(input).IgnoreColumns(true).ExecuteCommandAsync();
            return input.Id;
        }
        // 插入新定义的量表
        var newEntity = await _scaleRep.AsInsertable(input).ExecuteReturnEntityAsync();
        return newEntity.Id;
    }

    /// <summary>
    /// 分页获取伦理知情同意书文本模板（缩略展示内容，防止网络报文过大）。
    /// </summary>
    [HttpPost("consent-template/page"), DisplayName("心忆轻训知情同意模板分页")]
    public Task<SqlSugarPagedList<XyAdminConsentTemplateOutput>> ConsentTemplatePage(XyPageInput input)
    {
        return _consentTemplateRep.AsQueryable()
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword), u => u.Title.Contains(input.Keyword))
            .OrderByDescending(u => u.CreateTime)
            .Select(u => new XyAdminConsentTemplateOutput
            {
                Id = u.Id,
                Title = u.Title,
                Version = u.Version,
                // 正文只做 200 字内的局部摘要截取，降低大文本加载时延
                ContentSummary = u.Content.Length <= 200 ? u.Content : u.Content.Substring(0, 200) + "...",
                IsEnabled = u.IsEnabled,
                CreateTime = u.CreateTime
            })
            .ToPagedListAsync(input.Page, input.PageSize);
    }

    /// <summary>
    /// 保存或编辑科研知情同意书模版（含版本管理）。
    /// </summary>
    [HttpPost("consent-template"), DisplayName("心忆轻训保存知情同意模板")]
    public async Task<long> SaveConsentTemplate(XyConsentTemplate input)
    {
        if (string.IsNullOrWhiteSpace(input.Title) || string.IsNullOrWhiteSpace(input.Content)) throw Oops.Oh("模板标题和内容不能为空");
        if (input.Id > 0)
        {
            // 版本追溯：编辑已有模板时，如果正文或标题发生变化，先归档旧模板再插入新版本
            var existing = await _consentTemplateRep.GetByIdAsync(input.Id) ?? throw Oops.Oh("知情同意模板不存在");
            var contentChanged = existing.Title != input.Title || existing.Content != input.Content;

            if (contentChanged)
            {
                // 归档旧版本：禁用但保留记录，已签署的 consent_record 仍指向旧 TemplateId 和 TemplateVersion
                existing.IsEnabled = false;
                await _consentTemplateRep.AsUpdateable(existing).UpdateColumns(u => u.IsEnabled).ExecuteCommandAsync();

                // 插入新版本，版本号自动递增
                var newVersion = AutoIncrementVersion(existing.Version);
                input.Version = newVersion;
                input.Id = 0;
                var newEntity = await _consentTemplateRep.AsInsertable(input).ExecuteReturnEntityAsync();

                await WriteAdminAudit("ConsentTemplateVersioned", null, null,
                    $"知情同意模板版本更新：旧版本 {existing.Version}(Id={existing.Id}) 已归档，新版本 {newVersion}(Id={newEntity.Id}) 已启用");
                return newEntity.Id;
            }

            // 内容未变，仅更新元数据（如启用状态）
            await _consentTemplateRep.AsUpdateable(input).IgnoreColumns(true).ExecuteCommandAsync();
            return input.Id;
        }
        // 录入伦理委员会审核通过的新版本
        if (string.IsNullOrWhiteSpace(input.Version)) input.Version = "v1.0";
        var createdEntity = await _consentTemplateRep.AsInsertable(input).ExecuteReturnEntityAsync();
        return createdEntity.Id;
    }

    /// <summary>
    /// 自动递增版本号，如 v1.0 → v1.1，v2.3 → v2.4
    /// </summary>
    private static string AutoIncrementVersion(string currentVersion)
    {
        if (string.IsNullOrWhiteSpace(currentVersion)) return "v1.1";
        var parts = currentVersion.TrimStart('v', 'V').Split('.');
        if (parts.Length >= 2 && int.TryParse(parts[0], out var major) && int.TryParse(parts[1], out var minor))
            return $"v{major}.{minor + 1}";
        return $"{currentVersion}.1";
    }

    /// <summary>
    /// 分页获取监护人知情授权记录（脱敏展示家长姓名，符合信息安全约束）。
    /// </summary>
    [HttpPost("guardian-consent/page"), DisplayName("心忆轻训家长授权分页")]
    public async Task<SqlSugarPagedList<XyAdminGuardianConsentOutput>> GuardianConsentPage(XyPageInput input)
    {
        var page = await _guardianConsentRep.AsQueryable()
            .LeftJoin<XyParticipant>((u, p) => u.ParticipantId == p.Id)
            .WhereIF(input.ParticipantId.HasValue, u => u.ParticipantId == input.ParticipantId)
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword), u => u.GuardianName.Contains(input.Keyword))
            .OrderByDescending(u => u.CreateTime)
            .Select((u, p) => new XyAdminGuardianConsentOutput
            {
                Id = u.Id,
                ParticipantId = u.ParticipantId,
                ParticipantNo = p.ParticipantNo,
                GuardianName = u.GuardianName,
                FileId = u.FileId,
                Status = u.Status,
                CreateTime = u.CreateTime
            })
            .ToPagedListAsync(input.Page, input.PageSize);
        
        // 强制对家长真实姓名遮罩脱敏（如“王*明”）
        foreach (var item in page.Items)
            item.GuardianName = XyDataMasker.MaskName(item.GuardianName);
        return page;
    }

    /// <summary>
    /// 录入或覆盖线下回收的家长签字授权单。
    /// </summary>
    [HttpPost("guardian-consent"), DisplayName("心忆轻训保存家长授权")]
    public async Task<long> SaveGuardianConsent(XyGuardianConsent input)
    {
        if (input.ParticipantId <= 0) throw Oops.Oh("被试不能为空");
        if (string.IsNullOrWhiteSpace(input.GuardianName)) throw Oops.Oh("监护人姓名不能为空");
        if (input.Id > 0)
        {
            await _guardianConsentRep.AsUpdateable(input).IgnoreColumns(true).ExecuteCommandAsync();
            return input.Id;
        }
        var newEntity = await _guardianConsentRep.AsInsertable(input).ExecuteReturnEntityAsync();
        return newEntity.Id;
    }

    /// <summary>
    /// 分页获取各任务绑定的刺激材料列表（情绪Stroop/记忆效价设计使用）。
    /// </summary>
    [HttpPost("stimulus/page"), DisplayName("心忆轻训刺激材料分页")]
    public Task<SqlSugarPagedList<XyAdminStimulusOutput>> StimulusPage(XyPageInput input)
    {
        return _stimulusRep.AsQueryable()
            .WhereIF(input.TaskId.HasValue, u => u.TaskId == input.TaskId)
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword), u => u.Content.Contains(input.Keyword) || u.MaterialType.Contains(input.Keyword))
            .OrderBy(u => new { u.TaskId, u.Id })
            .Select(u => new XyAdminStimulusOutput
            {
                Id = u.Id,
                TaskId = u.TaskId,
                MaterialType = u.MaterialType,
                Content = u.Content,
                Valence = u.Valence,
                IsEnabled = u.IsEnabled
            })
            .ToPagedListAsync(input.Page, input.PageSize);
    }

    [HttpPost("stimulus"), DisplayName("心忆轻训保存刺激材料")]
    public async Task<long> SaveStimulus(XyStimulusMaterial input)
    {
        if (input.TaskId <= 0) throw Oops.Oh("训练任务不能为空");
        if (string.IsNullOrWhiteSpace(input.MaterialType) || string.IsNullOrWhiteSpace(input.Content)) throw Oops.Oh("材料类型和刺激内容不能为空");
        if (input.Id > 0)
        {
            await _stimulusRep.AsUpdateable(input).IgnoreColumns(true).ExecuteCommandAsync();
            return input.Id;
        }
        var newEntity = await _stimulusRep.AsInsertable(input).ExecuteReturnEntityAsync();
        return newEntity.Id;
    }

    [HttpPost("content/page"), DisplayName("心忆轻训对照内容分页")]
    public Task<SqlSugarPagedList<XyControlContent>> ControlContentPage(XyPageInput input)
    {
        return _controlContentRep.AsQueryable()
            .WhereIF(input.ProjectId.HasValue, u => u.ProjectId == input.ProjectId)
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword), u => u.Title.Contains(input.Keyword) || u.Content.Contains(input.Keyword))
            .OrderByDescending(u => u.CreateTime)
            .ToPagedListAsync(input.Page, input.PageSize);
    }

    [HttpPost("content"), DisplayName("心忆轻训保存对照内容")]
    public async Task<long> SaveControlContent(XyControlContent input)
    {
        if (input.ProjectId <= 0) throw Oops.Oh("项目不能为空");
        if (string.IsNullOrWhiteSpace(input.Title) || string.IsNullOrWhiteSpace(input.Content)) throw Oops.Oh("标题和内容不能为空");
        if (input.Id > 0)
        {
            await _controlContentRep.AsUpdateable(input).IgnoreColumns(true).ExecuteCommandAsync();
            return input.Id;
        }
        var newEntity = await _controlContentRep.AsInsertable(input).ExecuteReturnEntityAsync();
        return newEntity.Id;
    }

    [HttpPost("risk-rule/page"), DisplayName("心忆轻训风险规则分页")]
    public Task<SqlSugarPagedList<XyAdminRiskRuleOutput>> RiskRulePage(XyPageInput input)
    {
        return _riskRuleRep.AsQueryable()
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword), u => u.Name.Contains(input.Keyword))
            .OrderBy(u => new { u.RiskLevel, u.Id })
            .Select(u => new XyAdminRiskRuleOutput
            {
                Id = u.Id,
                Name = u.Name,
                RiskLevel = u.RiskLevel,
                IsEnabled = u.IsEnabled,
                CreateTime = u.CreateTime
            })
            .ToPagedListAsync(input.Page, input.PageSize);
    }

    [HttpPost("risk-rule"), DisplayName("心忆轻训保存风险规则")]
    public async Task<long> SaveRiskRule(XyRiskRule input)
    {
        if (string.IsNullOrWhiteSpace(input.Name)) throw Oops.Oh("规则名称不能为空");
        if (input.Id > 0)
        {
            await _riskRuleRep.AsUpdateable(input).IgnoreColumns(true).ExecuteCommandAsync();
            return input.Id;
        }
        var newEntity = await _riskRuleRep.AsInsertable(input).ExecuteReturnEntityAsync();
        return newEntity.Id;
    }

    [HttpPost("audit/page"), DisplayName("心忆轻训审计日志分页")]
    public async Task<SqlSugarPagedList<XyAdminAuditEventOutput>> AuditPage(XyPageInput input)
    {
        var page = await _auditRep.AsQueryable()
            .WhereIF(input.ProjectId.HasValue, u => u.ProjectId == input.ProjectId)
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword), u => u.Action.Contains(input.Keyword) || u.Summary.Contains(input.Keyword))
            .OrderByDescending(u => u.EventTime)
            .Select(u => new XyAdminAuditEventOutput
            {
                Id = u.Id,
                UserId = u.UserId,
                ParticipantId = u.ParticipantId,
                ProjectId = u.ProjectId,
                Action = u.Action,
                Summary = u.Summary,
                PayloadSummary = u.PayloadJson,
                EventTime = u.EventTime
            })
            .ToPagedListAsync(input.Page, input.PageSize);
        foreach (var item in page.Items)
            item.PayloadSummary = XyDataMasker.JsonSummary(item.PayloadSummary);
        return page;
    }
}

/// <summary>
/// 心忆轻训学生端服务。
/// 提供被试学生进行日常自适应认知干预训练、提交心理测评答卷、查阅个人周报/成长摘要及知情同意签署等交互功能。
/// 仅限关联了 XyParticipant 档案的学生被试使用。
/// </summary>
[ApiDescriptionSettings("心忆轻训学生端", Name = "XyClient", Order = 101)]
[Route("api/xinyi/client")]
public class XyClientService : IDynamicApiController, ITransient
{
    private readonly UserManager _userManager;
    private readonly SqlSugarRepository<XyParticipant> _participantRep;
    private readonly SqlSugarRepository<XyConsentTemplate> _consentTemplateRep;
    private readonly SqlSugarRepository<XyConsentRecord> _consentRecordRep;
    private readonly SqlSugarRepository<XyTrainingTask> _taskRep;
    private readonly SqlSugarRepository<XyTrainingSession> _sessionRep;
    private readonly SqlSugarRepository<XyTrainingTrial> _trialRep;
    private readonly SqlSugarRepository<XyTrainingQualityEvent> _qualityRep;
    private readonly SqlSugarRepository<XyScale> _scaleRep;
    private readonly SqlSugarRepository<XyScaleResponse> _scaleResponseRep;
    private readonly SqlSugarRepository<XyScaleAnswer> _scaleAnswerRep;
    private readonly SqlSugarRepository<XyScaleQuestion> _scaleQuestionRep;
    private readonly SqlSugarRepository<XyScaleOption> _scaleOptionRep;
    private readonly SqlSugarRepository<XyPointLedger> _pointLedgerRep;
    private readonly SqlSugarRepository<XyDataRequest> _dataRequestRep;
    private readonly SqlSugarRepository<XyReport> _reportRep;
    private readonly SqlSugarRepository<XyAuditEvent> _auditRep;
    private readonly SqlSugarRepository<XyDataLock> _dataLockRep;
    private readonly SqlSugarRepository<XyRiskRule> _riskRuleRep;
    private readonly SqlSugarRepository<XyRiskAlert> _riskAlertRep;

    /// <summary>
    /// 初始化学生端服务，由依赖注入机制自动装配仓储组件
    /// </summary>
    public XyClientService(
        UserManager userManager,
        SqlSugarRepository<XyParticipant> participantRep,
        SqlSugarRepository<XyConsentTemplate> consentTemplateRep,
        SqlSugarRepository<XyConsentRecord> consentRecordRep,
        SqlSugarRepository<XyTrainingTask> taskRep,
        SqlSugarRepository<XyTrainingSession> sessionRep,
        SqlSugarRepository<XyTrainingTrial> trialRep,
        SqlSugarRepository<XyTrainingQualityEvent> qualityRep,
        SqlSugarRepository<XyScale> scaleRep,
        SqlSugarRepository<XyScaleResponse> scaleResponseRep,
        SqlSugarRepository<XyScaleAnswer> scaleAnswerRep,
        SqlSugarRepository<XyScaleQuestion> scaleQuestionRep,
        SqlSugarRepository<XyScaleOption> scaleOptionRep,
        SqlSugarRepository<XyPointLedger> pointLedgerRep,
        SqlSugarRepository<XyDataRequest> dataRequestRep,
        SqlSugarRepository<XyReport> reportRep,
        SqlSugarRepository<XyAuditEvent> auditRep,
        SqlSugarRepository<XyDataLock> dataLockRep,
        SqlSugarRepository<XyRiskRule> riskRuleRep,
        SqlSugarRepository<XyRiskAlert> riskAlertRep)
    {
        _userManager = userManager;
        _participantRep = participantRep;
        _consentTemplateRep = consentTemplateRep;
        _consentRecordRep = consentRecordRep;
        _taskRep = taskRep;
        _sessionRep = sessionRep;
        _trialRep = trialRep;
        _qualityRep = qualityRep;
        _scaleRep = scaleRep;
        _scaleResponseRep = scaleResponseRep;
        _scaleAnswerRep = scaleAnswerRep;
        _scaleQuestionRep = scaleQuestionRep;
        _scaleOptionRep = scaleOptionRep;
        _pointLedgerRep = pointLedgerRep;
        _dataRequestRep = dataRequestRep;
        _reportRep = reportRep;
        _auditRep = auditRep;
        _dataLockRep = dataLockRep;
        _riskRuleRep = riskRuleRep;
        _riskAlertRep = riskAlertRep;
    }

    /// <summary>
    /// 获取当前登录学生的基本账户和被试档案详情。
    /// </summary>
    [HttpGet("me"), DisplayName("心忆轻训当前学生信息")]
    public async Task<XyClientMeOutput> Me()
    {
        var participant = await GetCurrentParticipant();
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
    /// </summary>
    [HttpGet("today"), DisplayName("心忆轻训今日任务")]
    public async Task<XyTodayOutput> Today()
    {
        var participant = await GetCurrentParticipant();
        var today = DateTime.Today;
        
        // 查找系统内第一个已启用的训练任务定义
        var task = await _taskRep.AsQueryable().Where(u => u.IsEnabled).OrderBy(u => u.Id).FirstAsync();
        
        // 校验今日是否已经完成过至少一次 Finished 状态的训练
        var finished = await _sessionRep.IsAnyAsync(u => u.ParticipantId == participant.Id && u.StartTime >= today && u.Status == XySessionStatusEnum.Finished);
        
        // 校验今日是否已经提交过设备环境检测
        var deviceChecked = await _auditRep.IsAnyAsync(u => u.UserId == _userManager.UserId && u.Action == "DeviceCheck" && u.EventTime >= today);
        
        // 校验是否尚未完成 T0 基线测评
        var hasT0ScaleTodo = !await _scaleResponseRep.IsAnyAsync(u => u.ParticipantId == participant.Id && u.TimePoint == XyScaleTimePointEnum.T0);
        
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
            // 非诊断化反馈文案由纯函数生成，确保措辞安全合规
            GentleReminder = XyFeedbackGenerator.TodayReminder(gatingStep)
        };
    }

    /// <summary>
    /// 获取系统当前启用的最新知情同意书文本模版。
    /// </summary>
    [HttpGet("consent/current"), DisplayName("心忆轻训当前知情同意")]
    public async Task<XyClientConsentOutput> CurrentConsent()
    {
        var template = await _consentTemplateRep.AsQueryable().Where(u => u.IsEnabled).OrderByDescending(u => u.CreateTime).FirstAsync()
            ?? throw Oops.Oh("当前没有启用的知情同意模板");
        return new XyClientConsentOutput
        {
            TemplateId = template.Id,
            Title = template.Title,
            Version = template.Version,
            Content = template.Content,
            IsEnabled = template.IsEnabled
        };
    }

    /// <summary>
    /// 学生在线确认并签署知情同意书。
    /// 签署后状态将流转至待基线状态。
    /// </summary>
    [HttpPost("consent/sign"), DisplayName("心忆轻训签署知情同意")]
    public async Task SignConsent(XyConsentSignInput input)
    {
        if (!input.Confirmed) throw Oops.Oh("必须确认知情同意后才能进入训练流程");
        
        var participant = await GetCurrentParticipant();
        var template = await _consentTemplateRep.GetByIdAsync(input.TemplateId) ?? throw Oops.Oh("知情同意模板不存在");
        
        // 生成唯一的签署数字指纹凭证
        await _consentRecordRep.InsertAsync(new XyConsentRecord
        {
            ParticipantId = participant.Id,
            TemplateId = template.Id,
            TemplateVersion = template.Version,
            SignatureHash = input.SignatureHash ?? XyHash.Sha256($"{participant.Id}:{template.Id}:{DateTime.Now:O}")
        });

        // 变更档案状态：由待知情升级为待基线测评（T0阶段），状态流转由纯函数决定
        participant.ConsentStatus = XyConsentStatusEnum.Signed;
        participant.Status = XyParticipantStateMachine.OnConsentSigned(participant.Status);
        await _participantRep.AsUpdateable(participant).UpdateColumns(u => new { u.ConsentStatus, u.Status }).ExecuteCommandAsync();
    }

    /// <summary>
    /// 获取前端设备及按键响应时延的环境检测阈值配置。
    /// </summary>
    [HttpGet("device/check-config"), DisplayName("心忆轻训设备检测配置")]
    public object DeviceCheckConfig()
    {
        return new
        {
            // 声明实验研究所需的必备物理按键
            requiredKeys = new[] { "Space", "KeyJ", "KeyK", "ArrowUp", "ArrowDown", "Digit1", "Digit2", "Digit3", "Digit4" },
            minWidth = 1280,
            minHeight = 720,
            recommendBrowsers = new[] { "Chrome", "Edge", "Firefox", "Safari" }
        };
    }

    /// <summary>
    /// 提交当前被试训练设备的环境校验结果（写入审计日志）。
    /// </summary>
    [HttpPost("device/check-result"), DisplayName("心忆轻训提交设备检测")]
    public async Task DeviceCheckResult(XyDeviceCheckInput input)
    {
        var participant = await GetCurrentParticipant();
        
        // 记录设备检测结果到审计事件表
        await _auditRep.InsertAsync(new XyAuditEvent
        {
            UserId = _userManager.UserId,
            ParticipantId = participant.Id,
            ProjectId = participant.ProjectId,
            Action = "DeviceCheck",
            Summary = $"设备检测结果：{input.ResultLevel}",
            PayloadJson = JsonSerializer.Serialize(input)
        });
    }

    /// <summary>
    /// 获取今日训练计划（直接委托至今日任务状态查询接口）。
    /// </summary>
    /// <returns>今日计划与待办事项的详细包装输出</returns>
    [HttpGet("training/today-plan"), DisplayName("心忆轻训今日训练计划")]
    public Task<XyTodayOutput> TodayPlan()
    {
        // 委托调用今日综合待办接口，保持接口逻辑一致性
        return Today();
    }

    /// <summary>
    /// 根据主键Id获取训练任务的详细参数与自适应难度控制规则配置。
    /// </summary>
    /// <param name="id">任务定义主键Id</param>
    /// <returns>包含前端控制参数与难度规则的任务配置信息</returns>
    [HttpGet("training/task/{id:long}"), DisplayName("心忆轻训训练任务配置")]
    public async Task<XyTrainingTaskOutput> TrainingTask(long id)
    {
        // 身份及签署状态守卫，未签署知情或未成年人未授权则在此阻断
        await RequireSignedParticipant();
        
        // 检索该任务记录，若未找到抛出Oops异常
        var task = await _taskRep.GetByIdAsync(id) ?? throw Oops.Oh("训练任务不存在");
        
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
    /// <param name="input">包含要启动的训练任务Id输入实体</param>
    /// <returns>启动成功的Session基本详情，包含临时生成的SessionId</returns>
    [HttpPost("training/session/start"), DisplayName("心忆轻训开始训练Session")]
    public async Task<XyStartSessionOutput> StartSession(XyStartSessionInput input)
    {
        if (input.TaskId <= 0) throw Oops.Oh("训练任务不能为空");
        
        // 校验被试签署状态，防越权及非法提报
        var participant = await RequireSignedParticipant();
        
        // 验证任务定义存在且正处于启用状态
        var task = await _taskRep.GetByIdAsync(input.TaskId) ?? throw Oops.Oh("训练任务不存在");
        if (!task.IsEnabled) throw Oops.Oh("训练任务未启用");

        // 锁库后禁止再创建新的原始训练 Session，避免锁库版本之后继续混入实验数据。
        await EnsureProjectWritable(participant.ProjectId);
        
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
        return new XyStartSessionOutput { SessionId = id, ParticipantId = participant.Id, StartTime = entity.StartTime };
    }

    /// <summary>
    /// 上传当前训练Session的过程及结果数据，包括Trial细粒度数据、环境快照与防作弊指标。
    /// </summary>
    /// <param name="input">Session上传的数据参数包，包含细分实验Trials</param>
    [HttpPost("training/session/upload"), DisplayName("心忆轻训上传训练Session")]
    public async Task UploadSession(XyTrainingSessionUploadInput input)
    {
        // 基础防御性校验，杜绝越界或空指针上传
        if (input.SessionId <= 0) throw Oops.Oh("训练Session不能为空");
        if (input.TotalTrialsCount < 0 || input.CorrectTrialsCount < 0) throw Oops.Oh("Trial数量不能为负数");
        if (input.CorrectTrialsCount > input.TotalTrialsCount) throw Oops.Oh("正确Trial数不能大于Trial总数");
        if (input.AverageReactionTime < 0) throw Oops.Oh("平均反应时不能为负数");
        input.Trials ??= new List<XyTrainingTrialInput>();

        // 校验签署守卫
        var participant = await RequireSignedParticipant();
        
        // 检索会话存在性并确保会话所有者与当前操作者一致，防止越权上传覆盖他人数据
        var session = await _sessionRep.GetByIdAsync(input.SessionId) ?? throw Oops.Oh("训练Session不存在");
        if (session.ParticipantId != participant.Id) throw Oops.Oh("不能上传其他被试的训练数据");
        
        // 合规性控制：检查当前项目是否已锁库。如果锁库，则拒绝修改原始科研数据。
        await EnsureProjectWritable(session.ProjectId);

        // 填补上传会话的核心实验指标及防作弊环境遥测快照
        session.EndTime = input.EndTime ?? DateTime.Now;
        session.TotalTrialsCount = input.TotalTrialsCount;
        session.CorrectTrialsCount = input.CorrectTrialsCount;
        session.AverageReactionTime = input.AverageReactionTime;
        session.DeviceCheckSnapshotJson = input.DeviceCheckSnapshotJson;
        session.QualityTelemetryJson = input.QualityTelemetryJson;
        session.Status = XySessionStatusEnum.Uploaded; // 标定为已上传状态
        
        await _sessionRep.AsUpdateable(session).UpdateColumns(u => new
        {
            u.EndTime,
            u.TotalTrialsCount,
            u.CorrectTrialsCount,
            u.AverageReactionTime,
            u.DeviceCheckSnapshotJson,
            u.QualityTelemetryJson,
            u.Status
        }).ExecuteCommandAsync();

        // 级联处理子表：清除可能存在的旧Trial流水，并以事务或批处理重新插入
        await _trialRep.AsDeleteable().Where(u => u.SessionId == input.SessionId).ExecuteCommandAsync();
        if (input.Trials.Count > 0)
        {
            var trials = input.Trials.Select(u =>
            {
                if (u.TrialIndex < 0) throw Oops.Oh("Trial序号不能为负数");
                if (u.TaskId.HasValue && u.TaskId.Value != session.TaskId) throw Oops.Oh("Trial任务与Session任务不一致");
                var trial = u.Adapt<XyTrainingTrial>();
                trial.Id = YitIdHelper.NextId(); // 生成全局唯一分布式雪花ID
                trial.SessionId = input.SessionId;
                trial.ParticipantId = participant.Id;
                trial.TaskId = u.TaskId.GetValueOrDefault(session.TaskId);
                return trial;
            }).ToList();
            
            // 批量高速写入子表实验行
            await _trialRep.InsertRangeAsync(trials);
        }
    }

    /// <summary>
    /// 确认完成当前认知训练Session，触发激励机制积分结算。
    /// </summary>
    /// <param name="input">包含目标SessionId的Id输入参数</param>
    [HttpPost("training/session/finish"), DisplayName("心忆轻训完成训练Session")]
    public async Task FinishSession(XyIdInput input)
    {
        var participant = await RequireSignedParticipant();
        
        var session = await _sessionRep.GetByIdAsync(input.Id) ?? throw Oops.Oh("训练Session不存在");
        if (session.ParticipantId != participant.Id) throw Oops.Oh("不能完成其他被试的训练Session");
        
        // 锁库检验防止越权篡改归档数据
        await EnsureProjectWritable(session.ProjectId);
        
        // 更新会话状态至最终完成状态 (Finished)
        session.Status = XySessionStatusEnum.Finished;
        session.EndTime ??= DateTime.Now;
        await _sessionRep.AsUpdateable(session).UpdateColumns(u => new { u.Status, u.EndTime }).ExecuteCommandAsync();
        
        // 激励机制：记账增加该被试积分10点，积分源自 TrainingSession 奖励类型
        await _pointLedgerRep.InsertAsync(new XyPointLedger 
        { 
            ParticipantId = participant.Id, 
            Points = 10, 
            SourceType = "TrainingSession", 
            SourceId = session.Id 
        });
    }

    /// <summary>
    /// 获取当前被试待完成的心理健康与认知功能测评量表列表。
    /// 系统将过滤已完成的测评以避免重复提报。
    /// </summary>
    /// <returns>待处理量表列表</returns>
    [HttpGet("scale/todo"), DisplayName("心忆轻训待完成测评")]
    public async Task<List<XyClientScaleTodoOutput>> ScaleTodo()
    {
        var participant = await GetCurrentParticipant();
        
        // 获取当前被试在量表答卷表中已完成的所有量表定义Id
        var doneScaleIds = await _scaleResponseRep.AsQueryable().Where(u => u.ParticipantId == participant.Id).Select(u => u.ScaleId).ToListAsync();
        
        // 获取系统当前正启用、且该被试从未完成过的测评量表
        var scales = await _scaleRep.AsQueryable().Where(u => u.IsEnabled && !doneScaleIds.Contains(u.Id)).ToListAsync();
        if (scales.Count == 0) return new List<XyClientScaleTodoOutput>();

        var scaleIds = scales.Select(u => u.Id).ToList();
        var questionCounts = (await _scaleAnswerRep.Context.Queryable<XyScaleQuestion>()
                .Where(u => scaleIds.Contains(u.ScaleId))
                .GroupBy(u => u.ScaleId)
                .Select(u => new { u.ScaleId, Count = SqlFunc.AggregateCount(u.Id) })
                .ToListAsync())
            .ToDictionary(u => u.ScaleId, u => u.Count);

        return scales.Select(u => new XyClientScaleTodoOutput
        {
            ScaleId = u.Id,
            Name = u.Name,
            Code = u.Code,
            QuestionCount = questionCounts.TryGetValue(u.Id, out var count) ? count : 0
        }).ToList();
    }

    /// <summary>
    /// 获取指定量表的题目和选项详情，供学生端逐题作答。
    /// </summary>
    /// <param name="id">量表主键Id</param>
    /// <returns>包含题目列表和每题选项的量表详情</returns>
    [HttpGet("scale/detail/{id:long}"), DisplayName("心忆轻训量表详情")]
    public async Task<XyClientScaleDetailOutput> ScaleDetail(long id)
    {
        var participant = await GetCurrentParticipant();
        var scale = await _scaleRep.GetByIdAsync(id) ?? throw Oops.Oh("量表不存在");
        if (!scale.IsEnabled) throw Oops.Oh("量表未启用");

        var questions = await _scaleQuestionRep.AsQueryable()
            .Where(u => u.ScaleId == id)
            .OrderBy(u => u.SortNo)
            .ToListAsync();

        var questionIds = questions.Select(u => u.Id).ToList();
        var options = questionIds.Count == 0 ? new List<XyScaleOption>() :
            await _scaleOptionRep.AsQueryable()
                .Where(u => questionIds.Contains(u.QuestionId))
                .OrderBy(u => u.SortNo)
                .ToListAsync();

        return new XyClientScaleDetailOutput
        {
            ScaleId = scale.Id,
            Name = scale.Name,
            Code = scale.Code,
            Version = scale.Version,
            Instruction = "请根据最近一段时间的真实感受作答。本测评仅用于训练反馈和自我观察，不构成医学诊断。",
            Questions = questions.Select(q => new XyClientScaleQuestionOutput
            {
                QuestionId = q.Id,
                SortNo = q.SortNo,
                QuestionText = q.QuestionText,
                Dimension = q.Dimension,
                Options = options.Where(o => o.QuestionId == q.Id).Select(o => new XyClientScaleOptionOutput
                {
                    OptionId = o.Id,
                    OptionText = o.OptionText,
                    Score = o.Score,
                    SortNo = o.SortNo
                }).ToList()
            }).ToList()
        };
    }

    /// <summary>
    /// 被试提交心理测量量表答卷，自动计算量表总得分，并驱动被试流转阶段（如T0基线完成升级至正式训练）。
    /// </summary>
    /// <param name="input">问卷答卷及答案列表的输入包</param>
    /// <returns>新生成的答卷记录ResponseId</returns>
    [HttpPost("scale/submit"), DisplayName("心忆轻训提交测评")]
    public async Task<long> SubmitScale(XyScaleSubmitInput input)
    {
        var participant = await RequireSignedParticipant();
        if (input.Answers == null || input.Answers.Count == 0) throw Oops.Oh("测评答案不能为空");
        
        // 锁库保护，严禁修改已封存的实验阶段数据
        await EnsureProjectWritable(participant.ProjectId);
        
        // 创建测评答卷主表，计算多项题目的得分总和
        var response = new XyScaleResponse
        {
            ParticipantId = participant.Id,
            ScaleId = input.ScaleId,
            TimePoint = input.TimePoint,
            TotalScore = input.Answers.Sum(u => u.Score),
            // 提供符合临床指南的软性心理学反馈建议（非确诊）
            Feedback = "你已完成本次测评。近期状态如有持续不适，可以联系学校心理中心。",
            SubmittedTime = DateTime.Now
        };
        
        var newEntity = await _scaleResponseRep.AsInsertable(response).ExecuteReturnEntityAsync();
        var responseId = newEntity.Id;
        
        // 批量持久化各题的选项及得分细项
        await _scaleAnswerRep.InsertRangeAsync(input.Answers.Select(u => new XyScaleAnswer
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
        await EvaluateRiskRules(participant, response.TotalScore, responseId);

        return responseId;
    }

    /// <summary>
    /// 量表提交后风险规则评估：检查启用的风险规则，按总分阈值触发预警并更新被试风险等级。
    /// 规则JSON格式：{"minScore": 20} 表示总分 >= 20 时触发该等级风险。
    /// </summary>
    private async Task EvaluateRiskRules(XyParticipant participant, decimal totalScore, long responseId)
    {
        var rules = await _riskRuleRep.AsQueryable().Where(u => u.IsEnabled).ToListAsync();
        if (rules.Count == 0) return;

        var maxLevel = XyRiskLevelEnum.Green;
        var triggeredRule = (XyRiskRule)null;

        foreach (var rule in rules)
        {
            var threshold = TryParseRiskThreshold(rule.RuleJson);
            if (threshold.HasValue && totalScore >= threshold.Value && rule.RiskLevel > maxLevel)
            {
                maxLevel = rule.RiskLevel;
                triggeredRule = rule;
            }
        }

        if (triggeredRule == null) return;

        // 创建风险预警记录
        await _riskAlertRep.InsertAsync(new XyRiskAlert
        {
            ParticipantId = participant.Id,
            RuleId = triggeredRule.Id,
            RiskLevel = maxLevel,
            TriggerReason = $"量表总分 {totalScore} 达到规则「{triggeredRule.Name}」阈值",
            Status = XyReviewStatusEnum.Pending,
            TriggerTime = DateTime.Now
        });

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
        catch { }
        return null;
    }

    /// <summary>
    /// 获取当前被试的个人成长摘要与训练累积统计数据（积分、完成Session、周完成率等）。
    /// </summary>
    /// <returns>成长反馈包装对象</returns>
    [HttpGet("growth/summary"), DisplayName("心忆轻训成长摘要")]
    public async Task<object> GrowthSummary()
    {
        var participant = await GetCurrentParticipant();
        
        // 汇总其历史获取的总积分
        var points = await _pointLedgerRep.AsQueryable().Where(u => u.ParticipantId == participant.Id).SumAsync(u => u.Points);
        
        // 统计已最终完成的训练次数
        var sessions = await _sessionRep.AsQueryable().Where(u => u.ParticipantId == participant.Id && u.Status == XySessionStatusEnum.Finished).CountAsync();
        
        return new 
        { 
            points, 
            finishedSessions = sessions, 
            weeklyCompletionRate = sessions > 0 ? 1 : 0, 
            message = "成长反馈仅用于自我观察，不构成诊断结论。" 
        };
    }

    /// <summary>
    /// 获取最新的个人训练或心理报告信息。
    /// </summary>
    /// <returns>包含建议和报告JSON格式的对象</returns>
    [HttpGet("report/my"), DisplayName("心忆轻训个人报告")]
    public async Task<object> MyReport()
    {
        var participant = await GetCurrentParticipant();
        
        // 寻找最新的报告记录
        var latest = await _reportRep.AsQueryable().Where(u => u.ParticipantId == participant.Id).OrderByDescending(u => u.CreateTime).FirstAsync();
        return latest == null
            ? new { reportType = "Weekly", reportJson = string.Empty, suggestion = "保持规律训练和休息；如持续不适，可以联系学校心理中心。" }
            : new { reportType = latest.ReportType, reportJson = latest.ReportJson, suggestion = "报告仅用于自我观察和训练反馈，不构成诊断结论。" };
    }

    /// <summary>
    /// 提交个人数据导出或销毁的合规申请（遵循数据主权与合规控制）。
    /// </summary>
    /// <param name="input">数据处理申请输入包</param>
    /// <returns>成功入库的数据申请Id</returns>
    [HttpPost("data-request"), DisplayName("心忆轻训提交个人数据申请")]
    public async Task<long> SubmitDataRequest(XyDataRequestInput input)
    {
        var participant = await GetCurrentParticipant();
        
        // 插入一条待审核 (Pending) 的合规数据生命周期操作请求
        var newEntity = await _dataRequestRep.AsInsertable(new XyDataRequest
        {
            ParticipantId = participant.Id,
            RequestType = input.RequestType,
            Reason = input.Reason,
            Status = XyReviewStatusEnum.Pending
        }).ExecuteReturnEntityAsync();
        
        return newEntity.Id;
    }

    /// <summary>
    /// 合规性控制：检查当前项目是否已锁库。
    /// 如果锁库，则拒绝任何新增、修改原始科研数据的操作，保障科研实验数据的真实性与不可逆性。
    /// </summary>
    /// <param name="projectId">研究项目主键Id</param>
    private async Task EnsureProjectWritable(long projectId)
    {
        var hasActiveLock = await _dataLockRep.IsAnyAsync(u => u.ProjectId == projectId && u.IsLocked);
        if (!XyDataLockGuard.IsWriteForbidden(hasActiveLock)) return;

        await _auditRep.InsertAsync(new XyAuditEvent
        {
            UserId = _userManager.UserId,
            ProjectId = projectId,
            Action = "DataLockWriteBlocked",
            Summary = "锁库后写入被拦截：学生端训练 Session / Trial / 测评原始数据不可修改",
            EventTime = DateTime.Now
        });

        throw Oops.Oh("项目已锁库，原始训练和测评数据不可修改");
    }

    /// <summary>
    /// 被试状态守卫：要求当前用户不仅拥有被试身份，且必须完成知情同意（如果是未成年人还必须通过家长监护人授权确认）。
    /// </summary>
    /// <returns>被检视通过的被试档案实体</returns>
    private async Task<XyParticipant> RequireSignedParticipant()
    {
        var participant = await GetCurrentParticipant();
        if (participant.ConsentStatus != XyConsentStatusEnum.Signed && participant.ConsentStatus != XyConsentStatusEnum.OfflineGuardianConfirmed)
            throw Oops.Oh("请先完成知情同意流程");
        if (participant.IsMinor && participant.GuardianConsentStatus != XyConsentStatusEnum.Signed && participant.GuardianConsentStatus != XyConsentStatusEnum.OfflineGuardianConfirmed)
            throw Oops.Oh("未成年人请先完成监护人授权");
        return participant;
    }

    /// <summary>
    /// 用户身份验证：根据系统上下文获取当前登录账户关联的心忆被试记录。
    /// </summary>
    /// <returns>当前在线的被试实体档案</returns>
    private async Task<XyParticipant> GetCurrentParticipant()
    {
        return await _participantRep.AsQueryable().FirstAsync(u => u.UserId == _userManager.UserId)
            ?? throw Oops.Oh("当前账号未关联心忆轻训被试档案，请联系管理员分配账号");
    }

}

/// <summary>
/// 心忆轻训教师端服务。
/// 面向学校心理老师或班主任，提供班级干预情况看板、预警学生随访处理与专业心理机构转介记录管理。
/// 包含多重行级数据安全阻断保护机制，确保老师只能看到自己授权班级内被试的数据。
/// </summary>
[ApiDescriptionSettings("心忆轻训教师端", Name = "XyTeacher", Order = 102)]
[Route("api/xinyi/teacher")]
public class XyTeacherService : IDynamicApiController, ITransient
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
    public XyTeacherService(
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
    /// <returns>包含各项统计指标大屏的匿名包装对象</returns>
    [HttpGet("dashboard"), DisplayName("心忆轻训教师首页")]
    public async Task<XyTeacherDashboardOutput> Dashboard()
    {
        // 教师访问权限控制守卫
        await _accessGuard.RequireTeacherAccess();
        
        // 动态构建受权限控制保护的受试基本查询
        var participantQuery = await BuildTeacherParticipantQuery();
        var total = await participantQuery.CountAsync();
        
        // 提取该老师所管辖的所有被试Id集合
        var participantIds = await participantQuery.Select(u => u.Id).ToListAsync();
        var weekStart = DateTime.Today.AddDays(-6);
        
        // 统计本周完成过训练的活跃被试数
        var active = participantIds.Count == 0 
            ? 0 
            : await _sessionRep.AsQueryable().Where(u => participantIds.Contains(u.ParticipantId) && u.StartTime >= weekStart).Select(u => u.ParticipantId).Distinct().CountAsync();
        
        // 统计当前管辖范围内仍处于“待处理(Pending)”状态的危机预警个数
        var pendingRisk = participantIds.Count == 0 
            ? 0 
            : await _riskAlertRep.AsQueryable().Where(u => participantIds.Contains(u.ParticipantId) && u.Status == XyReviewStatusEnum.Pending).CountAsync();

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
            WeeklyActiveRate = total == 0 ? 0 : Math.Round(active * 1m / total, 2),
            AverageCompletionRate = total == 0 ? 0 : Math.Round(active * 1m / total, 2),
            // 安全合规：重点统计橙色及红色高危机等级的受检者数量以做出必要提醒
            AttentionCount = await participantQuery.Where(u => u.RiskLevel >= XyRiskLevelEnum.Orange).CountAsync(),
            InactiveCount = Math.Max(total - active, 0),
            WeeklyScaleCompletionRate = total == 0 ? 0 : Math.Round(weeklyScaleFinished * 1m / total, 2),
            PendingRisk = pendingRisk
        };
    }

    /// <summary>
    /// 获取班级级统计概览。
    /// </summary>
    /// <param name="id">班级Id</param>
    /// <returns>班级受试总人数、高危机警戒人数、及免责学术声明</returns>
    [HttpGet("class/{id:long}/summary"), DisplayName("心忆轻训班级概览")]
    public async Task<object> ClassSummary(long id)
    {
        await _accessGuard.RequireTeacherAccess();
        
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
        await _accessGuard.RequireTeacherAccess();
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
            
        return participants.Select(p => new XyTeacherRiskListOutput
        {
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
        await _accessGuard.RequireTeacherAccess();
        
        var participant = await _participantRep.GetByIdAsync(id) ?? throw Oops.Oh("被试不存在");
        
        // 越权阻断：检查该学生是否属于本教师有权管辖的班级
        await EnsureTeacherClassAccess(participant.ClassId);
        
        var sessions = await _sessionRep.AsQueryable().Where(u => u.ParticipantId == id).CountAsync();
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
    /// 若勾选了“启动转介”，将自动于系统中创建关联的转介处方单。
    /// </summary>
    /// <param name="input">处理记录参数详情，包含转介联动配置</param>
    [HttpPost("risk/handle"), DisplayName("心忆轻训风险处理")]
    public async Task HandleRisk(XyRiskHandleInput input)
    {
        await _accessGuard.RequireTeacherAccess();
        if (input.IsReferralTriggered && string.IsNullOrWhiteSpace(input.ReferralTo)) throw Oops.Oh("启动转介时必须填写转介去向");
        
        var alert = await _riskAlertRep.GetByIdAsync(input.AlertId) ?? throw Oops.Oh("风险预警不存在");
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
    }

    /// <summary>
    /// 获取当前老师管辖范围内的外部医疗/专业机构心理转介列表。
    /// </summary>
    /// <param name="input">分页与搜索关键字入参</param>
    /// <returns>转介记录的分页列表</returns>
    [HttpPost("referral/page"), DisplayName("心忆轻训转介记录分页")]
    public async Task<SqlSugarPagedList<XyTeacherReferralOutput>> ReferralPage(XyPageInput input)
    {
        await _accessGuard.RequireTeacherAccess();
        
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
        await _accessGuard.RequireTeacherAccess();
        await EnsureTeacherClassAccess(id);
        
        // 控制时间跨度范围，防止恶意的长周期查询导致数据库资源耗尽
        if (days < 1) days = 7;
        if (days > 30) days = 30;
        
        var total = await _participantRep.AsQueryable().Where(u => u.ClassId == id).CountAsync();
        var pIds = await _participantRep.AsQueryable().Where(u => u.ClassId == id).Select(u => u.Id).ToListAsync();
        var startDate = DateTime.Today.AddDays(-days + 1);
        var dailyStats = new List<XyTeacherDailyTrainingStat>();
        
        // 循环构建日期数组，查询每天已完成训练的人数以绘制趋势图表
        for (var d = 0; d < days; d++)
        {
            var date = startDate.AddDays(d);
            var nextDate = date.AddDays(1);
            var trained = pIds.Count == 0 ? 0 : await _sessionRep.AsQueryable()
                .Where(u => pIds.Contains(u.ParticipantId) && u.StartTime >= date && u.StartTime < nextDate && u.Status == XySessionStatusEnum.Finished)
                .Select(u => u.ParticipantId).Distinct().CountAsync();
                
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
    public async Task<List<XyTeacherAttentionListOutput>> AttentionList()
    {
        await _accessGuard.RequireTeacherAccess();
        
        var query = await BuildTeacherParticipantQuery();
        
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
            if (isRisk) reasons.Add($"风险等级：{p.RiskLevel}");
            if (isInactive) reasons.Add($"连续{(inactiveDays == int.MaxValue ? "从未训练" : $"{inactiveDays}天未训练")}");
            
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
    public async Task<List<XyTeacherAttentionListOutput>> InactiveList()
    {
        var all = await AttentionList();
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
        await _accessGuard.RequireTeacherAccess();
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
        await _accessGuard.RequireTeacherAccess();
        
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
        await _accessGuard.RequireTeacherAccess();
        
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
        if (await _accessGuard.HasAnyRole("xinyi_school_admin", "xinyi_system_admin")) return null;
        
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

/// <summary>
/// 心忆轻训科研端服务。
/// 面向科研 PI（主要研究者）、数据分析师及项目协作者，提供 RCT（随机对照试验）项目定义、项目成员授权、
/// RCT组别定义、双盲随机洗牌分组、数据锁库以及原始实验流水（Session/Trial级）与答卷细粒度的脱敏阅览控制。
/// 包含多重严格的越权阻断校验（EnsureResearchProjectAccess/EnsureProjectWritable）以契合临床GCP合规设计。
/// </summary>
[ApiDescriptionSettings("心忆轻训科研端", Name = "XyResearch", Order = 103)]
[Route("api/xinyi/research")]
public class XyResearchService : IDynamicApiController, ITransient
{
    /// <summary>项目实体仓储</summary>
    private readonly SqlSugarRepository<XyProject> _projectRep;
    /// <summary>项目成员授权关联表仓储</summary>
    private readonly SqlSugarRepository<XyProjectMember> _projectMemberRep;
    /// <summary>系统用户表仓储</summary>
    private readonly SqlSugarRepository<SysUser> _sysUserRep;
    /// <summary>受试者被试档案仓储</summary>
    private readonly SqlSugarRepository<XyParticipant> _participantRep;
    /// <summary>RCT实验组别定义仓储</summary>
    private readonly SqlSugarRepository<XyRctGroup> _groupRep;
    /// <summary>双盲随机分配日志记录仓储</summary>
    private readonly SqlSugarRepository<XyRandomizationRecord> _randomRep;
    /// <summary>训练会话记录仓储</summary>
    private readonly SqlSugarRepository<XyTrainingSession> _sessionRep;
    /// <summary>训练细分 Trial 行为日志流水仓储</summary>
    private readonly SqlSugarRepository<XyTrainingTrial> _trialRep;
    /// <summary>测评量表响应答卷仓储</summary>
    private readonly SqlSugarRepository<XyScaleResponse> _scaleResponseRep;
    /// <summary>量表单题得分明细仓储</summary>
    private readonly SqlSugarRepository<XyScaleAnswer> _scaleAnswerRep;
    /// <summary>数据锁库信息记录仓储</summary>
    private readonly SqlSugarRepository<XyDataLock> _lockRep;
    /// <summary>数据导出申请记录表仓储</summary>
    private readonly SqlSugarRepository<XyExportJob> _exportRep;
    /// <summary>导出下载审计日志仓储</summary>
    private readonly SqlSugarRepository<XyExportDownloadLog> _downloadLogRep;
    /// <summary>审计日志仓储</summary>
    private readonly SqlSugarRepository<XyAuditEvent> _auditRep;
    /// <summary>权限守卫安全组件</summary>
    private readonly XyAccessGuard _accessGuard;

    /// <summary>
    /// 构造函数，装配各项仓储与守卫依赖
    /// </summary>
    public XyResearchService(
        SqlSugarRepository<XyProject> projectRep, 
        SqlSugarRepository<XyProjectMember> projectMemberRep, 
        SqlSugarRepository<SysUser> sysUserRep, 
        SqlSugarRepository<XyParticipant> participantRep, 
        SqlSugarRepository<XyRctGroup> groupRep, 
        SqlSugarRepository<XyRandomizationRecord> randomRep, 
        SqlSugarRepository<XyTrainingSession> sessionRep, 
        SqlSugarRepository<XyTrainingTrial> trialRep, 
        SqlSugarRepository<XyScaleResponse> scaleResponseRep, 
        SqlSugarRepository<XyScaleAnswer> scaleAnswerRep, 
        SqlSugarRepository<XyDataLock> lockRep, 
        SqlSugarRepository<XyExportJob> exportRep, 
        SqlSugarRepository<XyExportDownloadLog> downloadLogRep,
        SqlSugarRepository<XyAuditEvent> auditRep, 
        XyAccessGuard accessGuard)
    {
        _projectRep = projectRep;
        _projectMemberRep = projectMemberRep;
        _sysUserRep = sysUserRep;
        _participantRep = participantRep;
        _groupRep = groupRep;
        _randomRep = randomRep;
        _sessionRep = sessionRep;
        _trialRep = trialRep;
        _scaleResponseRep = scaleResponseRep;
        _scaleAnswerRep = scaleAnswerRep;
        _lockRep = lockRep;
        _exportRep = exportRep;
        _downloadLogRep = downloadLogRep;
        _auditRep = auditRep;
        _accessGuard = accessGuard;
    }

    /// <summary>
    /// 获取科研项目分页列表。
    /// 仅展示当前登录人在项目成员中被明确授权的项目，包含项目内在册被试数与成员数的计数统计。
    /// </summary>
    /// <param name="input">分页与关键字参数</param>
    /// <returns>项目信息分页包装实体</returns>
    [HttpPost("project/page"), DisplayName("心忆轻训研究项目分页")]
    public async Task<SqlSugarPagedList<XyProjectOutput>> ProjectPage(XyPageInput input)
    {
        // 校验科研端准入权限
        await _accessGuard.RequireResearchAccess();
        
        // 数据权限：拉取当前登录人被授权的项目主键 Id 列表（系统超级管理员返回 null 即看全部）
        var projectIds = await GetAuthorizedProjectIds();
        var status = input.Status.HasValue ? (XyReviewStatusEnum)input.Status.Value : default;
        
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
            
        // 动态统计项目下的受试人数与团队成员数量
        foreach (var item in page.Items)
        {
            item.ParticipantCount = await _participantRep.AsQueryable().Where(u => u.ProjectId == item.Id).CountAsync();
            item.MemberCount = await _projectMemberRep.AsQueryable().Where(u => u.ProjectId == item.Id).CountAsync();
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
    public async Task<long> AddProject(AddXyProjectInput input)
    {
        await _accessGuard.RequireResearchManagerAccess();
        
        // 格式清洗与时间轴有效性校验
        NormalizeProjectInput(input);
        ValidateProjectPeriod(input.StartDate, input.EndDate);
        
        if (await _projectRep.IsAnyAsync(u => u.ProjectCode == input.ProjectCode)) throw Oops.Oh("研究项目编号不能重复");
        
        var entity = input.Adapt<XyProject>();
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
    public async Task UpdateProject(UpdateXyProjectInput input)
    {
        await _accessGuard.RequireResearchManagerAccess();
        await EnsureResearchProjectAccess(input.Id);
        
        NormalizeProjectInput(input);
        ValidateProjectPeriod(input.StartDate, input.EndDate);
        
        if (await _projectRep.IsAnyAsync(u => u.ProjectCode == input.ProjectCode && u.Id != input.Id)) throw Oops.Oh("研究项目编号不能重复");
        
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
    public async Task ArchiveProject(XyIdInput input)
    {
        await _accessGuard.RequireResearchManagerAccess();
        await EnsureResearchProjectAccess(input.Id);
        
        var entity = await _projectRep.GetByIdAsync(input.Id) ?? throw Oops.Oh("研究项目不存在");
        if (entity.Status == XyReviewStatusEnum.Closed) return;
        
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
    public async Task<List<XyProjectMemberOutput>> ProjectMemberList([FromQuery] long projectId)
    {
        await _accessGuard.RequireResearchAccess();
        await EnsureResearchProjectAccess(projectId);
        
        // 左关联 SysUser 提取对应团队成员的真实姓名与系统登录账号
        return await _projectMemberRep.AsQueryable()
            .LeftJoin<SysUser>((u, a) => u.UserId == a.Id)
            .Where(u => u.ProjectId == projectId)
            .OrderBy(u => u.RoleCode)
            .Select((u, a) => new XyProjectMemberOutput
            {
                Id = u.Id,
                ProjectId = u.ProjectId,
                UserId = u.UserId,
                Account = a.Account,
                RealName = a.RealName,
                RoleCode = u.RoleCode,
                CreateTime = u.CreateTime
            })
            .ToListAsync();
    }

    /// <summary>
    /// 保存或修改科研项目的项目成员角色授权。
    /// 成员角色包括：xinyi_project_owner（项目发起人）、xinyi_pi（主要研究者）、xinyi_data_analyst（数据分析师）、xinyi_demo_viewer（仅脱敏演示）。
    /// </summary>
    /// <param name="input">项目成员录入对象</param>
    /// <returns>保存的记录主键Id</returns>
    [HttpPost("project/member"), DisplayName("心忆轻训保存项目成员")]
    public async Task<long> SaveProjectMember(XyProjectMemberInput input)
    {
        await _accessGuard.RequireResearchManagerAccess();
        await EnsureResearchProjectAccess(input.ProjectId);
        
        input.RoleCode = input.RoleCode.Trim();
        ValidateProjectMemberRole(input.RoleCode); // 验证角色规范
        
        if (!await _sysUserRep.IsAnyAsync(u => u.Id == input.UserId)) throw Oops.Oh("项目成员用户不存在");
        if (await _projectMemberRep.IsAnyAsync(u => u.ProjectId == input.ProjectId && u.UserId == input.UserId && u.Id != input.Id))
            throw Oops.Oh("该用户已是项目成员，请直接编辑成员角色");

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
    public async Task DeleteProjectMember(long id)
    {
        await _accessGuard.RequireResearchManagerAccess();
        
        var entity = await _projectMemberRep.GetByIdAsync(id) ?? throw Oops.Oh("项目成员不存在");
        await EnsureResearchProjectAccess(entity.ProjectId);
        
        var project = await _projectRep.GetByIdAsync(entity.ProjectId) ?? throw Oops.Oh("研究项目不存在");
        // 锁住 PI 成员删除限制
        if (project.PiUserId == entity.UserId && entity.RoleCode == "xinyi_pi") throw Oops.Oh("不能删除项目PI成员，请先调整项目PI");
        
        await _projectMemberRep.DeleteAsync(entity);
        await WriteAudit("ResearchProjectMemberDelete", entity.ProjectId, $"删除项目成员：UserId={entity.UserId}, Role={entity.RoleCode}");
    }

    /// <summary>
    /// 分页获取科研端受试被试档案列表。
    /// 科研合规/隐私防泄漏控制：
    /// 系统通过 CanViewRawResearchData 判断用户是否拥有查看原始敏感信息的权限（限 PI/Owner/特权管理员）。
    /// 如果无此高级角色（普通数据分析员或教学辅助等），系统将自动执行“去隐私双盲脱敏”：
    /// 1. 调用 XyDataMasker.MaskCode 将受试编号（ParticipantNo）遮蔽；
    /// 2. 隐藏 RCT 分组 ID、组别 Code 和盲标 BlindLabel（全部置 null 并标记 IsMasked = true）。
    /// </summary>
    /// <param name="input">分页筛选参数</param>
    /// <returns>被试受试档案列表分页</returns>
    [HttpPost("participant/page"), DisplayName("心忆轻训科研被试分页")]
    public async Task<SqlSugarPagedList<XyResearchParticipantOutput>> ParticipantPage(XyPageInput input)
    {
        await _accessGuard.RequireResearchAccess();
        
        // 关键合规判定：是否拥有查看未经盲标混淆及去隐私的原始科研数据的权限
        var canViewRaw = await CanViewRawResearchData();
        var projectIds = await GetAuthorizedProjectIds();
        var status = input.Status.HasValue ? (XyParticipantStatusEnum)input.Status.Value : default;
        
        var page = await _participantRep.AsQueryable()
            .LeftJoin<XyRctGroup>((u, g) => u.RctGroupId == g.Id)
            .WhereIF(projectIds != null, u => projectIds.Contains(u.ProjectId))
            .WhereIF(input.ProjectId.HasValue, u => u.ProjectId == input.ProjectId)
            .WhereIF(input.Status.HasValue, u => u.Status == status)
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword), u => u.ParticipantNo.Contains(input.Keyword))
            .OrderBy(u => u.ParticipantNo)
            .Select((u, g) => new XyResearchParticipantOutput
            {
                Id = u.Id,
                UserId = u.UserId,
                ParticipantNo = u.ParticipantNo,
                ProjectId = u.ProjectId,
                SchoolId = u.SchoolId,
                ClassId = u.ClassId,
                GradeName = u.GradeName,
                Gender = u.Gender,
                AgeRange = u.AgeRange,
                IsMinor = u.IsMinor,
                ConsentStatus = u.ConsentStatus,
                GuardianConsentStatus = u.GuardianConsentStatus,
                RctGroupId = u.RctGroupId,
                RctGroupCode = g.GroupCode,
                RctBlindLabel = g.BlindLabel,
                RiskLevel = u.RiskLevel,
                Status = u.Status
            })
            .ToPagedListAsync(input.Page, input.PageSize);
            
        // 如果无查看敏感数据的原始权限，执行临床双盲及去隐私处理（敏感数据模糊化）
        if (!canViewRaw)
        {
            foreach (var item in page.Items)
            {
                item.ParticipantNo = XyDataMasker.MaskCode(item.ParticipantNo);
                item.RctGroupId = null;
                item.RctGroupCode = null;
                item.RctBlindLabel = null;
                item.IsMasked = true; // 告知前端此数据已脱敏
            }
        }
        
        await WriteAudit("ResearchParticipantRead", input.ProjectId, $"科研被试分页读取：Page={input.Page}, PageSize={input.PageSize}, Masked={!canViewRaw}");
        return page;
    }

    /// <summary>
    /// 科研 PI 或管理员手动调整受试者阶段状态。
    /// 控制规则：1. 锁库校验拦截（EnsureProjectWritable）；2. 被试流转至 Withdrawn（撤回）、Lost（失访）或 Frozen（冻结）时，必须填写详细说明与备注。
    /// </summary>
    /// <param name="input">包含被试Id与切换的目标状态</param>
    [HttpPost("participant/status"), DisplayName("心忆轻训更新被试状态")]
    public async Task UpdateParticipantStatus(XyParticipantStatusInput input)
    {
        await _accessGuard.RequireResearchManagerAccess();
        
        var participant = await _participantRep.GetByIdAsync(input.Id) ?? throw Oops.Oh("被试不存在");
        await EnsureResearchProjectAccess(participant.ProjectId);
        
        // 如果项目已锁库，禁止在此修改被试的入组或激活状态
        await EnsureProjectWritable(participant.ProjectId);
        
        // 验证变迁状态规范和异常时必填原因逻辑
        ValidateParticipantStatusChange(input.Status, input.Remark);
        if (participant.Status == input.Status) return;
        
        var oldStatus = participant.Status;
        participant.Status = input.Status;
        await _participantRep.AsUpdateable(participant).UpdateColumns(u => u.Status).ExecuteCommandAsync();
        
        await WriteAudit("ResearchParticipantStatusChange", participant.ProjectId, $"更新被试状态：{participant.ParticipantNo}, {oldStatus}->{input.Status}, Remark={input.Remark}", participant.Id);
    }

    /// <summary>
    /// 获取指定科研项目下的 RCT 分组列表及当前组的被试样本登记计数。
    /// </summary>
    /// <param name="projectId">科研项目主键Id</param>
    /// <returns>RCT组别信息列表</returns>
    [HttpGet("rct/group/list"), DisplayName("心忆轻训RCT组别列表")]
    public async Task<List<XyRctGroupOutput>> RctGroupList([FromQuery] long projectId)
    {
        await _accessGuard.RequireResearchAccess();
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
    public async Task<long> SaveRctGroup(XyRctGroupInput input)
    {
        await _accessGuard.RequireResearchManagerAccess();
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
    public async Task DeleteRctGroup(long id)
    {
        await _accessGuard.RequireResearchManagerAccess();
        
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
    public async Task<SqlSugarPagedList<XyRctRandomizationOutput>> RandomizationPage(XyPageInput input)
    {
        await _accessGuard.RequireResearchAccess();
        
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
    public async Task<XyRctBalanceReportOutput> BalanceReport([FromQuery] long projectId)
    {
        await _accessGuard.RequireResearchAccess();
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
    public async Task<XyRctBalanceReportOutput> Randomize(XyRctRandomizeInput input)
    {
        await _accessGuard.RequireResearchManagerAccess();
        await EnsureResearchProjectAccess(input.ProjectId);
        await EnsureProjectWritable(input.ProjectId);
        
        input.RandomSeed = input.RandomSeed.Trim();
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
        var participants = await _participantRep.AsQueryable().Where(u => u.ProjectId == input.ProjectId && u.RctGroupId == null).OrderBy(u => u.ParticipantNo).ToListAsync();
        
        // 按照组比例展开生成带有加权比重的分组槽
        var weightedGroups = groups.SelectMany(u => Enumerable.Repeat(u, u.Ratio)).ToList();
        
        // 创建带有抗冲突 SHA256 转换的确定性伪随机数引擎（以保证在多次校验下只要种子固定，洗牌流完全一致）
        var baseSeed = XyHash.DeterministicSeed(input.RandomSeed);
        var records = new List<XyRandomizationRecord>();

        // 分层随机：按分层变量分桶，每桶内独立按 Ratio 加权随机分配
        var stratifyVars = input.StratifyVariables ?? new List<string>();
        var buckets = XyStratify.GroupByStrata(participants, stratifyVars, (p, v) =>
            v switch { "gender" => p.Gender, "ageRange" => p.AgeRange, "gradeName" => p.GradeName, _ => null });

        foreach (var bucket in buckets)
        {
            var bucketSeed = baseSeed + bucket.Key.GetHashCode();
            var rnd = new Random(bucketSeed);
            var shuffled = bucket.Value.OrderBy(_ => rnd.Next()).ToList();

            foreach (var item in shuffled.Select((value, index) => new { value, index }))
            {
                var group = weightedGroups[item.index % weightedGroups.Count];
                item.value.RctGroupId = group.Id;
                await _participantRep.AsUpdateable(item.value).UpdateColumns(u => u.RctGroupId).ExecuteCommandAsync();
                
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
        
        if (records.Count > 0) await _randomRep.InsertRangeAsync(records);
        
        await WriteAudit("RctRandomize", input.ProjectId, $"执行RCT随机分组：Seed={input.RandomSeed}, Count={participants.Count}");
        return await BuildBalanceReport(input.ProjectId);
    }

    /// <summary>
    /// 锁定当前项目的 RCT 分组。
    /// 锁定后该项目的组比例配置与随机洗牌动作被永久固锁，防止后期违规干预盲态，契合GCP规范。
    /// </summary>
    /// <param name="input">包含项目Id</param>
    [HttpPost("rct/lock"), DisplayName("心忆轻训锁定RCT分组")]
    public async Task LockRct(XyIdInput input)
    {
        await _accessGuard.RequireResearchManagerAccess();
        await EnsureResearchProjectAccess(input.Id);
        await EnsureProjectWritable(input.Id);
        
        var groups = await _groupRep.AsQueryable().Where(u => u.ProjectId == input.Id).ToListAsync();
        if (groups.Count == 0) throw Oops.Oh("请先配置RCT组别");
        
        foreach (var group in groups) group.IsLocked = true;
        await _groupRep.UpdateRangeAsync(groups);
        
        await WriteAudit("RctLock", input.Id, $"锁定RCT分组：GroupCount={groups.Count}");
    }

    /// <summary>
    /// 获取科研项目数据完整率报告。
    /// 完整率规则保持为纯计算：应用层只负责取数，核心判定不依赖数据库副作用。
    /// </summary>
    [HttpGet("data-integrity"), DisplayName("心忆轻训数据完整率报告")]
    public async Task<XyResearchDataIntegrityOutput> DataIntegrity([FromQuery] long projectId)
    {
        await _accessGuard.RequireResearchAccess();
        await EnsureResearchProjectAccess(projectId);

        var participantIds = await _participantRep.AsQueryable()
            .Where(u => u.ProjectId == projectId)
            .Select(u => u.Id)
            .ToListAsync();
        var participantCount = participantIds.Count;

        var consentCompleted = await _participantRep.AsQueryable()
            .Where(u => u.ProjectId == projectId && (u.ConsentStatus == XyConsentStatusEnum.Signed || u.ConsentStatus == XyConsentStatusEnum.OfflineGuardianConfirmed))
            .CountAsync();
        var guardianRequired = await _participantRep.AsQueryable()
            .Where(u => u.ProjectId == projectId && u.IsMinor)
            .CountAsync();
        var guardianCompleted = await _participantRep.AsQueryable()
            .Where(u => u.ProjectId == projectId && u.IsMinor && (u.GuardianConsentStatus == XyConsentStatusEnum.Signed || u.GuardianConsentStatus == XyConsentStatusEnum.OfflineGuardianConfirmed))
            .CountAsync();
        var rctAssigned = await _participantRep.AsQueryable()
            .Where(u => u.ProjectId == projectId && u.RctGroupId != null)
            .CountAsync();

        var finishedSessionCount = await _sessionRep.AsQueryable()
            .Where(u => u.ProjectId == projectId && u.Status == XySessionStatusEnum.Finished)
            .CountAsync();
        var uploadedSessionCount = await _sessionRep.AsQueryable()
            .Where(u => u.ProjectId == projectId && (u.Status == XySessionStatusEnum.Uploaded || u.Status == XySessionStatusEnum.Finished))
            .CountAsync();
        var trainingFinishedParticipants = await _sessionRep.AsQueryable()
            .Where(u => u.ProjectId == projectId && u.Status == XySessionStatusEnum.Finished)
            .Select(u => u.ParticipantId)
            .Distinct()
            .CountAsync();

        var sessionIds = await _sessionRep.AsQueryable()
            .Where(u => u.ProjectId == projectId)
            .Select(u => u.Id)
            .ToListAsync();
        var trialCount = sessionIds.Count == 0 ? 0 : await _trialRep.AsQueryable().Where(u => sessionIds.Contains(u.SessionId)).CountAsync();
        var validTrialCount = sessionIds.Count == 0 ? 0 : await _trialRep.AsQueryable().Where(u => sessionIds.Contains(u.SessionId) && u.IsValidTrial).CountAsync();

        var scaleResponseCount = participantIds.Count == 0 ? 0 : await _scaleResponseRep.AsQueryable()
            .Where(u => participantIds.Contains(u.ParticipantId))
            .CountAsync();
        var t0Completed = participantIds.Count == 0 ? 0 : await _scaleResponseRep.AsQueryable()
            .Where(u => participantIds.Contains(u.ParticipantId) && u.TimePoint == XyScaleTimePointEnum.T0)
            .Select(u => u.ParticipantId)
            .Distinct()
            .CountAsync();
        var t1Completed = participantIds.Count == 0 ? 0 : await _scaleResponseRep.AsQueryable()
            .Where(u => participantIds.Contains(u.ParticipantId) && u.TimePoint == XyScaleTimePointEnum.T1)
            .Select(u => u.ParticipantId)
            .Distinct()
            .CountAsync();
        var t2Completed = participantIds.Count == 0 ? 0 : await _scaleResponseRep.AsQueryable()
            .Where(u => participantIds.Contains(u.ParticipantId) && u.TimePoint == XyScaleTimePointEnum.T2)
            .Select(u => u.ParticipantId)
            .Distinct()
            .CountAsync();
        var t3Completed = participantIds.Count == 0 ? 0 : await _scaleResponseRep.AsQueryable()
            .Where(u => participantIds.Contains(u.ParticipantId) && u.TimePoint == XyScaleTimePointEnum.T3)
            .Select(u => u.ParticipantId)
            .Distinct()
            .CountAsync();

        var output = new XyResearchDataIntegrityOutput
        {
            ProjectId = projectId,
            ParticipantCount = participantCount,
            ConsentCompletedCount = consentCompleted,
            GuardianRequiredCount = guardianRequired,
            GuardianCompletedCount = guardianCompleted,
            RctAssignedCount = rctAssigned,
            TrainingFinishedParticipants = trainingFinishedParticipants,
            FinishedSessionCount = finishedSessionCount,
            UploadedSessionCount = uploadedSessionCount,
            TrialCount = trialCount,
            ValidTrialCount = validTrialCount,
            ScaleResponseCount = scaleResponseCount,
            T0CompletedCount = t0Completed,
            T1CompletedCount = t1Completed,
            T2CompletedCount = t2Completed,
            T3CompletedCount = t3Completed,
            MissingBaselineCount = Math.Max(participantCount - t0Completed, 0)
        };
        output.DataCompletenessRate = CalculateDataCompletenessRate(output);
        output.Issues = BuildDataIntegrityIssues(output);
        output.IsLockReady = output.Issues.Count == 0;

        await WriteAudit("ResearchDataIntegrityRead", projectId, $"读取数据完整率报告：Rate={output.DataCompletenessRate}, Issues={output.Issues.Count}");
        return output;
    }

    /// <summary>
    /// 科研端查询本项目锁库版本。
    /// </summary>
    [HttpPost("data-lock/page"), DisplayName("心忆轻训科研锁库版本分页")]
    public async Task<SqlSugarPagedList<XyComplianceDataLockOutput>> DataLockPage(XyPageInput input)
    {
        await _accessGuard.RequireResearchAccess();
        var projectIds = await GetAuthorizedProjectIds();

        var page = await _lockRep.AsQueryable()
            .WhereIF(projectIds != null, u => projectIds.Contains(u.ProjectId))
            .WhereIF(input.ProjectId.HasValue, u => u.ProjectId == input.ProjectId)
            .OrderByDescending(u => u.CreateTime)
            .Select(u => new XyComplianceDataLockOutput
            {
                Id = u.Id,
                ProjectId = u.ProjectId,
                LockVersion = u.LockVersion,
                HashSha256 = u.HashSha256,
                LockReason = u.LockReason,
                IsLocked = u.IsLocked,
                CreateTime = u.CreateTime
            })
            .ToPagedListAsync(input.Page, input.PageSize);

        await WriteAudit("ResearchDataLockRead", input.ProjectId, $"科研锁库版本读取：Page={input.Page}, PageSize={input.PageSize}");
        return page;
    }

    /// <summary>
    /// 解锁已锁定的数据版本。
    /// 当前不新增审批表，采用 PI/项目负责人权限 + 必填原因 + 审计事件完成最小闭环。
    /// </summary>
    [HttpPost("data-lock/release"), DisplayName("心忆轻训数据锁库解锁")]
    public async Task ReleaseDataLock(XyDataUnlockInput input)
    {
        await _accessGuard.RequireResearchManagerAccess();
        if (string.IsNullOrWhiteSpace(input.Remark)) throw Oops.Oh("解锁原因不能为空");

        var entity = await _lockRep.GetByIdAsync(input.Id) ?? throw Oops.Oh("锁库版本不存在");
        await EnsureResearchProjectAccess(entity.ProjectId);

        if (!entity.IsLocked) return;
        entity.IsLocked = false;
        await _lockRep.AsUpdateable(entity).UpdateColumns(u => u.IsLocked).ExecuteCommandAsync();

        await WriteAudit("DataLockRelease", entity.ProjectId, $"数据锁库解锁：LockVersion={entity.LockVersion}, Remark={input.Remark}");
    }

    /// <summary>
    /// 分页拉取训练 Session 流水详情。
    /// 如果当前操作人非 PI/管理员，系统在读出数据后将自动屏蔽被试编号，并将敏感的设备校验 JSON 快照和
    /// 行为遥测 JSON 快照脱敏化为简述，防止学术偏见或不合规阅览。
    /// </summary>
    /// <param name="input">分页查询对象</param>
    /// <returns>会话分页结果</returns>
    [HttpPost("training/session/page"), DisplayName("心忆轻训训练Session分页")]
    public async Task<SqlSugarPagedList<XyResearchTrainingSessionOutput>> SessionPage(XyPageInput input)
    {
        await _accessGuard.RequireResearchAccess();
        var canViewRaw = await CanViewRawResearchData();
        var projectIds = await GetAuthorizedProjectIds();
        
        var page = await _sessionRep.AsQueryable()
            .LeftJoin<XyParticipant>((u, p) => u.ParticipantId == p.Id)
            .WhereIF(projectIds != null, u => projectIds.Contains(u.ProjectId))
            .WhereIF(input.ProjectId.HasValue, u => u.ProjectId == input.ProjectId)
            .OrderByDescending(u => u.StartTime)
            .Select((u, p) => new XyResearchTrainingSessionOutput
            {
                Id = u.Id,
                ParticipantId = u.ParticipantId,
                ParticipantNo = p.ParticipantNo,
                ProjectId = u.ProjectId,
                TaskId = u.TaskId,
                TaskType = u.TaskType,
                StartTime = u.StartTime,
                EndTime = u.EndTime,
                TotalTrialsCount = u.TotalTrialsCount,
                CorrectTrialsCount = u.CorrectTrialsCount,
                AverageReactionTime = u.AverageReactionTime,
                DeviceCheckSnapshotJson = u.DeviceCheckSnapshotJson,
                QualityTelemetryJson = u.QualityTelemetryJson,
                Status = u.Status
            })
            .ToPagedListAsync(input.Page, input.PageSize);
            
        // 双盲/去隐私处理：将 JSON 串用 XyDataMasker.JsonSummary 提炼简述脱敏
        if (!canViewRaw)
        {
            foreach (var item in page.Items)
            {
                item.ParticipantNo = XyDataMasker.MaskCode(item.ParticipantNo);
                item.DeviceCheckSnapshotJson = XyDataMasker.JsonSummary(item.DeviceCheckSnapshotJson);
                item.QualityTelemetryJson = XyDataMasker.JsonSummary(item.QualityTelemetryJson);
                item.IsMasked = true;
            }
        }
        
        await WriteAudit("ResearchSessionRead", input.ProjectId, $"科研训练Session读取：Page={input.Page}, PageSize={input.PageSize}, Masked={!canViewRaw}");
        return page;
    }

    /// <summary>
    /// 获取某次认知训练 Session 会话内明细的 Trial 数据包。
    /// 若处于脱敏状态，系统将自动彻底擦除刺激的具体内容（StimulusContent）、荷载参数（StimulusPayloadJson）以及
    /// 具体的按键行为（KeyPressed），确保临床防偏见要求。
    /// </summary>
    /// <param name="id">Session主键Id</param>
    /// <returns>Trial流水列表</returns>
    [HttpGet("training/session/{id:long}/trials"), DisplayName("心忆轻训训练Trial明细")]
    public async Task<List<XyResearchTrialOutput>> Trials(long id)
    {
        await _accessGuard.RequireResearchAccess();
        var canViewRaw = await CanViewRawResearchData();
        
        var session = await _sessionRep.GetByIdAsync(id) ?? throw Oops.Oh("训练Session不存在");
        await EnsureResearchProjectAccess(session.ProjectId);
        
        var rows = await _trialRep.AsQueryable()
            .Where(u => u.SessionId == id)
            .OrderBy(u => u.TrialIndex)
            .Select(u => new XyResearchTrialOutput
            {
                Id = u.Id,
                SessionId = u.SessionId,
                ParticipantId = u.ParticipantId,
                TaskId = u.TaskId,
                TrialIndex = u.TrialIndex,
                TrialType = u.TrialType,
                StimulusId = u.StimulusId,
                DifficultyLevel = u.DifficultyLevel,
                StimulusType = u.StimulusType,
                StimulusContent = u.StimulusContent,
                StimulusPayloadJson = u.StimulusPayloadJson,
                ScheduledShowTime = u.ScheduledShowTime,
                ActualShowTime = u.ActualShowTime,
                TimingErrorMs = u.TimingErrorMs,
                ResponseTime = u.ResponseTime,
                ReactionTimeMs = u.ReactionTimeMs,
                KeyPressed = u.KeyPressed,
                IsCorrect = u.IsCorrect,
                IsTimeout = u.IsTimeout,
                IsFocusLost = u.IsFocusLost,
                IsVisibilityHidden = u.IsVisibilityHidden,
                IsFullscreenExit = u.IsFullscreenExit,
                IsLongFrame = u.IsLongFrame,
                IsValidTrial = u.IsValidTrial,
                InvalidReason = u.InvalidReason
            })
            .ToListAsync();
            
        // 合规敏感数据擦除
        if (!canViewRaw)
        {
            foreach (var item in rows)
            {
                item.StimulusContent = null;
                item.StimulusPayloadJson = null;
                item.KeyPressed = null;
                item.IsMasked = true;
            }
        }
        
        await WriteAudit("ResearchTrialRead", session.ProjectId, $"读取Trial明细：SessionId={id}, Count={rows.Count}, Masked={!canViewRaw}", session.ParticipantId);
        return rows;
    }

    /// <summary>
    /// 分页拉取受试者的量表测评响应答卷。
    /// 包含对于非特权管理角色的被试受试编号遮掩过滤。
    /// </summary>
    /// <param name="input">分页查询对象</param>
    /// <returns>量表响应分页结果</returns>
    [HttpPost("scale/response/page"), DisplayName("心忆轻训量表响应分页")]
    public async Task<SqlSugarPagedList<XyResearchScaleResponseOutput>> ScaleResponsePage(XyPageInput input)
    {
        await _accessGuard.RequireResearchAccess();
        var canViewRaw = await CanViewRawResearchData();
        var projectIds = await GetAuthorizedProjectIds();
        
        var page = await _scaleResponseRep.AsQueryable()
            .LeftJoin<XyParticipant>((u, p) => u.ParticipantId == p.Id)
            .WhereIF(projectIds != null, (u, p) => projectIds.Contains(p.ProjectId))
            .WhereIF(input.ProjectId.HasValue, (u, p) => p.ProjectId == input.ProjectId)
            .WhereIF(input.ParticipantId.HasValue, (u, p) => u.ParticipantId == input.ParticipantId)
            .WhereIF(input.ScaleId.HasValue, (u, p) => u.ScaleId == input.ScaleId)
            .OrderByDescending((u, p) => u.SubmittedTime)
            .Select((u, p) => new XyResearchScaleResponseOutput
            {
                Id = u.Id,
                ParticipantId = u.ParticipantId,
                ParticipantNo = p.ParticipantNo,
                ScaleId = u.ScaleId,
                TimePoint = u.TimePoint,
                TotalScore = u.TotalScore,
                Feedback = u.Feedback,
                SubmittedTime = u.SubmittedTime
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
        
        await WriteAudit("ResearchScaleResponseRead", input.ProjectId, $"科研量表响应读取：Page={input.Page}, PageSize={input.PageSize}, Masked={!canViewRaw}");
        return page;
    }

    /// <summary>
    /// 获取某张测评量表答卷内每一道心理测评单题的答案及单项得分。
    /// 仅限项目 PI 或科研管理员可以读取以杜绝实验信息泄露。
    /// </summary>
    /// <param name="id">量表答卷响应ResponseId</param>
    /// <returns>心理问卷多题目得分及作答列表</returns>
    [HttpGet("scale/response/{id:long}/answers"), DisplayName("心忆轻训量表答案明细")]
    public async Task<List<XyResearchScaleAnswerOutput>> ScaleAnswers(long id)
    {
        await _accessGuard.RequireResearchAccess();
        await _accessGuard.RequireResearchManagerAccess(); // 强阻断，仅限 PI/管理员 阅览
        
        var response = await _scaleResponseRep.GetByIdAsync(id) ?? throw Oops.Oh("量表响应不存在");
        var participant = await _participantRep.GetByIdAsync(response.ParticipantId) ?? throw Oops.Oh("被试不存在");
        await EnsureResearchProjectAccess(participant.ProjectId);
        
        var rows = await _scaleAnswerRep.AsQueryable()
            .Where(u => u.ResponseId == id)
            .OrderBy(u => u.QuestionId)
            .Select(u => new XyResearchScaleAnswerOutput
            {
                Id = u.Id,
                ResponseId = u.ResponseId,
                QuestionId = u.QuestionId,
                OptionId = u.OptionId,
                Score = u.Score
            })
            .ToListAsync();
            
        await WriteAudit("ResearchScaleAnswerRead", participant.ProjectId, $"读取量表答案明细：ResponseId={id}, Count={rows.Count}", participant.Id);
        return rows;
    }

    /// <summary>
    /// 对科研项目进行一键锁库。
    /// 锁库后该项目在册的全部被试档案状态、RCT随机分组分配状态、历史Session/Trial明细及所有量表答卷
    /// 均处于只读归档状态，任何后续上传、删除均被逻辑断阻。
    /// 系统同时将使用 SHA256 哈希引擎把当前被试样本量、Session完成人次等指标结合动态盐值计算哈希，作为数据一致性指纹证书。
    /// </summary>
    /// <param name="input">包含要锁定的项目Id与锁库说明</param>
    /// <returns>数据指纹与锁库状态详情</returns>
    [HttpPost("data-lock"), DisplayName("心忆轻训数据锁库")]
    public async Task<object> DataLock(XyDataLockInput input)
    {
        await _accessGuard.RequireResearchManagerAccess();
        await EnsureResearchProjectAccess(input.ProjectId);
        
        if (await _lockRep.IsAnyAsync(u => u.ProjectId == input.ProjectId && u.IsLocked)) throw Oops.Oh("该项目已经锁库");
        
        if (string.IsNullOrWhiteSpace(input.LockReason)) throw Oops.Oh("锁库原因不能为空");

        var integrity = await DataIntegrity(input.ProjectId);
        var sessionCount = await _sessionRep.AsQueryable().Where(u => u.ProjectId == input.ProjectId).CountAsync();
        var participantCount = await _participantRep.AsQueryable().Where(u => u.ProjectId == input.ProjectId).CountAsync();
        
        // 生成抗碰撞防篡改的数据一致性指纹凭证
        var hash = XyHash.Sha256($"{input.ProjectId}:{participantCount}:{sessionCount}:{integrity.TrialCount}:{integrity.ScaleResponseCount}:{DateTime.Now:O}");
        
        var entity = new XyDataLock 
        { 
            ProjectId = input.ProjectId, 
            LockVersion = DateTime.Now.ToString("yyyyMMddHHmmss"), 
            HashSha256 = hash, 
            LockReason = input.LockReason 
        };
        var newEntity = await _lockRep.AsInsertable(entity).ExecuteReturnEntityAsync();
        var id = newEntity.Id;
        
        await WriteAudit("DataLock", input.ProjectId, $"数据锁库：{input.LockReason}，Hash={hash}，完整率={integrity.DataCompletenessRate}");
        return new { projectId = input.ProjectId, dataLockId = id, dataHashSha256 = hash, status = "Locked" };
    }

    /// <summary>
    /// 申请将项目下的数据集（如 12周RCT实验原始明细）进行导出。
    /// 系统在后台异步创建导出工作任务（Status = Pending），需由数据安全委员会在后台审核合规性。
    /// </summary>
    /// <param name="input">包含项目Id及导出理由</param>
    /// <returns>新导出的工作包任务状态与预计就绪时间</returns>
    [HttpPost("export/apply"), DisplayName("心忆轻训科研导出申请")]
    public async Task<object> ExportApply(XyExportApplyInput input)
    {
        await _accessGuard.RequireResearchAccess();
        await EnsureResearchProjectAccess(input.ProjectId);
        
        var newEntity = await _exportRep.AsInsertable(new XyExportJob
        {
            ProjectId = input.ProjectId,
            DatasetType = input.DatasetType,
            ApplyReason = input.ApplyReason,
            Status = XyReviewStatusEnum.Pending,
            ExpireTime = DateTime.Now.AddDays(7) // 授权临时下载链接的有效期限制为一周
        }).ExecuteReturnEntityAsync();
        
        var id = newEntity.Id;
        return new { jobId = id, jobStatus = "Pending", etaSeconds = 30 };
    }

    /// <summary>
    /// 科研端查看本人授权项目下的导出任务状态与生成结果。
    /// </summary>
    [HttpPost("export/page"), DisplayName("心忆轻训科研导出任务分页")]
    public async Task<SqlSugarPagedList<XyComplianceExportJobOutput>> ExportPage(XyPageInput input)
    {
        await _accessGuard.RequireResearchAccess();
        var projectIds = await GetAuthorizedProjectIds();

        var page = await _exportRep.AsQueryable()
            .WhereIF(projectIds != null, u => projectIds.Contains(u.ProjectId))
            .WhereIF(input.ProjectId.HasValue, u => u.ProjectId == input.ProjectId)
            .OrderByDescending(u => u.CreateTime)
            .Select(u => new XyComplianceExportJobOutput
            {
                Id = u.Id,
                ProjectId = u.ProjectId,
                DatasetType = u.DatasetType,
                ApplyReason = u.ApplyReason,
                Status = u.Status,
                ExpireTime = u.ExpireTime,
                FileUrl = u.FileUrl,
                CreateTime = u.CreateTime
            })
            .ToPagedListAsync(input.Page, input.PageSize);

        await WriteAudit("ResearchExportRead", input.ProjectId, $"科研导出任务读取：Page={input.Page}, PageSize={input.PageSize}");
        return page;
    }

    /// <summary>
    /// 科研端下载导出文件前落审计，确保“谁在何时下载哪个数据包”可追溯。
    /// </summary>
    [HttpPost("export/download-log"), DisplayName("心忆轻训科研导出下载审计")]
    public async Task LogExportDownload(XyLogDownloadInput input)
    {
        await _accessGuard.RequireResearchAccess();
        var exportJob = await _exportRep.GetByIdAsync(input.ExportJobId) ?? throw Oops.Oh("导出任务不存在");
        await EnsureResearchProjectAccess(exportJob.ProjectId);
        AssertExportDownloadable(exportJob);

        await _downloadLogRep.InsertAsync(new XyExportDownloadLog
        {
            ExportJobId = input.ExportJobId,
            DownloadUserId = _accessGuard.UserId,
            DownloadTime = DateTime.Now,
            IpAddress = string.Empty
        });

        await WriteAudit("ExportDownload", exportJob.ProjectId, $"科研端记录导出下载：ExportJobId={input.ExportJobId}");
    }

    /// <summary>
    /// 确保某位科研人员被配置进项目成员表，且角色与登记一致。
    /// </summary>
    private async Task EnsureProjectMember(long projectId, long userId, string roleCode)
    {
        var member = await _projectMemberRep.AsQueryable().FirstAsync(u => u.ProjectId == projectId && u.UserId == userId);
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
        var allowedRoles = new[] { "xinyi_project_owner", "xinyi_pi", "xinyi_data_analyst", "xinyi_demo_viewer" };
        if (!allowedRoles.Contains(roleCode)) throw Oops.Oh("项目成员角色不在允许范围内");
    }

    /// <summary>
    /// 阶段变迁状态守卫：校验切换的目标被试状态合法性。
    /// 处于退出、失访、或冷冻等断裂期状态时，强制校验必须附带填写操作日志备注说明。
    /// </summary>
    private static void ValidateParticipantStatusChange(XyParticipantStatusEnum status, string remark)
    {
        var allowedStatuses = new[]
        {
            XyParticipantStatusEnum.PendingConsent,
            XyParticipantStatusEnum.PendingBaseline,
            XyParticipantStatusEnum.Training,
            XyParticipantStatusEnum.Paused,
            XyParticipantStatusEnum.Withdrawn,
            XyParticipantStatusEnum.Lost,
            XyParticipantStatusEnum.Completed,
            XyParticipantStatusEnum.Frozen
        };
        if (!allowedStatuses.Contains(status)) throw Oops.Oh("不支持将被试切换到该状态");
        
        // 强制合规约束：失访、退组等严重实验节点事件必须有手动原因录入，拒绝空白提报
        if ((status == XyParticipantStatusEnum.Withdrawn || status == XyParticipantStatusEnum.Lost || status == XyParticipantStatusEnum.Frozen)
            && string.IsNullOrWhiteSpace(remark))
            throw Oops.Oh("退出、失访或冻结被试必须填写原因");
    }

    /// <summary>
    /// 数据完整率纯计算口径：知情同意、RCT 分组、T0、训练完成是全员项，监护授权仅对未成年人计入。
    /// </summary>
    private static decimal CalculateDataCompletenessRate(XyResearchDataIntegrityOutput data)
    {
        if (data.ParticipantCount <= 0) return 0;

        var required = data.ParticipantCount * 4 + data.GuardianRequiredCount;
        if (required <= 0) return 0;

        var completed = data.ConsentCompletedCount
            + data.RctAssignedCount
            + data.T0CompletedCount
            + data.TrainingFinishedParticipants
            + data.GuardianCompletedCount;

        return Math.Round(completed * 1m / required, 4);
    }

    /// <summary>
    /// 数据锁库前问题归类纯函数，不在页面和查询中散落判定条件。
    /// </summary>
    private static List<string> BuildDataIntegrityIssues(XyResearchDataIntegrityOutput data)
    {
        var issues = new List<string>();
        if (data.ParticipantCount == 0) issues.Add("项目尚无被试，不能形成可锁库数据集");
        if (data.ConsentCompletedCount < data.ParticipantCount) issues.Add("仍有被试未完成知情同意");
        if (data.GuardianCompletedCount < data.GuardianRequiredCount) issues.Add("仍有未成年被试缺少监护授权");
        if (data.RctAssignedCount < data.ParticipantCount) issues.Add("仍有被试未完成 RCT 分组");
        if (data.MissingBaselineCount > 0) issues.Add("仍有被试未完成 T0 基线测评");
        if (data.TrainingFinishedParticipants == 0) issues.Add("尚无被试完成训练 Session");
        if (data.TrialCount > 0 && data.ValidTrialCount == 0) issues.Add("已有 Trial 数据但没有有效 Trial");
        return issues;
    }

    /// <summary>
    /// 下载前状态守卫：审批、生成、过期三类失败都直接阻断。
    /// </summary>
    private static void AssertExportDownloadable(XyExportJob exportJob)
    {
        if (exportJob.Status != XyReviewStatusEnum.Completed || string.IsNullOrWhiteSpace(exportJob.FileUrl))
            throw Oops.Oh("导出任务尚未生成完成，不能下载");
        if (exportJob.ExpireTime.HasValue && exportJob.ExpireTime.Value < DateTime.Now)
            throw Oops.Oh("导出文件已过期，请重新申请");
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

    /// <summary>
    /// 根据当前操作者凭证，读取并汇总其在项目成员登记表中已获授权操作的项目主键Id数组。
    /// 超级系统管理员直接返回 null 以豁免过滤。
    /// </summary>
    private async Task<List<long>?> GetAuthorizedProjectIds()
    {
        if (await _accessGuard.HasAnyRole("xinyi_system_admin")) return null;
        
        var memberProjectIds = await _projectMemberRep.AsQueryable()
            .Where(u => u.UserId == _accessGuard.UserId)
            .Select(u => u.ProjectId)
            .ToListAsync();
            
        var piProjectIds = await _projectRep.AsQueryable()
            .Where(u => u.PiUserId == _accessGuard.UserId)
            .Select(u => u.Id)
            .ToListAsync();
            
        return memberProjectIds.Concat(piProjectIds).Distinct().ToList();
    }

    /// <summary>
    /// 项目级权限检验，如果对未授权的科研项目数据进行查看或编辑，则阻断抛出异常。
    /// </summary>
    private async Task EnsureResearchProjectAccess(long projectId)
    {
        var projectIds = await GetAuthorizedProjectIds();
        if (projectIds != null && !projectIds.Contains(projectId)) throw Oops.Oh("无该研究项目数据访问权限");
    }

    /// <summary>
    /// 检测该项目是否已被锁库（只读归档），若锁库则抛出 Oops 拦截。
    /// </summary>
    private async Task EnsureProjectWritable(long projectId)
    {
        var hasActiveLock = await _lockRep.IsAnyAsync(u => u.ProjectId == projectId && u.IsLocked);
        if (!XyDataLockGuard.IsWriteForbidden(hasActiveLock)) return;

        await WriteAudit("DataLockWriteBlocked", projectId, "锁库后写入被拦截：科研端原始分组、被试状态或研究数据不可修改");
        throw Oops.Oh("项目已锁库，原始分组和研究数据不可修改");
    }

    /// <summary>
    /// 是否有读取未脱敏科研数据的特权权限（超级系统管理员、项目PI、或项目发起人拥有该特权）。
    /// </summary>
    private Task<bool> CanViewRawResearchData()
    {
        return _accessGuard.HasAnyRole("xinyi_project_owner", "xinyi_pi", "xinyi_system_admin");
    }

    /// <summary>
    /// 插入一条科研审计事件流水记录。
    /// </summary>
    private Task WriteAudit(string action, long? projectId, string summary, long? participantId = null)
    {
        return _auditRep.InsertAsync(new XyAuditEvent
        {
            UserId = _accessGuard.UserId,
            ParticipantId = participantId,
            ProjectId = projectId,
            Action = action,
            Summary = summary,
            EventTime = DateTime.Now
        });
    }
}

/// <summary>
/// 心忆轻训运营端服务。
/// 面向运营管理和试点协调人员，提供宏观受试留存分析（如七天、12周RCT留存率）、匿名积分排行榜、勋章创建与分发等运营指标统计。
/// </summary>
[ApiDescriptionSettings("心忆轻训运营端", Name = "XyOperation", Order = 104)]
[Route("api/xinyi/operation")]
public class XyOperationService : IDynamicApiController, ITransient
{
    /// <summary>被试学生档案仓储</summary>
    private readonly SqlSugarRepository<XyParticipant> _participantRep;
    /// <summary>训练Session会话仓储</summary>
    private readonly SqlSugarRepository<XyTrainingSession> _sessionRep;
    /// <summary>测评答卷仓储</summary>
    private readonly SqlSugarRepository<XyScaleResponse> _scaleResponseRep;
    /// <summary>积分台账明细仓储</summary>
    private readonly SqlSugarRepository<XyPointLedger> _pointLedgerRep;
    /// <summary>勋章配置定义仓储</summary>
    private readonly SqlSugarRepository<XyBadge> _badgeRep;
    /// <summary>用户勋章获得记录仓储</summary>
    private readonly SqlSugarRepository<XyUserBadge> _userBadgeRep;

    /// <summary>
    /// 构造函数，由注入器自动配置依赖仓储
    /// </summary>
    public XyOperationService(
        SqlSugarRepository<XyParticipant> participantRep,
        SqlSugarRepository<XyTrainingSession> sessionRep,
        SqlSugarRepository<XyScaleResponse> scaleResponseRep,
        SqlSugarRepository<XyPointLedger> pointLedgerRep,
        SqlSugarRepository<XyBadge> badgeRep,
        SqlSugarRepository<XyUserBadge> userBadgeRep)
    {
        _participantRep = participantRep;
        _sessionRep = sessionRep;
        _scaleResponseRep = scaleResponseRep;
        _pointLedgerRep = pointLedgerRep;
        _badgeRep = badgeRep;
        _userBadgeRep = userBadgeRep;
    }

    /// <summary>
    /// 获取试点运营大盘的核心看板指标。
    /// 包含在册被试数、今日完成训练人数、训练依从度指标（如七天留存率、Session完成率、一训完成率）、
    /// 平均训练时长、训练中断率、测评完成率及免责学术说明。
    /// </summary>
    /// <returns>匿名统计指标大包</returns>
    [HttpGet("dashboard"), DisplayName("心忆轻训运营看板")]
    public async Task<object> Dashboard()
    {
        var today = DateTime.Today;
        var weekStart = today.AddDays(-7);
        
        // 统计系统注册激活的全部被试规模
        var totalParticipants = await _participantRep.AsQueryable().CountAsync();
        
        // 统计今日进行过训练的去重受试者人次
        var todayTrainingUsers = await _sessionRep.AsQueryable().Where(u => u.StartTime >= today).Select(u => u.ParticipantId).Distinct().CountAsync();
        
        // 统计至少完成过一次训练会话的被试总数，以分析首次转化率
        var firstTrainingUsers = await _sessionRep.AsQueryable().GroupBy(u => u.ParticipantId).Select(u => u.ParticipantId).CountAsync();
        
        // 统计已经完成(Finished)的 Session 数量与全部开启过的 Session 的比例，反映依从完整率
        var finishedSessions = await _sessionRep.AsQueryable().Where(u => u.Status == XySessionStatusEnum.Finished).CountAsync();
        var allSessions = await _sessionRep.AsQueryable().CountAsync();
        var interruptedSessions = await _sessionRep.AsQueryable().Where(u => u.Status == XySessionStatusEnum.Interrupted).CountAsync();
        
        // 提取近7天内有活跃训练记录的被试，用于计算7日留存活跃率
        var weekRetentionUsers = await _sessionRep.AsQueryable().Where(u => u.StartTime >= weekStart).Select(u => u.ParticipantId).Distinct().CountAsync();
        
        var scaleResponses = await _scaleResponseRep.AsQueryable().CountAsync();
        var totalPoints = await _pointLedgerRep.AsQueryable().SumAsync(u => u.Points);

        // 平均训练时长（分钟）：仅统计已完成且有结束时间的 Session
        var avgDurationMinutes = await _sessionRep.AsQueryable()
            .Where(u => u.Status == XySessionStatusEnum.Finished && u.EndTime != null)
            .AvgAsync(u => SqlFunc.DateDiff(DateType.Minute, u.StartTime, u.EndTime.Value));

        // 测评完成率：至少提交过一次测评的被试 / 总被试
        var scaleSubmittedParticipants = await _scaleResponseRep.AsQueryable().Select(u => u.ParticipantId).Distinct().CountAsync();

        return new
        {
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
    public Task<SqlSugarPagedList<XyBadge>> BadgePage(XyPageInput input)
    {
        return _badgeRep.AsQueryable()
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword), u => u.Name.Contains(input.Keyword))
            .OrderByDescending(u => u.CreateTime)
            .ToPagedListAsync(input.Page, input.PageSize);
    }

    /// <summary>
    /// 保存或修改系统勋章定义（如：七日连续挑战勋章、积分大户勋章）。
    /// </summary>
    /// <param name="input">勋章实体对象</param>
    /// <returns>保存成功的勋章Id</returns>
    [HttpPost("badge"), DisplayName("心忆轻训保存勋章")]
    public async Task<long> SaveBadge(XyBadge input)
    {
        if (string.IsNullOrWhiteSpace(input.Name)) throw Oops.Oh("勋章名称不能为空");
        if (input.Id > 0)
        {
            await _badgeRep.AsUpdateable(input).IgnoreColumns(true).ExecuteCommandAsync();
            return input.Id;
        }

        var newEntity = await _badgeRep.AsInsertable(input).ExecuteReturnEntityAsync();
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
        var badgeCount = await _badgeRep.AsQueryable().CountAsync();
        var earnedBadgeCount = await _userBadgeRep.AsQueryable().CountAsync();
        var totalPoints = await _pointLedgerRep.AsQueryable().SumAsync(u => u.Points);
        return new { badgeCount, earnedBadgeCount, totalPoints };
    }
}

/// <summary>
/// 心忆轻训合规端服务。
/// 面向学术伦理审查委员会、数据保护官(DPO)以及科研 PI，提供受试者个人数据主权生命周期请求（数据导出与撤销删除）审批、
/// 科研原始数据临时解封下载审批、下载历史操作日志核对审计及知情同意签署链一致性审计等合规风控。
/// </summary>
[ApiDescriptionSettings("心忆轻训合规端", Name = "XyCompliance", Order = 105)]
[Route("api/xinyi/compliance")]
public class XyComplianceService : IDynamicApiController, ITransient
{
    /// <summary>当前操作人上下文管理器</summary>
    private readonly UserManager _userManager;
    /// <summary>权限守卫安全组件</summary>
    private readonly XyAccessGuard _accessGuard;
    /// <summary>项目定义表仓储</summary>
    private readonly SqlSugarRepository<XyProject> _projectRep;
    /// <summary>项目成员表仓储</summary>
    private readonly SqlSugarRepository<XyProjectMember> _projectMemberRep;
    /// <summary>受试被试档案表仓储</summary>
    private readonly SqlSugarRepository<XyParticipant> _participantRep;
    /// <summary>训练计划仓储，用于退出研究后停止后续训练安排</summary>
    private readonly SqlSugarRepository<XyTrainingPlan> _trainingPlanRep;
    /// <summary>用户个人数据处理申请表仓储</summary>
    private readonly SqlSugarRepository<XyDataRequest> _dataRequestRep;
    /// <summary>科研数据导出申请任务表仓储</summary>
    private readonly SqlSugarRepository<XyExportJob> _exportRep;
    /// <summary>已批准的科研下载操作流水日志仓储</summary>
    private readonly SqlSugarRepository<XyExportDownloadLog> _downloadLogRep;
    /// <summary>全站心忆审计事件记录仓储</summary>
    private readonly SqlSugarRepository<XyAuditEvent> _auditRep;
    /// <summary>受试者签署的知情同意流水记录表仓储</summary>
    private readonly SqlSugarRepository<XyConsentRecord> _consentRecordRep;
    /// <summary>家长知情授权流水记录仓储</summary>
    private readonly SqlSugarRepository<XyGuardianConsent> _guardianConsentRep;
    /// <summary>危机自动识别触发的风险预警记录仓储</summary>
    private readonly SqlSugarRepository<XyRiskAlert> _riskAlertRep;
    /// <summary>数据锁库登记表仓储</summary>
    private readonly SqlSugarRepository<XyDataLock> _dataLockRep;

    /// <summary>
    /// 构造函数，装配各项合规与安全审计所需的仓储组件
    /// </summary>
    public XyComplianceService(
        UserManager userManager,
        XyAccessGuard accessGuard,
        SqlSugarRepository<XyProject> projectRep,
        SqlSugarRepository<XyProjectMember> projectMemberRep,
        SqlSugarRepository<XyParticipant> participantRep,
        SqlSugarRepository<XyTrainingPlan> trainingPlanRep,
        SqlSugarRepository<XyDataRequest> dataRequestRep,
        SqlSugarRepository<XyExportJob> exportRep,
        SqlSugarRepository<XyExportDownloadLog> downloadLogRep,
        SqlSugarRepository<XyAuditEvent> auditRep,
        SqlSugarRepository<XyConsentRecord> consentRecordRep,
        SqlSugarRepository<XyGuardianConsent> guardianConsentRep,
        SqlSugarRepository<XyRiskAlert> riskAlertRep,
        SqlSugarRepository<XyDataLock> dataLockRep)
    {
        _userManager = userManager;
        _accessGuard = accessGuard;
        _projectRep = projectRep;
        _projectMemberRep = projectMemberRep;
        _participantRep = participantRep;
        _trainingPlanRep = trainingPlanRep;
        _dataRequestRep = dataRequestRep;
        _exportRep = exportRep;
        _downloadLogRep = downloadLogRep;
        _auditRep = auditRep;
        _consentRecordRep = consentRecordRep;
        _guardianConsentRep = guardianConsentRep;
        _riskAlertRep = riskAlertRep;
        _dataLockRep = dataLockRep;
    }

    /// <summary>
    /// 分页拉取受试者提交的个人数据处理申请（通常为提取备份或销毁删除数据）。
    /// 数据安全设计：由于是合规流程阅览，所涉被试人员的 ParticipantNo 必须通过 XyDataMasker.MaskCode 进行遮蔽，防未经授权的身份关联泄露。
    /// </summary>
    /// <param name="input">分页与搜索关键字入参</param>
    /// <returns>合规数据申请的分页包装实体</returns>
    [HttpPost("data-request/page"), DisplayName("心忆轻训数据申请分页")]
    public async Task<SqlSugarPagedList<XyComplianceDataRequestOutput>> DataRequestPage(XyPageInput input)
    {
        await _accessGuard.RequireComplianceAccess();
        var projectIds = await GetComplianceProjectIds();
        
        var page = await _dataRequestRep.AsQueryable()
            .LeftJoin<XyParticipant>((u, p) => u.ParticipantId == p.Id)
            .WhereIF(projectIds != null, (u, p) => projectIds.Contains(p.ProjectId))
            .WhereIF(input.ParticipantId.HasValue, (u, p) => u.ParticipantId == input.ParticipantId)
            .OrderByDescending((u, p) => u.CreateTime)
            .Select((u, p) => new XyComplianceDataRequestOutput
            {
                Id = u.Id,
                ParticipantId = u.ParticipantId,
                ParticipantNo = p.ParticipantNo,
                RequestType = u.RequestType,
                Reason = u.Reason,
                Status = u.Status,
                CreateTime = u.CreateTime
            })
            .ToPagedListAsync(input.Page, input.PageSize);
            
        // 对输出的受试者编号强制脱敏
        foreach (var item in page.Items) item.ParticipantNo = XyDataMasker.MaskCode(item.ParticipantNo);
        
        await WriteAudit("ComplianceDataRequestRead", input.ParticipantId, null, $"合规数据申请分页读取：Page={input.Page}, PageSize={input.PageSize}");
        return page;
    }

    /// <summary>
    /// 审批受试者提交的个人数据主权处理申请（批准或拒绝）。
    /// 强制约束：审核的 remark（审批意见）为必填项，以符合审计合规溯源要求。
    /// </summary>
    /// <param name="input">审批意见及批准/拒绝标识对象</param>
    [HttpPost("data-request/approve"), DisplayName("心忆轻训数据申请审批")]
    public async Task ApproveDataRequest(XyApproveInput input)
    {
        await _accessGuard.RequireComplianceAccess();
        if (string.IsNullOrWhiteSpace(input.Remark)) throw Oops.Oh("审批意见不能为空");
        
        var entity = await _dataRequestRep.GetByIdAsync(input.Id) ?? throw Oops.Oh("数据申请不存在");
        var participant = await EnsureComplianceParticipantAccess(entity.ParticipantId);
        
        // 审批通过后进入类型化业务动作；拒绝则直接归档为 Rejected。
        entity.Status = input.Approved ? XyReviewStatusEnum.Processing : XyReviewStatusEnum.Rejected;
        await _dataRequestRep.AsUpdateable(entity).UpdateColumns(u => u.Status).ExecuteCommandAsync();

        if (input.Approved)
            await ExecuteApprovedDataRequest(entity, participant, input.Remark);
        
        await WriteAudit("DataRequestApprove", entity.ParticipantId, participant.ProjectId, $"数据申请{(input.Approved ? "通过" : "拒绝")}：{input.Remark}");
    }

    /// <summary>
    /// 分页拉取科研数据导出申请记录列表。
    /// </summary>
    /// <param name="input">分页及项目主键限制</param>
    /// <returns>数据导出申请的分页列表</returns>
    [HttpPost("export/page"), DisplayName("心忆轻训导出申请分页")]
    public async Task<SqlSugarPagedList<XyComplianceExportJobOutput>> ExportPage(XyPageInput input)
    {
        await _accessGuard.RequireComplianceAccess();
        var projectIds = await GetComplianceProjectIds();
        
        var page = await _exportRep.AsQueryable()
            .WhereIF(projectIds != null, u => projectIds.Contains(u.ProjectId))
            .WhereIF(input.ProjectId.HasValue, u => u.ProjectId == input.ProjectId)
            .OrderByDescending(u => u.CreateTime)
            .Select(u => new XyComplianceExportJobOutput
            {
                Id = u.Id,
                ProjectId = u.ProjectId,
                DatasetType = u.DatasetType,
                ApplyReason = u.ApplyReason,
                Status = u.Status,
                ExpireTime = u.ExpireTime,
                FileUrl = u.FileUrl,
                CreateTime = u.CreateTime
            })
            .ToPagedListAsync(input.Page, input.PageSize);
            
        await WriteAudit("ComplianceExportRead", null, input.ProjectId, $"合规导出申请分页读取：Page={input.Page}, PageSize={input.PageSize}");
        return page;
    }

    /// <summary>
    /// 审批科研数据包异步导出的审核申请（批准或拒绝）。
    /// 数据安全策略：如果审批通过，导出链接的有效期（ExpireTime）将被强制更新并延期 7 天，过期后链接销毁失效以保全数据包安全。
    /// </summary>
    /// <param name="input">包含导出Job主键与审批决策的参数包</param>
    [HttpPost("export/approve"), DisplayName("心忆轻训导出审批")]
    public async Task ApproveExport(XyApproveInput input)
    {
        await _accessGuard.RequireComplianceAccess();
        if (string.IsNullOrWhiteSpace(input.Remark)) throw Oops.Oh("审批意见不能为空");
        
        var entity = await _exportRep.GetByIdAsync(input.Id) ?? throw Oops.Oh("导出申请不存在");
        await EnsureComplianceProjectAccess(entity.ProjectId);
        
        entity.Status = input.Approved ? XyReviewStatusEnum.Processing : XyReviewStatusEnum.Rejected;
        entity.ExpireTime = input.Approved ? DateTime.Now.AddDays(7) : entity.ExpireTime; // 审批通过的，设定7天有效期
        
        await _exportRep.AsUpdateable(entity).UpdateColumns(u => new { u.Status, u.ExpireTime }).ExecuteCommandAsync();
        await WriteAudit("ExportApprove", null, entity.ProjectId, $"导出申请{(input.Approved ? "通过" : "拒绝")}：{input.Remark}");
    }

    /// <summary>
    /// 记录一次实际下载动作。导出文件生成与鉴权由后续队列/文件服务承接，此处先确保下载行为可追溯。
    /// </summary>
    [HttpPost("download-log"), DisplayName("心忆轻训记录导出下载")]
    public async Task LogExportDownload(XyLogDownloadInput input)
    {
        await _accessGuard.RequireComplianceAccess();
        var exportJob = await _exportRep.GetByIdAsync(input.ExportJobId) ?? throw Oops.Oh("导出任务不存在");
        await EnsureComplianceProjectAccess(exportJob.ProjectId);
        if (exportJob.Status != XyReviewStatusEnum.Completed || string.IsNullOrWhiteSpace(exportJob.FileUrl))
            throw Oops.Oh("导出任务尚未生成完成，不能记录下载");
        if (exportJob.ExpireTime.HasValue && exportJob.ExpireTime.Value < DateTime.Now)
            throw Oops.Oh("导出文件已过期，请重新申请");

        await _downloadLogRep.InsertAsync(new XyExportDownloadLog
        {
            ExportJobId = input.ExportJobId,
            DownloadUserId = _userManager.UserId,
            DownloadTime = DateTime.Now,
            IpAddress = string.Empty
        });
        await WriteAudit("ExportDownload", null, exportJob.ProjectId, $"记录导出下载：ExportJobId={input.ExportJobId}");
    }

    /// <summary>
    /// 分页拉取已批准的数据下载历史的审计流水日志。
    /// 隐私合规保护：由于 IP 地址属于敏感资产，将自动通过 XyDataMasker.MaskIp 进行 C 类段网络遮蔽（如 192.168.1.1 遮蔽为 192.168.*.*），以防黑客定向分析。
    /// </summary>
    /// <param name="input">分页与项目筛选参数</param>
    /// <returns>下载操作日志的分页列表</returns>
    [HttpPost("download-log/page"), DisplayName("心忆轻训下载日志分页")]
    public async Task<SqlSugarPagedList<XyComplianceDownloadLogOutput>> DownloadLogPage(XyPageInput input)
    {
        await _accessGuard.RequireComplianceAccess();
        var projectIds = await GetComplianceProjectIds();
        
        var page = await _downloadLogRep.AsQueryable()
            .LeftJoin<XyExportJob>((u, e) => u.ExportJobId == e.Id)
            .WhereIF(projectIds != null, (u, e) => projectIds.Contains(e.ProjectId))
            .WhereIF(input.ProjectId.HasValue, (u, e) => e.ProjectId == input.ProjectId)
            .OrderByDescending((u, e) => u.DownloadTime)
            .Select((u, e) => new XyComplianceDownloadLogOutput
            {
                Id = u.Id,
                ExportJobId = u.ExportJobId,
                DownloadUserId = u.DownloadUserId,
                DownloadTime = u.DownloadTime,
                IpAddress = u.IpAddress
            })
            .ToPagedListAsync(input.Page, input.PageSize);
            
        // 将日志中的网络请求 IP 敏感信息脱敏
        foreach (var item in page.Items) item.IpAddress = XyDataMasker.MaskIp(item.IpAddress);
        
        await WriteAudit("ComplianceDownloadLogRead", null, input.ProjectId, $"下载日志分页读取：Page={input.Page}, PageSize={input.PageSize}");
        return page;
    }

    /// <summary>
    /// 分页读取心忆轻训整个系统的安全审计日志大盘（合规审查功能）。
    /// 用户日志内的敏感参数载荷（PayloadJson）将在此被截短（XyDataMasker.JsonSummary）以防在列表中溢出或过度泄密。
    /// </summary>
    /// <param name="input">分页查询对象</param>
    /// <returns>全站系统与业务审计日志的分页信息</returns>
    [HttpPost("audit/page"), DisplayName("心忆轻训操作审计分页")]
    public async Task<SqlSugarPagedList<XyComplianceAuditEventOutput>> AuditPage(XyPageInput input)
    {
        await _accessGuard.RequireComplianceAccess();
        var projectIds = await GetComplianceProjectIds();
        
        var page = await _auditRep.AsQueryable()
            .WhereIF(projectIds != null, u => u.ProjectId.HasValue && projectIds.Contains(u.ProjectId.Value))
            .WhereIF(input.ProjectId.HasValue, u => u.ProjectId == input.ProjectId)
            .WhereIF(input.ParticipantId.HasValue, u => u.ParticipantId == input.ParticipantId)
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword), u => u.Action.Contains(input.Keyword) || u.Summary.Contains(input.Keyword))
            .OrderByDescending(u => u.EventTime)
            .Select(u => new XyComplianceAuditEventOutput
            {
                Id = u.Id,
                UserId = u.UserId,
                ParticipantId = u.ParticipantId,
                ProjectId = u.ProjectId,
                Action = u.Action,
                Summary = u.Summary,
                PayloadSummary = u.PayloadJson,
                EventTime = u.EventTime
            })
            .ToPagedListAsync(input.Page, input.PageSize);
            
        // 截断荷载显示
        foreach (var item in page.Items) item.PayloadSummary = XyDataMasker.JsonSummary(item.PayloadSummary);
        
        await WriteAudit("ComplianceAuditRead", input.ParticipantId, input.ProjectId, $"操作审计分页读取：Page={input.Page}, PageSize={input.PageSize}");
        return page;
    }

    /// <summary>
    /// 分页读取受试学生的在线知情同意签署链凭证。
    /// 隐私脱敏：不仅受试编号 ParticipantNo 需要模糊化，连用于保障签署完整性的 SignatureHash 哈希指纹也进行星号脱敏以杜绝指纹反向推理。
    /// </summary>
    /// <param name="input">分页与受试ID参数</param>
    /// <returns>签署凭证的分页包装实体</returns>
    [HttpPost("consent/page"), DisplayName("心忆轻训知情同意记录分页")]
    public async Task<SqlSugarPagedList<XyComplianceConsentRecordOutput>> ConsentPage(XyPageInput input)
    {
        await _accessGuard.RequireComplianceAccess();
        var projectIds = await GetComplianceProjectIds();
        
        var page = await _consentRecordRep.AsQueryable()
            .LeftJoin<XyParticipant>((u, p) => u.ParticipantId == p.Id)
            .WhereIF(projectIds != null, (u, p) => projectIds.Contains(p.ProjectId))
            .WhereIF(input.ParticipantId.HasValue, (u, p) => u.ParticipantId == input.ParticipantId)
            .OrderByDescending((u, p) => u.SignedTime)
            .Select((u, p) => new XyComplianceConsentRecordOutput
            {
                Id = u.Id,
                ParticipantId = u.ParticipantId,
                ParticipantNo = p.ParticipantNo,
                TemplateId = u.TemplateId,
                TemplateVersion = u.TemplateVersion,
                Status = u.Status,
                SignedTime = u.SignedTime,
                SignatureHash = u.SignatureHash
            })
            .ToPagedListAsync(input.Page, input.PageSize);
            
        foreach (var item in page.Items)
        {
            item.ParticipantNo = XyDataMasker.MaskCode(item.ParticipantNo);
            item.SignatureHash = XyDataMasker.MaskCode(item.SignatureHash); // 签署指纹哈希脱敏
        }
        
        await WriteAudit("ComplianceConsentRead", input.ParticipantId, null, $"知情同意记录分页读取：Page={input.Page}, PageSize={input.PageSize}");
        return page;
    }

    /// <summary>
    /// 分页拉取监护人/家长签署的未成年人授权知情书。
    /// 隐私脱敏：家长姓名（GuardianName）进行中文字符星号掩码（如“张三丰”脱敏为“张*丰”），被试编号也同样遮蔽。
    /// </summary>
    /// <param name="input">分页对象</param>
    /// <returns>家长授权的分页数据</returns>
    [HttpPost("guardian-consent/page"), DisplayName("心忆轻训家长授权分页")]
    public async Task<SqlSugarPagedList<XyComplianceGuardianConsentOutput>> GuardianConsentPage(XyPageInput input)
    {
        await _accessGuard.RequireComplianceAccess();
        var projectIds = await GetComplianceProjectIds();
        
        var page = await _guardianConsentRep.AsQueryable()
            .LeftJoin<XyParticipant>((u, p) => u.ParticipantId == p.Id)
            .WhereIF(projectIds != null, (u, p) => projectIds.Contains(p.ProjectId))
            .WhereIF(input.ParticipantId.HasValue, (u, p) => u.ParticipantId == input.ParticipantId)
            .OrderByDescending((u, p) => u.CreateTime)
            .Select((u, p) => new XyComplianceGuardianConsentOutput
            {
                Id = u.Id,
                ParticipantId = u.ParticipantId,
                ParticipantNo = p.ParticipantNo,
                GuardianName = u.GuardianName,
                FileId = u.FileId,
                Status = u.Status,
                CreateTime = u.CreateTime
            })
            .ToPagedListAsync(input.Page, input.PageSize);
            
        foreach (var item in page.Items)
        {
            item.ParticipantNo = XyDataMasker.MaskCode(item.ParticipantNo);
            item.GuardianName = XyDataMasker.MaskName(item.GuardianName); // 监护人姓名模糊化
        }
        
        await WriteAudit("ComplianceGuardianConsentRead", input.ParticipantId, null, $"家长授权记录分页读取：Page={input.Page}, PageSize={input.PageSize}");
        return page;
    }

    /// <summary>
    /// 获取危机风险处理与解除的完整审计痕迹链（即老师如何沟通、是否转介的全部历史随访审计卡片）。
    /// </summary>
    /// <param name="input">分页与受试ID参数</param>
    /// <returns>随访记录分页列表</returns>
    [HttpPost("risk-audit/page"), DisplayName("心忆轻训风险处理审计分页")]
    public async Task<SqlSugarPagedList<XyComplianceRiskAuditOutput>> RiskAuditPage(XyPageInput input)
    {
        await _accessGuard.RequireComplianceAccess();
        var projectIds = await GetComplianceProjectIds();
        
        var page = await _riskAlertRep.AsQueryable()
            .LeftJoin<XyParticipant>((u, p) => u.ParticipantId == p.Id)
            .WhereIF(projectIds != null, (u, p) => projectIds.Contains(p.ProjectId))
            .WhereIF(input.ParticipantId.HasValue, (u, p) => u.ParticipantId == input.ParticipantId)
            .OrderByDescending((u, p) => u.TriggerTime)
            .Select((u, p) => new XyComplianceRiskAuditOutput
            {
                Id = u.Id,
                ParticipantId = u.ParticipantId,
                ParticipantNo = p.ParticipantNo,
                RiskLevel = u.RiskLevel,
                TriggerReason = u.TriggerReason,
                Status = u.Status,
                TriggerTime = u.TriggerTime,
                ProcessedTime = u.ProcessedTime
            })
            .ToPagedListAsync(input.Page, input.PageSize);
            
        foreach (var item in page.Items) item.ParticipantNo = XyDataMasker.MaskCode(item.ParticipantNo);
        
        await WriteAudit("ComplianceRiskAuditRead", input.ParticipantId, null, $"风险审计分页读取：Page={input.Page}, PageSize={input.PageSize}");
        return page;
    }

    /// <summary>
    /// 获取项目执行一键“数据锁库”的历史审计版本记录，便于核验科研数据库锁封的时点凭证。
    /// </summary>
    /// <param name="input">分页及项目主键</param>
    /// <returns>数据锁定日志分页</returns>
    [HttpPost("data-lock/page"), DisplayName("心忆轻训数据锁库审计分页")]
    public async Task<SqlSugarPagedList<XyComplianceDataLockOutput>> DataLockPage(XyPageInput input)
    {
        await _accessGuard.RequireComplianceAccess();
        var projectIds = await GetComplianceProjectIds();
        
        var page = await _dataLockRep.AsQueryable()
            .WhereIF(projectIds != null, u => projectIds.Contains(u.ProjectId))
            .WhereIF(input.ProjectId.HasValue, u => u.ProjectId == input.ProjectId)
            .OrderByDescending(u => u.CreateTime)
            .Select(u => new XyComplianceDataLockOutput
            {
                Id = u.Id,
                ProjectId = u.ProjectId,
                LockVersion = u.LockVersion,
                HashSha256 = u.HashSha256,
                LockReason = u.LockReason,
                IsLocked = u.IsLocked,
                CreateTime = u.CreateTime
            })
            .ToPagedListAsync(input.Page, input.PageSize);
            
        await WriteAudit("ComplianceDataLockRead", null, input.ProjectId, $"锁库审计分页读取：Page={input.Page}, PageSize={input.PageSize}");
        return page;
    }

    /// <summary>
    /// 合规审批通过后的类型化业务动作。当前先完成状态和审计闭环，异步导出/删除执行器后续可接入这里。
    /// </summary>
    private async Task ExecuteApprovedDataRequest(XyDataRequest request, XyParticipant participant, string remark)
    {
        switch (request.RequestType)
        {
            case XyDataRequestTypeEnum.Export:
                await WriteAudit("DataRequestExportQueued", participant.Id, participant.ProjectId,
                    $"个人数据导出申请进入生成队列占位：RequestId={request.Id}, Remark={remark}");
                break;

            case XyDataRequestTypeEnum.Delete:
                participant.Status = XyParticipantStatusEnum.Frozen;
                await _participantRep.AsUpdateable(participant).UpdateColumns(u => u.Status).ExecuteCommandAsync();
                await WriteAudit("DataRequestDeleteMarked", participant.Id, participant.ProjectId,
                    $"个人数据删除申请已标记待执行：RequestId={request.Id}, Remark={remark}");
                break;

            case XyDataRequestTypeEnum.Withdraw:
                participant.Status = XyParticipantStatusEnum.Withdrawn;
                participant.ConsentStatus = XyConsentStatusEnum.Withdrawn;
                await _participantRep.AsUpdateable(participant).UpdateColumns(u => new { u.Status, u.ConsentStatus }).ExecuteCommandAsync();
                await _trainingPlanRep.AsUpdateable()
                    .SetColumns(u => u.IsEnabled == false)
                    .Where(u => u.ParticipantId == participant.Id)
                    .ExecuteCommandAsync();
                await WriteAudit("DataRequestWithdrawEffective", participant.Id, participant.ProjectId,
                    $"退出研究申请已生效并停用个人训练计划：RequestId={request.Id}, Remark={remark}");
                break;

            default:
                throw Oops.Oh("不支持的数据申请类型");
        }
    }

    /// <summary>
    /// 获取当前合规审核人员（主要指 PI、学校级审核人）所管辖授信的项目范围Id集合。
    /// </summary>
    /// <returns>项目Id列表，超级系统管理员返回 null</returns>
    private async Task<List<long>?> GetComplianceProjectIds()
    {
        if (await _accessGuard.HasAnyRole("xinyi_system_admin")) return null;

        var piProjectIds = await _projectRep.AsQueryable()
            .Where(u => u.PiUserId == _userManager.UserId)
            .Select(u => u.Id)
            .ToListAsync();
            
        var memberProjectIds = await _projectMemberRep.AsQueryable()
            .Where(u => u.UserId == _userManager.UserId && u.RoleCode == "xinyi_pi")
            .Select(u => u.ProjectId)
            .ToListAsync();
            
        return piProjectIds.Concat(memberProjectIds).Distinct().ToList();
    }

    /// <summary>
    /// 校验当前合规人员是否对操作项目具有合规审计查看权。
    /// </summary>
    private async Task EnsureComplianceProjectAccess(long projectId)
    {
        var projectIds = await GetComplianceProjectIds();
        if (projectIds != null && !projectIds.Contains(projectId)) throw Oops.Oh("无该项目合规数据访问权限");
    }

    /// <summary>
    /// 校验当前合规人员是否对操作被试受试者的数据具有合规审计查看权。
    /// </summary>
    private async Task<XyParticipant> EnsureComplianceParticipantAccess(long participantId)
    {
        var participant = await _participantRep.GetByIdAsync(participantId) ?? throw Oops.Oh("被试不存在");
        await EnsureComplianceProjectAccess(participant.ProjectId);
        return participant;
    }

    /// <summary>
    /// 写入合规端特有的审计日志条目。
    /// </summary>
    private Task WriteAudit(string action, long? participantId, long? projectId, string summary)
    {
        return _auditRep.InsertAsync(new XyAuditEvent
        {
            UserId = _userManager.UserId,
            ParticipantId = participantId,
            ProjectId = projectId,
            Action = action,
            Summary = summary,
            EventTime = DateTime.Now
        });
    }
}

/// <summary>
/// 心忆轻训脱敏保护器静态工具类。
/// 提供对被试编号、指纹Hash哈希、中文姓名和操作源IP地址的脱敏处理算法，保障患者与试验隐私。
/// </summary>
internal static class XyDataMasker
{
    /// <summary>
    /// 对唯一被试编号或哈希指纹凭证进行星号脱敏（通常保留头2位与尾4位，中间替换为6个星号）。
    /// </summary>
    /// <param name="value">需要模糊的原始字符串</param>
    /// <returns>脱敏掩码化后的文本</returns>
    public static string MaskCode(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return value;
        var text = value.Trim();
        if (text.Length <= 4) return "****";
        var headLength = Math.Min(2, text.Length);
        var tailLength = Math.Min(4, text.Length - headLength);
        return $"{text[..headLength]}******{text[^tailLength..]}";
    }

    /// <summary>
    /// 对自然人真实姓名或监护人姓名进行遮蔽（如“李小明”变为“李*明”；双字姓名“张三”变为“张*”）。
    /// </summary>
    /// <param name="value">原始中文姓名</param>
    /// <returns>脱敏遮蔽后的中文昵称</returns>
    public static string MaskName(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return value;
        var text = value.Trim();
        if (text.Length == 1) return "*";
        if (text.Length == 2) return $"{text[0]}*";
        return $"{text[0]}{new string('*', text.Length - 2)}{text[^1]}";
    }

    /// <summary>
    /// 对网络 IPv4 物理地址进行 C 类网段级脱敏（例如将 192.168.1.120 变为 192.168.*.*）。
    /// </summary>
    /// <param name="value">原始 IPv4 字符串</param>
    /// <returns>段级遮挡后的 IP 文本</returns>
    public static string MaskIp(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return value;
        var parts = value.Split('.');
        if (parts.Length == 4) return $"{parts[0]}.{parts[1]}.*.*";
        return "****";
    }

    /// <summary>
    /// 截取冗长数据载荷快照的摘要描述，防止在报表或列表字段中展示过多内部 JSON 数据。
    /// </summary>
    /// <param name="value">原始复杂 JSON 或长文本</param>
    /// <returns>限宽 64 个字符加省略号的摘要</returns>
    public static string JsonSummary(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return value;
        var text = value.Trim();
        return text.Length <= 64 ? text : $"{text[..64]}...";
    }
}

/// <summary>
/// 心忆轻训接口访问控制安全守卫类（实现 RBAC + ABAC 双重权限防护体系）。
/// 包含对特权管理员、教师端、科研端、科研项目负责人、合规风控官等角色的网关守卫与数据库范围越权拦截。
/// </summary>
public class XyAccessGuard : ITransient
{
    /// <summary>系统受试者学生角色的固定系统主键 Id</summary>
    public const long StudentRoleId = 1320101000101;

    /// <summary>特权管理员角色标识集</summary>
    private static readonly string[] AdminRoleCodes = { "xinyi_school_admin", "xinyi_system_admin" };
    
    /// <summary>教师干预人员角色标识集</summary>
    private static readonly string[] TeacherRoleCodes = { "xinyi_teacher", "xinyi_class_advisor", "xinyi_psychological_commissioner", "xinyi_school_admin", "xinyi_system_admin" };
    
    /// <summary>科研协作与分析角色标识集</summary>
    private static readonly string[] ResearchRoleCodes = { "xinyi_project_owner", "xinyi_pi", "xinyi_data_analyst", "xinyi_demo_viewer", "xinyi_system_admin" };
    
    /// <summary>科研项目负责人与PI管理角色集</summary>
    private static readonly string[] ResearchManagerRoleCodes = { "xinyi_project_owner", "xinyi_pi", "xinyi_system_admin" };
    
    /// <summary>合规端风控审查角色集</summary>
    private static readonly string[] ComplianceRoleCodes = { "xinyi_pi", "xinyi_system_admin" };

    /// <summary>系统内置当前用户会话上下文</summary>
    private readonly UserManager _userManager;
    /// <summary>系统角色分配关系实体仓储</summary>
    private readonly SqlSugarRepository<SysUserRole> _userRoleRep;

    /// <summary>当前操作者账户主键Id</summary>
    public long UserId => _userManager.UserId;

    /// <summary>
    /// 守卫初始化依赖注入
    /// </summary>
    public XyAccessGuard(UserManager userManager, SqlSugarRepository<SysUserRole> userRoleRep)
    {
        _userManager = userManager;
        _userRoleRep = userRoleRep;
    }

    /// <summary>
    /// 网关守卫：限制仅管理员可访问
    /// </summary>
    public Task RequireAdminAccess()
    {
        return RequireAnyRole(AdminRoleCodes);
    }

    /// <summary>
    /// 网关守卫：限制仅具有教师及班主任干预访问权的人员可访问
    /// </summary>
    public Task RequireTeacherAccess()
    {
        return RequireAnyRole(TeacherRoleCodes);
    }

    /// <summary>
    /// 网关守卫：限制仅具有研究员、分析师、或项目负责人可访问
    /// </summary>
    public Task RequireResearchAccess()
    {
        return RequireAnyRole(ResearchRoleCodes);
    }

    /// <summary>
    /// 网关守卫：限制仅有权对 RCT 状态或规则开展编辑的项目主管/PI角色可访问
    /// </summary>
    public Task RequireResearchManagerAccess()
    {
        return RequireAnyRole(ResearchManagerRoleCodes);
    }

    /// <summary>
    /// 网关守卫：限制仅合规及学术伦理审查专员可访问
    /// </summary>
    public Task RequireComplianceAccess()
    {
        return RequireAnyRole(ComplianceRoleCodes);
    }

    /// <summary>
    /// 安全底层：校验当前登录用户是否匹配所传角色编码中的任意一个。
    /// 内置特权豁免：超级管理员（UserManager.SuperAdmin = true）将被自动放行。
    /// </summary>
    /// <param name="roleCodes">期待拥有的一个或多个系统配置角色编码</param>
    /// <returns>True 校验通过；False 权限不足</returns>
    public async Task<bool> HasAnyRole(params string[] roleCodes)
    {
        if (_userManager.SuperAdmin) return true;
        
        // 联查系统角色关联表，匹配该用户拥有的 Role.Code 状态
        return await _userRoleRep.AsQueryable()
            .InnerJoin<SysRole>((userRole, role) => userRole.RoleId == role.Id)
            .Where((userRole, role) => userRole.UserId == _userManager.UserId && roleCodes.Contains(role.Code))
            .AnyAsync();
    }

    /// <summary>
    /// 基础拦截核心逻辑，校验失败抛出 oops 并阻断 HTTP 请求。
    /// </summary>
    private async Task RequireAnyRole(string[] roleCodes)
    {
        if (!await HasAnyRole(roleCodes)) throw Oops.Oh("无心忆轻训接口访问权限");
    }
}
#endif
