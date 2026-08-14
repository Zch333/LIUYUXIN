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

    // 就绪检查统一入口：系统级阻塞（阻塞所有开户）与单个被试的流程待办分开收集，前端按两份列表分别渲染。
    public async Task<XyAccountReadinessOutput> Check(long? participantId = null)
    {
        var output = new XyAccountReadinessOutput { ParticipantId = participantId };
        var studentRoleId = await AppendSystemChecks(output);
        // 传入了被试 ID 才追加个人化检查；角色缺失时 studentRoleId=0，个人侧角色项同样会命中阻塞。
        if (participantId.HasValue)
            await AppendParticipantChecks(output, participantId.Value, studentRoleId);

        // 就绪判定只看阻塞项：流程待办（同意/设备/基线）是训练前的引导步骤，不阻塞账号层面就绪。
        output.IsReady = output.BlockingItems.Count == 0;
        return output;
    }

    // 平台级前置条件检查：全部缺失项均为阻塞——任一条件不满足，新开户的账号走不完首次登录到训练的链路。
    private async Task<long> AppendSystemChecks(XyAccountReadinessOutput output)
    {
        // 学生角色是开户时分配、登录后鉴权的锚点，缺失则无法开通任何账号。
        var studentRole = await _roleRep.AsQueryable()
            .Where(role => role.Code == XyResearchAccessPolicy.StudentRoleCode && role.Status == StatusEnum.Enable)
            .Select(role => new { role.Id })
            .FirstAsync();
        if (studentRole == null)
            AddBlocking(output, "STUDENT_ROLE_MISSING", "未找到启用的心忆学生角色", "/system/role");

        // 项目状态口径与开户表单下拉一致：没有有效项目就没有可关联范围，开户失去意义。
        var hasProject = await _projectRep.IsAnyAsync(project =>
            project.Status == XyReviewStatusEnum.Approved || project.Status == XyReviewStatusEnum.Processing);
        if (!hasProject)
            AddBlocking(output, "PROJECT_UNAVAILABLE", "没有已通过或执行中的研究项目", "/xinyi/research/project");

        // 知情同意是首次登录后的第一道流程，无启用模板则流程卡死，故列为阻塞。
        if (!await _consentTemplateRep.IsAnyAsync(template => template.IsEnabled))
            AddBlocking(output, "CONSENT_TEMPLATE_DISABLED", "没有启用的知情同意模板", "/xinyi/admin/consent-template");

        // 基线测评必须有"启用量表 + 量表下存在题目"，空量表无法出题，T0 数据也拿不到。
        var enabledScaleIds = await _scaleRep.AsQueryable()
            .Where(scale => scale.IsEnabled)
            .Select(scale => scale.Id)
            .ToListAsync();
        var hasUsableScale = enabledScaleIds.Count > 0 &&
            await _scaleQuestionRep.IsAnyAsync(question => enabledScaleIds.Contains(question.ScaleId));
        if (!hasUsableScale)
            AddBlocking(output, "BASELINE_SCALE_UNAVAILABLE", "没有包含题目的启用量表，无法完成 T0 基线测评", "/xinyi/admin/scale");

        // 训练任务库是后续训练计划可引用素材的前提，缺任务则开户后无内容可练。
        if (!await _taskRep.IsAnyAsync(task => task.IsEnabled))
            AddBlocking(output, "TRAINING_TASK_UNAVAILABLE", "没有启用的训练任务", "/xinyi/admin/task");

        return studentRole?.Id ?? 0;
    }

    // 单个被试的个性化检查：账号有效性/角色/范围层级是硬阻塞，同意/设备/基线是流程待办，供教师驾驶舱与客户端引导分流。
    private async Task AppendParticipantChecks(XyAccountReadinessOutput output, long participantId, long studentRoleId)
    {
        var participant = await _participantRep.GetByIdAsync(participantId);
        if (participant == null)
        {
            // 档案不存在即无后续检查对象，直接阻塞返回。
            AddBlocking(output, "PARTICIPANT_NOT_FOUND", "被试档案不存在", "/xinyi/admin/account");
            return;
        }

        // 数据范围校验：账号必须属于当前租户，杜绝跨租户读取他机构账号状态。
        var user = await _userRep.AsQueryable()
            .Where(account => account.Id == participant.UserId && account.TenantId == _userManager.TenantId)
            .Select(account => new { account.Id, account.Status })
            .FirstAsync();
        if (user == null)
            AddBlocking(output, "ACCOUNT_NOT_FOUND", "被试关联的系统账号不存在或不属于当前租户", "/system/user");
        else
        {
            // 账号停用（SysUser.Status）即整体阻断：学生无法登录，后续流程无从谈起。
            if (user.Status != StatusEnum.Enable)
                AddBlocking(output, "ACCOUNT_DISABLED", "被试关联的系统账号未启用", "/system/user");
            // 个人级角色缺失（含系统级角色未配置）同样阻塞，与系统检查输出同一编码便于前端聚合跳转。
            if (studentRoleId <= 0 || !await _userRoleRep.IsAnyAsync(role => role.UserId == user.Id && role.RoleId == studentRoleId))
                AddBlocking(output, "STUDENT_ROLE_MISSING", "被试关联账号缺少心忆学生角色", "/system/role");
        }

        // 范围层级不变量复检：项目/学校/班级必须齐全，班级属于学校，项目限定学校时必须一致，防止档案挂错机构。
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

        // 训练计划：项目级公共计划或被试专属计划均可，但必须含任务明细，否则训练引擎无排程可执行。
        var planIds = await _planRep.AsQueryable()
            .Where(plan => plan.ProjectId == participant.ProjectId && plan.IsEnabled &&
                (plan.ParticipantId == participant.Id || plan.ParticipantId == null))
            .Select(plan => plan.Id)
            .ToListAsync();
        var hasPlanItem = planIds.Count > 0 && await _planItemRep.IsAnyAsync(item => planIds.Contains(item.PlanId));
        if (!hasPlanItem)
            AddBlocking(output, "TRAINING_PLAN_MISSING", "该被试没有包含任务明细的有效训练计划", "/xinyi/admin/training-plan");

        // 知情同意属流程待办而非阻塞：学生在客户端按引导补齐即可，后台不被硬卡。
        if (participant.ConsentStatus is not (XyConsentStatusEnum.Signed or XyConsentStatusEnum.OfflineGuardianConfirmed))
            AddWorkflow(output, "CONSENT_PENDING", "学生尚未完成知情同意", "/xinyi/client/consent");
        // 未成年人额外需要监护人授权，双通道同意才满足合规进入条件。
        if (participant.IsMinor && participant.GuardianConsentStatus is not (XyConsentStatusEnum.Signed or XyConsentStatusEnum.OfflineGuardianConfirmed))
            AddWorkflow(output, "GUARDIAN_CONSENT_PENDING", "未成年人监护授权尚未完成", "/xinyi/admin/guardian-consent");

        // 设备检测以"当日有 DeviceCheck 审计事件"为准：每天首次训练前须重新确认环境，训练精度依赖设备时序。
        var today = DateTime.Today;
        if (!await _auditRep.IsAnyAsync(audit =>
                audit.UserId == participant.UserId && audit.Action == "DeviceCheck" && audit.EventTime >= today))
            AddWorkflow(output, "DEVICE_CHECK_PENDING", "今日设备检测尚未完成", "/xinyi/client/device-check");

        // T0 基线是训练前最后一道待办，RCT 分组与训练前后对比都依赖该时点数据。
        if (!await _scaleResponseRep.IsAnyAsync(response =>
                response.ParticipantId == participant.Id && response.TimePoint == XyScaleTimePointEnum.T0))
            AddWorkflow(output, "BASELINE_PENDING", "T0 基线测评尚未完成", "/xinyi/client/scale-center");
    }

    // 阻塞项与待办项写入独立集合：阻塞=硬性阻断（IsReady=false），待办=流程引导（不妨碍就绪）。
    private static void AddBlocking(XyAccountReadinessOutput output, string code, string message, string route) =>
        output.BlockingItems.Add(new() { Code = code, Status = "Blocked", Message = message, ManagementRoute = route });

    private static void AddWorkflow(XyAccountReadinessOutput output, string code, string message, string route) =>
        output.WorkflowItems.Add(new() { Code = code, Status = "Pending", Message = message, ManagementRoute = route });
}
