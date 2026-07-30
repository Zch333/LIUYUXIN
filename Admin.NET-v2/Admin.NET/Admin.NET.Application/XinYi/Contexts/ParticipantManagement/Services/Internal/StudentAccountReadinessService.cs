using Admin.NET.Core.Service;
using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 学生开户运行就绪检查。配置阻塞与正常业务待办分开输出。
/// </summary>
public sealed class StudentAccountReadinessService : ITransient
{
    private readonly UserManager _userManager;
    private readonly SqlSugarRepository<SysRole> _roleRep;
    private readonly SqlSugarRepository<SysUserRole> _userRoleRep;
    private readonly SqlSugarRepository<SysUser> _userRep;
    private readonly SqlSugarRepository<XyParticipant> _participantRep;
    private readonly SqlSugarRepository<XyProject> _projectRep;
    private readonly SqlSugarRepository<XySchool> _schoolRep;
    private readonly SqlSugarRepository<XyClass> _classRep;
    private readonly SqlSugarRepository<XyConsentTemplate> _consentTemplateRep;
    private readonly SqlSugarRepository<XyScale> _scaleRep;
    private readonly SqlSugarRepository<XyScaleQuestion> _scaleQuestionRep;
    private readonly SqlSugarRepository<XyTrainingTask> _taskRep;
    private readonly SqlSugarRepository<XyTrainingPlan> _planRep;
    private readonly SqlSugarRepository<XyTrainingPlanItem> _planItemRep;
    private readonly SqlSugarRepository<XyAuditEvent> _auditRep;
    private readonly SqlSugarRepository<XyScaleResponse> _scaleResponseRep;

    public StudentAccountReadinessService(
        UserManager userManager,
        SqlSugarRepository<SysRole> roleRep,
        SqlSugarRepository<SysUserRole> userRoleRep,
        SqlSugarRepository<SysUser> userRep,
        SqlSugarRepository<XyParticipant> participantRep,
        SqlSugarRepository<XyProject> projectRep,
        SqlSugarRepository<XySchool> schoolRep,
        SqlSugarRepository<XyClass> classRep,
        SqlSugarRepository<XyConsentTemplate> consentTemplateRep,
        SqlSugarRepository<XyScale> scaleRep,
        SqlSugarRepository<XyScaleQuestion> scaleQuestionRep,
        SqlSugarRepository<XyTrainingTask> taskRep,
        SqlSugarRepository<XyTrainingPlan> planRep,
        SqlSugarRepository<XyTrainingPlanItem> planItemRep,
        SqlSugarRepository<XyAuditEvent> auditRep,
        SqlSugarRepository<XyScaleResponse> scaleResponseRep)
    {
        _userManager = userManager;
        _roleRep = roleRep;
        _userRoleRep = userRoleRep;
        _userRep = userRep;
        _participantRep = participantRep;
        _projectRep = projectRep;
        _schoolRep = schoolRep;
        _classRep = classRep;
        _consentTemplateRep = consentTemplateRep;
        _scaleRep = scaleRep;
        _scaleQuestionRep = scaleQuestionRep;
        _taskRep = taskRep;
        _planRep = planRep;
        _planItemRep = planItemRep;
        _auditRep = auditRep;
        _scaleResponseRep = scaleResponseRep;
    }

    public async Task<XyAccountReadinessOutput> Check(long? participantId = null)
    {
        var output = new XyAccountReadinessOutput { ParticipantId = participantId };
        var studentRoleId = await AppendSystemChecks(output);
        if (participantId.HasValue)
            await AppendParticipantChecks(output, participantId.Value, studentRoleId);

        output.IsReady = output.BlockingItems.Count == 0;
        return output;
    }

    private async Task<long> AppendSystemChecks(XyAccountReadinessOutput output)
    {
        var studentRole = await _roleRep.AsQueryable()
            .Where(role => role.Code == XyResearchAccessPolicy.StudentRoleCode && role.Status == StatusEnum.Enable)
            .Select(role => new { role.Id })
            .FirstAsync();
        if (studentRole == null)
            AddBlocking(output, "STUDENT_ROLE_MISSING", "未找到启用的心忆学生角色", "/system/role");

        var hasProject = await _projectRep.IsAnyAsync(project =>
            project.Status == XyReviewStatusEnum.Approved || project.Status == XyReviewStatusEnum.Processing);
        if (!hasProject)
            AddBlocking(output, "PROJECT_UNAVAILABLE", "没有已通过或执行中的研究项目", "/xinyi/research/project");

        if (!await _consentTemplateRep.IsAnyAsync(template => template.IsEnabled))
            AddBlocking(output, "CONSENT_TEMPLATE_DISABLED", "没有启用的知情同意模板", "/xinyi/admin/consent-template");

        var enabledScaleIds = await _scaleRep.AsQueryable()
            .Where(scale => scale.IsEnabled)
            .Select(scale => scale.Id)
            .ToListAsync();
        var hasUsableScale = enabledScaleIds.Count > 0 &&
            await _scaleQuestionRep.IsAnyAsync(question => enabledScaleIds.Contains(question.ScaleId));
        if (!hasUsableScale)
            AddBlocking(output, "BASELINE_SCALE_UNAVAILABLE", "没有包含题目的启用量表，无法完成 T0 基线测评", "/xinyi/admin/scale");

        if (!await _taskRep.IsAnyAsync(task => task.IsEnabled))
            AddBlocking(output, "TRAINING_TASK_UNAVAILABLE", "没有启用的训练任务", "/xinyi/admin/task");

        return studentRole?.Id ?? 0;
    }

    private async Task AppendParticipantChecks(XyAccountReadinessOutput output, long participantId, long studentRoleId)
    {
        var participant = await _participantRep.GetByIdAsync(participantId);
        if (participant == null)
        {
            AddBlocking(output, "PARTICIPANT_NOT_FOUND", "被试档案不存在", "/xinyi/admin/account");
            return;
        }

        var user = await _userRep.AsQueryable()
            .Where(account => account.Id == participant.UserId && account.TenantId == _userManager.TenantId)
            .Select(account => new { account.Id, account.Status })
            .FirstAsync();
        if (user == null)
            AddBlocking(output, "ACCOUNT_NOT_FOUND", "被试关联的系统账号不存在或不属于当前租户", "/system/user");
        else
        {
            if (user.Status != StatusEnum.Enable)
                AddBlocking(output, "ACCOUNT_DISABLED", "被试关联的系统账号未启用", "/system/user");
            if (studentRoleId <= 0 || !await _userRoleRep.IsAnyAsync(role => role.UserId == user.Id && role.RoleId == studentRoleId))
                AddBlocking(output, "STUDENT_ROLE_MISSING", "被试关联账号缺少心忆学生角色", "/system/role");
        }

        var project = await _projectRep.GetByIdAsync(participant.ProjectId);
        var school = await _schoolRep.GetByIdAsync(participant.SchoolId);
        var clazz = await _classRep.GetByIdAsync(participant.ClassId);
        if (project == null ||
            project.Status is not (XyReviewStatusEnum.Approved or XyReviewStatusEnum.Processing) ||
            school == null || clazz == null || clazz.SchoolId != participant.SchoolId ||
            project.SchoolId.HasValue && project.SchoolId != participant.SchoolId)
        {
            AddBlocking(output, "PARTICIPANT_SCOPE_INVALID", "被试的项目、学校、班级关联不完整或层级不一致", "/xinyi/admin/account");
        }

        var planIds = await _planRep.AsQueryable()
            .Where(plan => plan.ProjectId == participant.ProjectId && plan.IsEnabled &&
                (plan.ParticipantId == participant.Id || plan.ParticipantId == null))
            .Select(plan => plan.Id)
            .ToListAsync();
        var hasPlanItem = planIds.Count > 0 && await _planItemRep.IsAnyAsync(item => planIds.Contains(item.PlanId));
        if (!hasPlanItem)
            AddBlocking(output, "TRAINING_PLAN_MISSING", "该被试没有包含任务明细的有效训练计划", "/xinyi/admin/training-plan");

        if (participant.ConsentStatus is not (XyConsentStatusEnum.Signed or XyConsentStatusEnum.OfflineGuardianConfirmed))
            AddWorkflow(output, "CONSENT_PENDING", "学生尚未完成知情同意", "/xinyi/client/consent");
        if (participant.IsMinor && participant.GuardianConsentStatus is not (XyConsentStatusEnum.Signed or XyConsentStatusEnum.OfflineGuardianConfirmed))
            AddWorkflow(output, "GUARDIAN_CONSENT_PENDING", "未成年人监护授权尚未完成", "/xinyi/admin/guardian-consent");

        var today = DateTime.Today;
        if (!await _auditRep.IsAnyAsync(audit =>
                audit.UserId == participant.UserId && audit.Action == "DeviceCheck" && audit.EventTime >= today))
            AddWorkflow(output, "DEVICE_CHECK_PENDING", "今日设备检测尚未完成", "/xinyi/client/device-check");

        if (!await _scaleResponseRep.IsAnyAsync(response =>
                response.ParticipantId == participant.Id && response.TimePoint == XyScaleTimePointEnum.T0))
            AddWorkflow(output, "BASELINE_PENDING", "T0 基线测评尚未完成", "/xinyi/client/scale-center");
    }

    private static void AddBlocking(XyAccountReadinessOutput output, string code, string message, string route) =>
        output.BlockingItems.Add(new() { Code = code, Status = "Blocked", Message = message, ManagementRoute = route });

    private static void AddWorkflow(XyAccountReadinessOutput output, string code, string message, string route) =>
        output.WorkflowItems.Add(new() { Code = code, Status = "Pending", Message = message, ManagementRoute = route });
}
