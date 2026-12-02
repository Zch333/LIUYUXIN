using System.Security.Cryptography;
using Admin.NET.Core.Service;
using Furion.FriendlyException;
using SqlSugar;
using Yitter.IdGenerator;

namespace Admin.NET.Application;

/// <summary>
/// 学生账号开户命令式外壳。统一承载新建账号与候选账号关联的事务和审计边界。
/// </summary>
public sealed class StudentAccountProvisioningService : ITransient
{
    private readonly UserManager _userManager;
    private readonly SysUserService _sysUserService;
    private readonly StudentAccountReadinessService _readiness;
    private readonly SqlSugarRepository<SysUser> _userRep;
    private readonly SqlSugarRepository<SysRole> _roleRep;
    private readonly SqlSugarRepository<SysUserRole> _userRoleRep;
    private readonly SqlSugarRepository<XyProject> _projectRep;
    private readonly SqlSugarRepository<XySchool> _schoolRep;
    private readonly SqlSugarRepository<XyClass> _classRep;
    private readonly SqlSugarRepository<XyParticipant> _participantRep;
    private readonly SqlSugarRepository<XyAuditEvent> _auditRep;

    public StudentAccountProvisioningService(
        UserManager userManager,
        SysUserService sysUserService,
        StudentAccountReadinessService readiness,
        SqlSugarRepository<SysUser> userRep,
        SqlSugarRepository<SysRole> roleRep,
        SqlSugarRepository<SysUserRole> userRoleRep,
        SqlSugarRepository<XyProject> projectRep,
        SqlSugarRepository<XySchool> schoolRep,
        SqlSugarRepository<XyClass> classRep,
        SqlSugarRepository<XyParticipant> participantRep,
        SqlSugarRepository<XyAuditEvent> auditRep)
    {
        _userManager = userManager;
        _sysUserService = sysUserService;
        _readiness = readiness;
        _userRep = userRep;
        _roleRep = roleRep;
        _userRoleRep = userRoleRep;
        _projectRep = projectRep;
        _schoolRep = schoolRep;
        _classRep = classRep;
        _participantRep = participantRep;
        _auditRep = auditRep;
    }

    // 开户表单初始化：回显可关联的下拉选项与平台级就绪检查，前端据此决定是否允许进入开户流程。
    public async Task<XyAccountFormInitOutput> GetFormInit()
    {
        // 仅暴露已通过或执行中的项目，未审批/已结项项目不允许关联新被试，保证被试只能挂到有效科研项目下。
        var projects = await _projectRep.AsQueryable()
            .Where(project => project.Status == XyReviewStatusEnum.Approved || project.Status == XyReviewStatusEnum.Processing)
            .OrderBy(project => project.ProjectName)
            .Select(project => new XyAccountOptionOutput
            {
                Id = project.Id,
                Name = project.ProjectName,
                Code = project.ProjectCode,
                ParentId = project.SchoolId
            })
            .ToListAsync();
        var schools = await _schoolRep.AsQueryable()
            .OrderBy(school => school.Name)
            .Select(school => new XyAccountOptionOutput
            {
                Id = school.Id,
                Name = school.Name,
                Code = school.Code
            })
            .ToListAsync();
        var classes = await _classRep.AsQueryable()
            .OrderBy(clazz => clazz.Name)
            .Select(clazz => new XyAccountOptionOutput
            {
                Id = clazz.Id,
                Name = clazz.Name,
                ParentId = clazz.SchoolId
            })
            .ToListAsync();

        // 就绪检查仅查系统级阻塞（角色/项目/模板/量表/任务），不针对具体被试，作为开户入口的全局闸门。
        return new()
        {
            Projects = projects,
            Schools = schools,
            Classes = classes,
            SystemReadiness = await _readiness.Check()
        };
    }

    // 候选账号列表：已有学生角色的存量系统账号，供后台"关联候选账号"方式复用，学生不自注册、不自助绑定。
    public async Task<SqlSugarPagedList<XyStudentAccountCandidateOutput>> CandidatePage(XyPageInput input)
    {
        // 角色可能尚未配置，此处容错返回 0（列表为空即可），不阻塞候选查询页打开。
        var studentRoleId = await ResolveStudentRoleId(false);
        var tenantId = _userManager.TenantId;
        var query = _userRep.Context.Queryable<SysUser, SysUserRole>((user, userRole) =>
                new JoinQueryInfos(JoinType.Inner, user.Id == userRole.UserId))
            .Where((user, userRole) => userRole.RoleId == studentRoleId &&
                user.TenantId == tenantId && user.Status == StatusEnum.Enable)
            // 仅列入尚无被试档案的账号：已关联过被试的账号不再作为候选，防止重复建档，守住"一个账号一个被试"的不变量。
            .Where((user, userRole) => !SqlFunc.Subqueryable<XyParticipant>()
                .Where(participant => participant.UserId == user.Id &&
                    participant.TenantId == tenantId && !participant.IsDelete)
                .Any())
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword),
                (user, userRole) => user.Account.Contains(input.Keyword) || user.RealName.Contains(input.Keyword))
            .OrderBy((user, userRole) => user.Account)
            .Select((user, userRole) => new XyStudentAccountCandidateOutput
            {
                UserId = user.Id,
                Account = user.Account,
                RealName = user.RealName
            });

        var page = await query.ToPagedListAsync(input.Page, input.PageSize);
        // 列表展示即脱敏真实姓名，避免后台低权限角色窥探学生全名。
        foreach (var item in page.Items)
            item.RealName = XyDataMasker.MaskName(item.RealName);
        return page;
    }

    // 开户主流程：新建系统账号 + 建立被试档案 + 分配学生角色，单条导入与批量导入共用此方法。
    public async Task<XyAccountProvisionOutput> CreateNewAccount(CreateXyStudentAccountInput input, int rowNo)
    {
        var account = input.Account?.Trim();
        var realName = input.RealName?.Trim();
        // 必填先行校验，Fail Fast 避免把无效行带入后续范围解析与事务。
        if (string.IsNullOrWhiteSpace(account)) throw Oops.Oh("账号不能为空");
        if (string.IsNullOrWhiteSpace(realName)) throw Oops.Oh("姓名不能为空");
        // 账号唯一性限定在当前租户内，同账号在不同租户互不冲突（多机构部署约定）。
        if (await _userRep.IsAnyAsync(user => user.Account == account && user.TenantId == _userManager.TenantId))
            throw Oops.Oh("账号已存在");

        // 项目/学校/班级层级与编号幂等校验，创建与关联两条路径共用同一套范围规则。
        var scope = await ResolveScope(input.ProjectId, input.SchoolId, input.ClassId, input.ParticipantNo);
        EnsureAllowed(scope.Decision);
        var studentRoleId = await ResolveStudentRoleId();
        // 未提供初始密码时生成随机密码回显给操作者，便于线下转交给学生首次登录。
        var initialPassword = string.IsNullOrWhiteSpace(input.Password) ? GenerateInitialPassword() : input.Password.Trim();
        XyAccountProvisionOutput output = null;

        // 建账号、建档案、写审计三步同事务：任一步失败整体回滚，保证不出现"有账号无被试"或"有被试无审计"的残缺状态。
        await _participantRep.AsTenant().UseTranAsync(async () =>
        {
            var userId = await _sysUserService.AddUser(new AddUserInput
            {
                Account = account,
                RealName = realName,
                Password = initialPassword,
                OrgId = _userManager.OrgId,
                TenantId = _userManager.TenantId,
                RoleIdList = [studentRoleId],
                ExtOrgIdList = [],
                Status = StatusEnum.Enable,
                AccountType = AccountTypeEnum.NormalUser,
                OrderNo = 100
            });
            // 新建被试档案，被试状态初始化为"等待知情同意"，登录后的同意流程从这里开始。
            var participant = await InsertParticipant(userId, scope.ParticipantNo, input.ProjectId, input.SchoolId,
                input.ClassId, input.GradeName, input.Gender, input.AgeRange, input.IsMinor);
            // 开户必须留审计痕迹，失败重试/追溯时以审计事件为唯一凭据。
            await WriteAudit("AccountCreate", participant, $"创建学生账号：{account}/{participant.ParticipantNo}");
            output = ToProvisionOutput(rowNo, account, realName, userId, participant, initialPassword, "Created");
        }, _ => throw Oops.Oh("学生账号开户失败，请检查账号和领域资料后重试"));

        return output ?? throw Oops.Oh("学生账号开户未完成");
    }

    // 关联候选账号：把已存在的学生角色账号挂到被试档案下，不新建账号、不改密码、不覆盖既有资料。
    public async Task<XyLinkedAccountOutput> LinkExistingAccount(LinkXyStudentAccountInput input)
    {
        if (input.UserId <= 0) throw Oops.Oh("请选择候选账号");
        var studentRoleId = await ResolveStudentRoleId();
        var user = await _userRep.AsQueryable().FirstAsync(account => account.Id == input.UserId);
        // 候选资格纯函数评估：账号必须存在、启用、属于当前租户、已有学生角色且尚无被试档案，防跨租户关联与重复建档。
        var candidateDecision = XyStudentAccountProvisionPolicy.AssessCandidate(new(
            user != null,
            user?.Status == StatusEnum.Enable,
            user?.TenantId == _userManager.TenantId,
            user != null && await _userRoleRep.IsAnyAsync(role => role.UserId == user.Id && role.RoleId == studentRoleId),
            user != null && await _participantRep.IsAnyAsync(participant => participant.UserId == user.Id)));
        EnsureAllowed(candidateDecision);

        // 与开户共用范围校验：层级一致 + 被试编号幂等，关联同样不允许挂到失效项目或重复编号上。
        var scope = await ResolveScope(input.ProjectId, input.SchoolId, input.ClassId, input.ParticipantNo);
        EnsureAllowed(scope.Decision);
        XyAccountProvisionOutput accountOutput = null;

        // 建档案与写审计同事务：失败整体回滚，账号本体不动，保证重试幂等（不会产生半关联状态）。
        await _participantRep.AsTenant().UseTranAsync(async () =>
        {
            var participant = await InsertParticipant(user!.Id, scope.ParticipantNo, input.ProjectId, input.SchoolId,
                input.ClassId, input.GradeName, input.Gender, input.AgeRange, input.IsMinor);
            await WriteAudit("AccountLink", participant, $"关联候选学生账号：{user.Account}/{participant.ParticipantNo}");
            accountOutput = ToProvisionOutput(0, user.Account, user.RealName, user.Id, participant, null, "Linked");
        }, _ => throw Oops.Oh("候选账号关联失败，请刷新候选列表后重试"));

        if (accountOutput == null) throw Oops.Oh("候选账号关联未完成");
        return new()
        {
            Account = accountOutput,
            Readiness = await _readiness.Check(accountOutput.ParticipantId)
        };
    }

    // 开户/关联共用的范围解析：校验项目-学校-班级层级一致、项目状态有效、被试编号幂等，必要时代为生成编号。
    private async Task<(XyProvisionDecision Decision, string ParticipantNo)> ResolveScope(
        long projectId, long schoolId, long classId, string requestedParticipantNo)
    {
        if (projectId <= 0 || schoolId <= 0 || classId <= 0)
            throw Oops.Oh("项目、学校、班级必须选择有效值");

        var project = await _projectRep.GetByIdAsync(projectId);
        var school = await _schoolRep.GetByIdAsync(schoolId);
        var clazz = await _classRep.GetByIdAsync(classId);
        // 未提供被试编号时按项目编码自动生成；显式提供的编号同样参与幂等校验。
        var participantNo = string.IsNullOrWhiteSpace(requestedParticipantNo)
            ? GenerateParticipantNo(project?.ProjectCode)
            : requestedParticipantNo.Trim();
        // 被试编号在同一项目内唯一：重复提交/批量重导时靠此拦截，实现开户幂等。
        var noAvailable = !await _participantRep.IsAnyAsync(participant =>
            participant.ProjectId == projectId && participant.ParticipantNo == participantNo);
        var decision = XyStudentAccountProvisionPolicy.AssessScope(new(
            project != null,
            project?.Status is XyReviewStatusEnum.Approved or XyReviewStatusEnum.Processing,
            school != null,
            clazz != null,
            clazz?.SchoolId == schoolId,
            project == null || !project.SchoolId.HasValue || project.SchoolId == schoolId,
            noAvailable));
        return (decision, participantNo);
    }

    // 统一被试档案创建：两条开户路径共用，保证档案初始状态与同意规则一致。
    private async Task<XyParticipant> InsertParticipant(
        long userId,
        string participantNo,
        long projectId,
        long schoolId,
        long classId,
        string gradeName,
        string gender,
        string ageRange,
        bool isMinor)
    {
        // 领域必填项在写库前拦截，防止残缺档案进入流程。
        if (string.IsNullOrWhiteSpace(gradeName)) throw Oops.Oh("年级不能为空");
        if (string.IsNullOrWhiteSpace(gender)) throw Oops.Oh("性别不能为空");
        if (string.IsNullOrWhiteSpace(ageRange)) throw Oops.Oh("年龄段不能为空");

        return await _participantRep.AsInsertable(new XyParticipant
        {
            UserId = userId,
            ParticipantNo = participantNo,
            ProjectId = projectId,
            SchoolId = schoolId,
            ClassId = classId,
            GradeName = gradeName.Trim(),
            Gender = gender.Trim(),
            AgeRange = ageRange.Trim(),
            IsMinor = isMinor,
            // 同意规则：未成年人需监护人线上确认；成年人默认线下已确认，避免阻塞其基线测评流程。
            GuardianConsentStatus = isMinor
                ? XyConsentStatusEnum.GuardianPending
                : XyConsentStatusEnum.OfflineGuardianConfirmed,
            OrgId = _userManager.OrgId,
            TenantId = _userManager.TenantId,
            // 新档案一律"等待知情同意"，首次登录后按同意模板推进，训练前不可跳过。
            Status = XyParticipantStatusEnum.PendingConsent
        }).ExecuteReturnEntityAsync();
    }

    // 解析学生角色：角色编码统一收口在准入策略纯函数中，开户/关联/候选查询共用同一权威来源。
    private async Task<long> ResolveStudentRoleId(bool failWhenMissing = true)
    {
        var roleId = await _roleRep.AsQueryable()
            .Where(role => role.Code == XyResearchAccessPolicy.StudentRoleCode && role.Status == StatusEnum.Enable)
            .Select(role => role.Id)
            .FirstAsync();
        // failWhenMissing=false 用于候选查询等可降级场景（列表显示为空），开户路径则必须失败。
        if (roleId > 0 || !failWhenMissing) return roleId;
        throw Oops.Oh("未找到启用的心忆学生角色，请先完成角色配置");
    }

    // 审计留痕：记录操作者、被试、项目与摘要，开户/关联失败重试时据此定位与补偿。
    private Task WriteAudit(string action, XyParticipant participant, string summary) =>
        _auditRep.InsertAsync(new XyAuditEvent
        {
            UserId = _userManager.UserId,
            ParticipantId = participant.Id,
            ProjectId = participant.ProjectId,
            Action = action,
            Summary = summary,
            EventTime = DateTime.Now
        });

    // 策略决策统一出口：不允许开户/关联即抛首个问题原因，Fail Fast 且不泄露内部细节。
    private static void EnsureAllowed(XyProvisionDecision decision)
    {
        if (!decision.CanProvision) throw Oops.Oh(decision.Issues[0].Message);
    }

    private static XyAccountProvisionOutput ToProvisionOutput(
        int rowNo,
        string account,
        string realName,
        long userId,
        XyParticipant participant,
        string initialPassword,
        string status) =>
        new()
        {
            RowNo = rowNo,
            Account = account,
            RealName = realName,
            UserId = userId,
            ParticipantId = participant.Id,
            ParticipantNo = participant.ParticipantNo,
            InitialPassword = initialPassword,
            Status = status
        };

    // 初始密码生成：密码学安全随机源，剔除易混淆字符（如 I/l/O/0/1），10 位便于线下抄录转交。
    private static string GenerateInitialPassword()
    {
        const string alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnpqrstuvwxyz23456789";
        return RandomNumberGenerator.GetString(alphabet, 10);
    }

    // 被试编号生成：项目编码提炼为前缀 + 雪花 ID 后缀，全局唯一且可读；项目编码缺失时以 XY 兜底。
    private static string GenerateParticipantNo(string projectCode)
    {
        var prefix = new string((projectCode ?? "XY").Where(char.IsLetterOrDigit).Take(12).ToArray()).ToUpperInvariant();
        return $"{(string.IsNullOrWhiteSpace(prefix) ? "XY" : prefix)}-{YitIdHelper.NextId()}";
    }
}
