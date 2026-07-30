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

    public async Task<XyAccountFormInitOutput> GetFormInit()
    {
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

        return new()
        {
            Projects = projects,
            Schools = schools,
            Classes = classes,
            SystemReadiness = await _readiness.Check()
        };
    }

    public async Task<SqlSugarPagedList<XyStudentAccountCandidateOutput>> CandidatePage(XyPageInput input)
    {
        var studentRoleId = await ResolveStudentRoleId(false);
        var tenantId = _userManager.TenantId;
        var query = _userRep.Context.Queryable<SysUser, SysUserRole>((user, userRole) =>
                new JoinQueryInfos(JoinType.Inner, user.Id == userRole.UserId))
            .Where((user, userRole) => userRole.RoleId == studentRoleId &&
                user.TenantId == tenantId && user.Status == StatusEnum.Enable)
            .Where((user, _) => !SqlFunc.Subqueryable<XyParticipant>()
                .Where(participant => participant.UserId == user.Id &&
                    participant.TenantId == tenantId && !participant.IsDelete)
                .Any())
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword),
                (user, _) => user.Account.Contains(input.Keyword) || user.RealName.Contains(input.Keyword))
            .OrderBy((user, _) => user.Account)
            .Select((user, _) => new XyStudentAccountCandidateOutput
            {
                UserId = user.Id,
                Account = user.Account,
                RealName = user.RealName
            });

        var page = await query.ToPagedListAsync(input.Page, input.PageSize);
        foreach (var item in page.Items)
            item.RealName = XyDataMasker.MaskName(item.RealName);
        return page;
    }

    public async Task<XyAccountProvisionOutput> CreateNewAccount(CreateXyStudentAccountInput input, int rowNo)
    {
        var account = input.Account?.Trim();
        var realName = input.RealName?.Trim();
        if (string.IsNullOrWhiteSpace(account)) throw Oops.Oh("账号不能为空");
        if (string.IsNullOrWhiteSpace(realName)) throw Oops.Oh("姓名不能为空");
        if (await _userRep.IsAnyAsync(user => user.Account == account && user.TenantId == _userManager.TenantId))
            throw Oops.Oh("账号已存在");

        var scope = await ResolveScope(input.ProjectId, input.SchoolId, input.ClassId, input.ParticipantNo);
        EnsureAllowed(scope.Decision);
        var studentRoleId = await ResolveStudentRoleId();
        var initialPassword = string.IsNullOrWhiteSpace(input.Password) ? GenerateInitialPassword() : input.Password.Trim();
        XyAccountProvisionOutput output = null;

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
            var participant = await InsertParticipant(userId, scope.ParticipantNo, input.ProjectId, input.SchoolId,
                input.ClassId, input.GradeName, input.Gender, input.AgeRange, input.IsMinor);
            await WriteAudit("AccountCreate", participant, $"创建学生账号：{account}/{participant.ParticipantNo}");
            output = ToProvisionOutput(rowNo, account, realName, userId, participant, initialPassword, "Created");
        }, _ => throw Oops.Oh("学生账号开户失败，请检查账号和领域资料后重试"));

        return output ?? throw Oops.Oh("学生账号开户未完成");
    }

    public async Task<XyLinkedAccountOutput> LinkExistingAccount(LinkXyStudentAccountInput input)
    {
        if (input.UserId <= 0) throw Oops.Oh("请选择候选账号");
        var studentRoleId = await ResolveStudentRoleId();
        var user = await _userRep.AsQueryable().FirstAsync(account => account.Id == input.UserId);
        var candidateDecision = XyStudentAccountProvisionPolicy.AssessCandidate(new(
            user != null,
            user?.Status == StatusEnum.Enable,
            user?.TenantId == _userManager.TenantId,
            user != null && await _userRoleRep.IsAnyAsync(role => role.UserId == user.Id && role.RoleId == studentRoleId),
            user != null && await _participantRep.IsAnyAsync(participant => participant.UserId == user.Id)));
        EnsureAllowed(candidateDecision);

        var scope = await ResolveScope(input.ProjectId, input.SchoolId, input.ClassId, input.ParticipantNo);
        EnsureAllowed(scope.Decision);
        XyAccountProvisionOutput accountOutput = null;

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

    private async Task<(XyProvisionDecision Decision, string ParticipantNo)> ResolveScope(
        long projectId, long schoolId, long classId, string requestedParticipantNo)
    {
        if (projectId <= 0 || schoolId <= 0 || classId <= 0)
            throw Oops.Oh("项目、学校、班级必须选择有效值");

        var project = await _projectRep.GetByIdAsync(projectId);
        var school = await _schoolRep.GetByIdAsync(schoolId);
        var clazz = await _classRep.GetByIdAsync(classId);
        var participantNo = string.IsNullOrWhiteSpace(requestedParticipantNo)
            ? GenerateParticipantNo(project?.ProjectCode)
            : requestedParticipantNo.Trim();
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
            GuardianConsentStatus = isMinor
                ? XyConsentStatusEnum.GuardianPending
                : XyConsentStatusEnum.OfflineGuardianConfirmed,
            OrgId = _userManager.OrgId,
            TenantId = _userManager.TenantId,
            Status = XyParticipantStatusEnum.PendingConsent
        }).ExecuteReturnEntityAsync();
    }

    private async Task<long> ResolveStudentRoleId(bool failWhenMissing = true)
    {
        var roleId = await _roleRep.AsQueryable()
            .Where(role => role.Code == XyResearchAccessPolicy.StudentRoleCode && role.Status == StatusEnum.Enable)
            .Select(role => role.Id)
            .FirstAsync();
        if (roleId > 0 || !failWhenMissing) return roleId;
        throw Oops.Oh("未找到启用的心忆学生角色，请先完成角色配置");
    }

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

    private static string GenerateInitialPassword()
    {
        const string alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnpqrstuvwxyz23456789";
        return RandomNumberGenerator.GetString(alphabet, 10);
    }

    private static string GenerateParticipantNo(string projectCode)
    {
        var prefix = new string((projectCode ?? "XY").Where(char.IsLetterOrDigit).Take(12).ToArray()).ToUpperInvariant();
        return $"{(string.IsNullOrWhiteSpace(prefix) ? "XY" : prefix)}-{YitIdHelper.NextId()}";
    }
}
