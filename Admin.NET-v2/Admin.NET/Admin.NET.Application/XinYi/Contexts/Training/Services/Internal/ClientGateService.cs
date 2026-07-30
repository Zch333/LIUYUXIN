using Admin.NET.Core.Service;
using Furion.FriendlyException;
using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 学生端跨能力守卫。无 HTTP 路由；由 Client*Service 注入。
/// ADR-01：C 端查询 ClearFilter + 业务键（UserId/ParticipantId）。
/// </summary>
public sealed class ClientGateService : ITransient
{
    private readonly UserManager _userManager;
    private readonly SqlSugarRepository<XyParticipant> _participantRep;
    private readonly SqlSugarRepository<XyTrainingSession> _sessionRep;
    private readonly SqlSugarRepository<XyAuditEvent> _auditRep;
    private readonly SqlSugarRepository<XyScaleResponse> _scaleResponseRep;
    private readonly SqlSugarRepository<XyDataLock> _dataLockRep;

    public ClientGateService(
        UserManager userManager,
        SqlSugarRepository<XyParticipant> participantRep,
        SqlSugarRepository<XyTrainingSession> sessionRep,
        SqlSugarRepository<XyAuditEvent> auditRep,
        SqlSugarRepository<XyScaleResponse> scaleResponseRep,
        SqlSugarRepository<XyDataLock> dataLockRep)
    {
        _userManager = userManager;
        _participantRep = participantRep;
        _sessionRep = sessionRep;
        _auditRep = auditRep;
        _scaleResponseRep = scaleResponseRep;
        _dataLockRep = dataLockRep;
    }

    /// <summary>
    /// 合规性控制：检查当前项目是否已锁库。
    /// </summary>
    public async Task EnsureProjectWritable(long projectId)
    {
        var hasActiveLock = await _dataLockRep.AsQueryable().ClearFilter()
            .AnyAsync(u => u.ProjectId == projectId && u.IsLocked);
        var decision = XyDataLockGuard.DecideWriteAccess(
            hasActiveLock,
            "学生端训练 Session / Trial / 测评原始数据不可修改",
            "项目已锁库，原始训练和测评数据不可修改");

        if (!decision.IsWriteForbidden) return;

        await _auditRep.InsertAsync(new XyAuditEvent
        {
            UserId = _userManager.UserId,
            ProjectId = projectId,
            Action = decision.AuditAction,
            Summary = decision.AuditSummary,
            EventTime = DateTime.Now
        });

        throw Oops.Oh(decision.ErrorMessage);
    }

    public async Task RequireTrainingGating(XyParticipant participant, long? taskId = null)
    {
        var today = DateTime.Today;
        // 门控三读并行（A 串行 3×RTT → B WhenAll）
        var finishedQuery = _sessionRep.AsQueryable().ClearFilter()
            .Where(u => u.ParticipantId == participant.Id && u.StartTime >= today && u.Status == XySessionStatusEnum.Finished);
        if (taskId.HasValue) finishedQuery = finishedQuery.Where(u => u.TaskId == taskId.Value);

        var deviceTask = _auditRep.AsQueryable().ClearFilter()
            .AnyAsync(u => u.UserId == _userManager.UserId && u.Action == "DeviceCheck" && u.EventTime >= today);
        var t0Task = _scaleResponseRep.AsQueryable().ClearFilter()
            .AnyAsync(u => u.ParticipantId == participant.Id && u.TimePoint == XyScaleTimePointEnum.T0);
        var finishedTask = finishedQuery.AnyAsync();
        await Task.WhenAll(deviceTask, t0Task, finishedTask);

        var deviceChecked = await deviceTask;
        var hasT0ScaleTodo = !await t0Task;
        var finished = await finishedTask;

        var gatingStep = XyConsentGating.ResolveGatingStep(
            participant.Status,
            participant.ConsentStatus,
            participant.GuardianConsentStatus,
            participant.IsMinor,
            participant.RiskLevel,
            deviceChecked,
            hasT0ScaleTodo,
            finished);

        if (gatingStep == "training") return;

        var message = gatingStep switch
        {
            "risk_rest" => "当前风险等级建议暂停训练，请先休息或联系学校心理中心",
            "device_check" => "请先完成设备检测后再开始训练",
            "baseline" => "请先完成 T0 基线测评后再开始训练",
            "completed" => "今日训练已完成，请勿重复开始训练",
            "finished" => "当前项目流程已结束或账号已退出研究",
            "consent" => "请先完成知情同意流程",
            "guardian" => "未成年人请先完成监护人授权",
            _ => "当前状态暂不能开始训练"
        };
        throw Oops.Oh(message);
    }

    /// <summary>
    /// 学生端访问守卫：类级 [XyAuthorize(Student)] + 业务身份（已关联被试）。
    /// </summary>
    public Task<XyParticipant> RequireStudentAccess() => GetCurrentParticipant();

    /// <summary>
    /// 要求已签署知情同意（未成年人须监护授权），且未冻结/退出。
    /// </summary>
    public async Task<XyParticipant> RequireSignedParticipant()
    {
        var participant = await RequireStudentAccess();
        if (participant.Status is XyParticipantStatusEnum.Frozen or XyParticipantStatusEnum.Withdrawn or XyParticipantStatusEnum.Lost or XyParticipantStatusEnum.Completed)
            throw Oops.Oh("当前账号已退出、冻结、失访或完成项目，无法继续训练或测评");
        if (participant.ConsentStatus != XyConsentStatusEnum.Signed && participant.ConsentStatus != XyConsentStatusEnum.OfflineGuardianConfirmed)
            throw Oops.Oh("请先完成知情同意流程");
        if (participant.IsMinor && participant.GuardianConsentStatus != XyConsentStatusEnum.Signed && participant.GuardianConsentStatus != XyConsentStatusEnum.OfflineGuardianConfirmed)
            throw Oops.Oh("未成年人请先完成监护人授权");
        return participant;
    }

    /// <summary>
    /// 按 UserId 取当前被试。ClearFilter 后业务键过滤（ADR-01）。
    /// </summary>
    public async Task<XyParticipant> GetCurrentParticipant()
    {
        var rows = await _participantRep.AsQueryable()
            .ClearFilter()
            .Where(u => u.UserId == _userManager.UserId && u.IsDelete == false)
            .Take(2)
            .ToListAsync();

        var decision = XyClientDataAccess.DecideSelectParticipant(
            _userManager.UserId,
            rows.Select(u => (u.Id, u.UserId)).ToList());
        if (!decision.Allowed)
            throw Oops.Oh(decision.DenyMessage);

        return rows[0];
    }

    /// <summary>
    /// 校验行为数据是否属于当前被试；越权 Fail Fast（upload/finish 等写路径必调）。
    /// </summary>
    public void EnsureOwnBehavioralData(XyParticipant participant, long dataParticipantId, long dataOwnerUserId = 0)
    {
        var decision = XyClientDataAccess.DecideOwnBehavioralData(
            _userManager.UserId,
            participant.Id,
            dataParticipantId,
            dataOwnerUserId);
        if (!decision.Allowed)
            throw Oops.Oh(decision.DenyMessage);
    }
}
