using Admin.NET.Core.Service;
using Furion.FriendlyException;
using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 学生端跨能力守卫。无 HTTP 路由；由 Client*Service 注入。
/// ADR-01：C 端查询 ClearFilter + 业务键（UserId/ParticipantId）。
///
/// 职责：
/// 1. EnsureProjectWritable — 锁库写保护：项目锁库后禁止写入原始训练/测评数据
/// 2. RequireTrainingGating — 训练门控：知情同意 → 设备检测 → 基线测评 → 今日训练 → 风险休息
/// 3. RequireStudentAccess — 学生身份校验：确认当前登录用户已关联被试档案
/// 4. RequireSignedParticipant — 知情同意校验：已签署同意 + 未冻结/退出/失访/完成
/// 5. EnsureOwnBehavioralData — 行为数据归属校验：防止越权操作他人 Session
///
/// 安全设计：所有校验失败均 Fail Fast（throw Oops.Oh），不吞异常、不静默返回。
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
    /// 锁库后原始数据不可修改，解锁需审批并记录原因（BLUE.MD 锁库写保护不变量）。
    /// </summary>
    /// <param name="projectId">研究项目 ID</param>
    public async Task EnsureProjectWritable(long projectId)
    {
        // 查询项目是否存在活跃的锁库记录（ClearFilter 绕过框架全局过滤，直接查物理表）
        var hasActiveLock = await _dataLockRep.AsQueryable().ClearFilter()
            .AnyAsync(u => u.ProjectId == projectId && u.IsLocked);

        // 调用纯函数 XyDataLockGuard.DecideWriteAccess 判定写访问权限
        // 返回 decision 包含：IsWriteForbidden、AuditAction、AuditSummary、ErrorMessage
        var decision = XyDataLockGuard.DecideWriteAccess(
            hasActiveLock,
            "学生端训练 Session / Trial / 测评原始数据不可修改",
            "项目已锁库，原始训练和测评数据不可修改");

        // 未禁止写入则正常返回
        if (!decision.IsWriteForbidden) return;

        // 锁库违规：先落审计日志（谁、在哪个项目、尝试什么操作），再抛异常拒绝
        await _auditRep.InsertAsync(new XyAuditEvent
        {
            UserId = _userManager.UserId,
            ProjectId = projectId,
            Action = decision.AuditAction,
            Summary = decision.AuditSummary,
            EventTime = DateTime.Now
        });

        // Fail Fast：抛出友好异常，由全局异常处理器脱敏后返回前端
        throw Oops.Oh(decision.ErrorMessage);
    }

    /// <summary>
    /// 训练门控：按被试生命周期状态和前置条件，判定是否允许开始/继续训练。
    /// 门控顺序（BLUE.MD 7.2 节）：
    ///   consent（知情同意）→ guardian（监护授权）→ device_check（设备检测）
    ///   → baseline（基线测评 T0）→ training（允许训练）→ completed（今日已完成）
    ///   → risk_rest（风险休息建议）→ finished（项目结束）
    /// 性能优化：三路独立读操作并行执行（Task.WhenAll），减少串行 RTT。
    /// </summary>
    /// <param name="participant">当前被试档案</param>
    /// <param name="taskId">可选：指定训练任务 ID，用于检查今日该任务是否已完成</param>
    public async Task RequireTrainingGating(XyParticipant participant, long? taskId = null)
    {
        var today = DateTime.Today;

        // 构建今日已完成训练查询（ClearFilter 绕过框架全局过滤）
        var finishedQuery = _sessionRep.AsQueryable().ClearFilter()
            .Where(u => u.ParticipantId == participant.Id && u.StartTime >= today && u.Status == XySessionStatusEnum.Finished);
        // 若指定了 taskId，进一步过滤到该任务的完成状态
        if (taskId.HasValue) finishedQuery = finishedQuery.Where(u => u.TaskId == taskId.Value);

        // 门控三读并行（A 串行 3×RTT → B WhenAll 1×wall-clock）
        // 1. 今日是否已完成设备检测（通过审计事件判定）
        var deviceTask = _auditRep.AsQueryable().ClearFilter()
            .AnyAsync(u => u.UserId == _userManager.UserId && u.Action == "DeviceCheck" && u.EventTime >= today);
        // 2. 是否已完成 T0 基线测评（量表时点 = T0）
        var t0Task = _scaleResponseRep.AsQueryable().ClearFilter()
            .AnyAsync(u => u.ParticipantId == participant.Id && u.TimePoint == XyScaleTimePointEnum.T0);
        // 3. 今日是否已完成训练（按 taskId 过滤）
        var finishedTask = finishedQuery.AnyAsync();
        await Task.WhenAll(deviceTask, t0Task, finishedTask);

        var deviceChecked = await deviceTask;
        // hasT0ScaleTodo = true 表示尚未完成 T0（需要做基线测评）
        var hasT0ScaleTodo = !await t0Task;
        var finished = await finishedTask;

        // 调用纯函数 XyConsentGating.ResolveGatingStep 计算当前门控步骤
        // 输入：被试状态、知情同意状态、监护授权状态、是否未成年、风险等级、设备检测、基线测评、今日训练
        // 输出：门控步骤字符串（如 "training"、"consent"、"risk_rest" 等）
        var gatingStep = XyConsentGating.ResolveGatingStep(
            participant.Status,
            participant.ConsentStatus,
            participant.GuardianConsentStatus,
            participant.IsMinor,
            participant.RiskLevel,
            deviceChecked,
            hasT0ScaleTodo,
            finished);

        // 门控通过，允许训练
        if (gatingStep == "training") return;

        // 门控未通过：根据步骤返回对应的友好提示（非诊断化文案）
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
    /// AOP 特性已校验角色，此处进一步校验当前用户是否已关联被试档案。
    /// </summary>
    public Task<XyParticipant> RequireStudentAccess() => GetCurrentParticipant();

    /// <summary>
    /// 要求已签署知情同意（未成年人须监护授权），且未冻结/退出/失访/完成。
    /// 这是训练和测评写操作的最低准入门槛（BLUE.MD 8.1 知情同意强制流程）。
    /// </summary>
    public async Task<XyParticipant> RequireSignedParticipant()
    {
        var participant = await RequireStudentAccess();

        // 状态准入：冻结/退出/失访/完成的被试不能继续训练或测评
        if (participant.Status is XyParticipantStatusEnum.Frozen or XyParticipantStatusEnum.Withdrawn or XyParticipantStatusEnum.Lost or XyParticipantStatusEnum.Completed)
            throw Oops.Oh("当前账号已退出、冻结、失访或完成项目，无法继续训练或测评");

        // 知情同意准入：必须已签署同意（线上签署或线下监护人确认均可）
        if (participant.ConsentStatus != XyConsentStatusEnum.Signed && participant.ConsentStatus != XyConsentStatusEnum.OfflineGuardianConfirmed)
            throw Oops.Oh("请先完成知情同意流程");

        // 未成年人额外准入：监护人必须已授权（《未成年人保护法》要求）
        if (participant.IsMinor && participant.GuardianConsentStatus != XyConsentStatusEnum.Signed && participant.GuardianConsentStatus != XyConsentStatusEnum.OfflineGuardianConfirmed)
            throw Oops.Oh("未成年人请先完成监护人授权");

        return participant;
    }

    /// <summary>
    /// 按 UserId 取当前被试。ClearFilter 后业务键过滤（ADR-01）。
    /// Take(2) 而非 Take(1)：若返回 >1 行说明数据异常（一个用户关联多个被试），
    /// 由纯函数 XyClientDataAccess.DecideSelectParticipant 判定并拒绝。
    /// </summary>
    public async Task<XyParticipant> GetCurrentParticipant()
    {
        // ClearFilter 绕过 SqlSugar 全局查询过滤器（如租户隔离），用业务键直接过滤
        var rows = await _participantRep.AsQueryable()
            .ClearFilter()
            .Where(u => u.UserId == _userManager.UserId && u.IsDelete == false)
            .Take(2) // 取 2 行用于检测一对多异常
            .ToListAsync();

        // 纯函数判定：0 行=未关联被试，>1 行=数据异常，1 行=正常
        var decision = XyClientDataAccess.DecideSelectParticipant(
            _userManager.UserId,
            rows.Select(u => (u.Id, u.UserId)).ToList());
        if (!decision.Allowed)
            throw Oops.Oh(decision.DenyMessage);

        return rows[0];
    }

    /// <summary>
    /// 校验行为数据是否属于当前被试；越权 Fail Fast（upload/finish 等写路径必调）。
    /// 防止被试 A 篡改被试 B 的训练 Session 数据（横向越权防护）。
    /// </summary>
    /// <param name="participant">当前被试档案</param>
    /// <param name="dataParticipantId">待操作数据的被试 ID</param>
    /// <param name="dataOwnerUserId">待操作数据的用户 ID（可选，部分旧数据可能无此字段）</param>
    public void EnsureOwnBehavioralData(XyParticipant participant, long dataParticipantId, long dataOwnerUserId = 0)
    {
        // 纯函数判定：当前用户 ID 和被试 ID 是否与数据归属匹配
        var decision = XyClientDataAccess.DecideOwnBehavioralData(
            _userManager.UserId,
            participant.Id,
            dataParticipantId,
            dataOwnerUserId);
        if (!decision.Allowed)
            throw Oops.Oh(decision.DenyMessage);
    }
}
