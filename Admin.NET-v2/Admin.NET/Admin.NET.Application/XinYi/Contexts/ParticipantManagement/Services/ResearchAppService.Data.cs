using System.ComponentModel;
using System.Text.Json;
using Furion.FriendlyException;
using Microsoft.AspNetCore.Mvc;
using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// ResearchAppService — 科研数据检索与锁库能力分部。
/// 包括：被试分页/状态变更、数据完整率报告、锁库与解锁、Session/Trial 查询、量表答卷查询。
/// </summary>
public partial class ResearchAppService
{
    /// <summary>
    /// 分页获取科研端受试被试档案列表。
    /// </summary>
    /// <remarks>
    /// 🔒 隐私保护策略：
    /// 系统通过 CanViewRawResearchData 判断用户是否有权查看原始敏感信息
    /// （限 PI、Owner、系统管理员）。
    /// 无特权时自动执行"去标识化双盲脱敏"：
    /// 1. 被试编号遮蔽（XyDataMasker.MaskCode）
    /// 2. RCT 分组信息（GroupId、GroupCode、BlindLabel）隐藏
    /// 3. 标记 IsMasked = true 告知前端已脱敏
    ///
    /// 🧠 业务逻辑：
    /// 1. 通过 GetAuthorizedProjectIds 获取当前用户被授权的项目 ID 集合（ABAC 数据范围控制）
    /// 2. 使用 LEFT JOIN 关联 RCT 分组表，获取组别编码和盲态标签
    /// 3. 根据用户权限决定是否脱敏（双盲原则：无特权用户看不到真实被试编号和分组信息）
    /// 4. 写入审计日志，记录数据访问行为（合规要求）
    ///
    /// 🎯 数据范围控制：
    /// - GetAuthorizedProjectIds 返回当前用户被授权的项目 ID 列表（基于项目成员表）
    /// - WhereIF(projectIds != null, ...) 确保用户只能看到授权项目的数据
    /// - 未授权项目的被试数据对当前用户不可见
    ///
    /// 🎯 双盲脱敏：
    /// - CanViewRawResearchData 判断用户是否有权查看原始数据（PI/Owner/系统管理员）
    /// - 无特权时：被试编号遮蔽（XyDataMasker.MaskCode）、RCT 分组信息隐藏、IsMasked=true
    /// - 这样即使数据分析员也无法知道被试的真实身份和分组，保证双盲实验的完整性
    /// </remarks>
    /// <param name="input">分页筛选参数（含项目/状态/关键字）</param>
    /// <returns>被试档案分页列表</returns>
    [HttpPost("participant/page"), DisplayName("心忆轻训科研被试分页")]
    [XyAuthorize(XyRole.Research)]
    public async Task<SqlSugarPagedList<XyResearchParticipantOutput>> ParticipantPage(XyPageInput input)
    {
        // 判断当前用户是否有权查看原始敏感数据（PI/Owner/系统管理员）
        var canViewRaw = await CanViewRawResearchData();
        // 获取当前用户被授权的项目 ID 集合（ABAC 数据范围控制）
        var projectIds = await GetAuthorizedProjectIds();
        // 将输入的状态码转换为被试状态枚举（用于筛选）
        var status = input.Status.HasValue ? (XyParticipantStatusEnum)input.Status.Value : default;

        // 使用 LEFT JOIN 关联 RCT 分组表，获取组别编码和盲态标签
        // LEFT JOIN 确保即使被试未分组也能显示（分组字段为 null）
        var page = await _participantRep.AsQueryable()
            .LeftJoin<XyRctGroup>((u, g) => u.RctGroupId == g.Id)
            // WhereIF：当条件满足时才添加 WHERE 子句（SqlSugar 语法糖）
            // projectIds != null 表示用户有授权项目限制
            .WhereIF(projectIds != null, u => projectIds.Contains(u.ProjectId))
            // 按项目 ID 筛选（如果指定）
            .WhereIF(input.ProjectId.HasValue, u => u.ProjectId == input.ProjectId)
            // 按被试状态筛选（如果指定）
            .WhereIF(input.Status.HasValue, u => u.Status == status)
            // 按被试编号关键字模糊搜索（如果指定）
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword), u => u.ParticipantNo.Contains(input.Keyword))
            // 按创建时间倒序排列，最新创建的在前
            .OrderByDescending(u => u.CreateTime)
            // 使用 Select 投影到 DTO，避免返回完整实体（性能优化 + 数据安全）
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

        // 无特权时执行双盲脱敏处理
        // 双盲原则：数据分析员等非特权用户不能看到被试真实身份和分组信息
        if (!canViewRaw)
        {
            foreach (var item in page.Items)
            {
                // 被试编号遮蔽：保留头 2 位 + ****** + 尾 4 位
                item.ParticipantNo = XyDataMasker.MaskCode(item.ParticipantNo);
                // RCT 分组信息隐藏：防止泄露实验组/对照组分配
                item.RctGroupId = null;
                item.RctGroupCode = null;
                item.RctBlindLabel = null;
                // 标记已脱敏，前端据此提示用户
                item.IsMasked = true;
            }
        }

        // 写入审计日志：记录数据访问行为（合规要求）
        // Masked 字段记录本次访问是否脱敏，便于追溯
        await WriteAudit("ResearchParticipantRead", input.ProjectId, $"科研被试分页读取：Page={input.Page}, PageSize={input.PageSize}, Masked={!canViewRaw}");
        return page;
    }

    /// <summary>
    /// 科研 PI 或管理员手动调整被试生命周期状态。
    /// </summary>
    /// <remarks>
    /// ⚠️ 约束规则：
    /// 1. 锁库校验拦截（EnsureProjectWritable）
    /// 2. 状态迁移必须符合状态机的合法转换规则
    /// 3. 处于 Withdrawn（退出）、Lost（失访）或 Frozen（冻结）状态时，
    ///    必须填写详细操作原因（用于审计追溯）
    /// 
    /// 📘 状态机模式：
    /// XyParticipantStateMachine.Transition 是纯函数，
    /// 定义在 Domain/ 目录中，可根据当前状态和目标状态判定是否合法。
    /// 不合法时抛出 InvalidOperationException。
    /// </remarks>
    /// <param name="input">包含被试 Id 与目标状态的输入参数</param>
    [HttpPost("participant/status"), DisplayName("心忆轻训更新被试状态")]
    [XyAuthorize(XyRole.ResearchManager)]
    public async Task UpdateParticipantStatus(XyParticipantStatusInput input)
    {
        var participant = await _participantRep.GetByIdAsync(input.Id) ?? throw Oops.Oh("被试不存在");
        await EnsureResearchProjectAccess(participant.ProjectId);

        // 锁库项目不允许修改被试状态
        await EnsureProjectWritable(participant.ProjectId);

        // 校验状态变更合法性
        ValidateParticipantStatusChange(input.Status, input.Remark);
        if (participant.Status == input.Status) return;

        var oldStatus = participant.Status;
        try
        {
            // 使用状态机纯函数计算下一状态
            participant.Status = XyParticipantStateMachine.Transition(participant.Status, input.Status);
        }
        catch (InvalidOperationException ex)
        {
            throw Oops.Oh(ex.Message);
        }
        await _participantRep.AsUpdateable(participant).UpdateColumns(u => u.Status).ExecuteCommandAsync();

        await WriteAudit("ResearchParticipantStatusChange", participant.ProjectId,
            $"更新被试状态：{participant.ParticipantNo}, {oldStatus}->{input.Status}, Remark={input.Remark}", participant.Id);
    }

    /// <summary>
    /// 获取科研项目数据完整率报告。
    /// 统计内容包括知情同意完成率、RCT 分组率、基线/T1/T2/T3 测评完成率、
    /// 训练完成情况等，用于评估项目数据是否满足锁库条件。
    /// </summary>
    /// <remarks>
    /// 完整率计算规则为纯函数（CalculateDataCompletenessRate / BuildDataIntegrityIssues），
    /// 在应用层只负责取数，核心判定不依赖数据库副作用。
    /// </remarks>
    [HttpGet("data-integrity"), DisplayName("心忆轻训数据完整率报告")]
    [XyAuthorize(XyRole.Research)]
    public async Task<XyResearchDataIntegrityOutput> DataIntegrity([FromQuery] long projectId)
    {
        await EnsureResearchProjectAccess(projectId);

        // 性能优化：将原本 15 次串行扫描 + 全量 Id 列表 IN(...)（超 999 条在 SQLite 下会炸参数上限）
        // 合并为 4 次表级聚合/联表查询，O(1) 内存、零 IN 爆炸。

        // 1. 被试维度单次条件聚合（5 次扫描 → 1 次）
        var pAgg = await _participantRep.AsQueryable()
            .Where(u => u.ProjectId == projectId)
            .Select(u => new
            {
                Total = SqlFunc.AggregateCount(u.Id),
                ConsentCompleted = SqlFunc.AggregateSum(
                    u.ConsentStatus == XyConsentStatusEnum.Signed || u.ConsentStatus == XyConsentStatusEnum.OfflineGuardianConfirmed ? 1 : 0),
                GuardianRequired = SqlFunc.AggregateSum(u.IsMinor ? 1 : 0),
                GuardianCompleted = SqlFunc.AggregateSum(
                    u.IsMinor && (u.GuardianConsentStatus == XyConsentStatusEnum.Signed || u.GuardianConsentStatus == XyConsentStatusEnum.OfflineGuardianConfirmed) ? 1 : 0),
                RctAssigned = SqlFunc.AggregateSum(u.RctGroupId != null ? 1 : 0)
            })
            .FirstAsync();
        var participantCount = pAgg?.Total ?? 0;
        var consentCompleted = pAgg?.ConsentCompleted ?? 0;
        var guardianRequired = pAgg?.GuardianRequired ?? 0;
        var guardianCompleted = pAgg?.GuardianCompleted ?? 0;
        var rctAssigned = pAgg?.RctAssigned ?? 0;

        // 2. 训练会话维度聚合（3 次扫描 → 2 次轻量聚合，不拉取全量 SessionId）
        var sAgg = await _sessionRep.AsQueryable()
            .Where(u => u.ProjectId == projectId)
            .Select(u => new
            {
                FinishedCount = SqlFunc.AggregateSum(u.Status == XySessionStatusEnum.Finished ? 1 : 0),
                UploadedCount = SqlFunc.AggregateSum(
                    u.Status == XySessionStatusEnum.Uploaded || u.Status == XySessionStatusEnum.Finished ? 1 : 0)
            })
            .FirstAsync();
        var finishedSessionCount = sAgg?.FinishedCount ?? 0;
        var uploadedSessionCount = sAgg?.UploadedCount ?? 0;
        var trainingFinishedParticipants = finishedSessionCount == 0
            ? 0
            : await _sessionRep.AsQueryable()
                .Where(u => u.ProjectId == projectId && u.Status == XySessionStatusEnum.Finished)
                .Select(u => u.ParticipantId)
                .Distinct()
                .CountAsync();

        // 3. Trial 维度联表条件聚合（2 次 IN 扫描 → 1 次 INNER JOIN 聚合）
        var tAgg = await _trialRep.AsQueryable()
            .InnerJoin<XyTrainingSession>((t, s) => t.SessionId == s.Id && s.ProjectId == projectId)
            .Select((t, s) => new
            {
                Total = SqlFunc.AggregateCount(t.Id),
                Valid = SqlFunc.AggregateSum(t.IsValidTrial ? 1 : 0)
            })
            .FirstAsync();
        var trialCount = tAgg?.Total ?? 0;
        var validTrialCount = tAgg?.Valid ?? 0;

        // 4. 量表维度联表按 (TimePoint, ParticipantId) 分组（5 次 IN 扫描 → 1 次 INNER JOIN 分组）
        var scaleRows = participantCount == 0
            ? new()
            : await _scaleResponseRep.AsQueryable()
                .InnerJoin<XyParticipant>((r, p) => r.ParticipantId == p.Id && p.ProjectId == projectId)
                .GroupBy((r, p) => new { r.TimePoint, r.ParticipantId })
                .Select((r, p) => new { r.TimePoint, r.ParticipantId, Count = SqlFunc.AggregateCount(r.Id) })
                .ToListAsync();
        var scaleResponseCount = scaleRows.Sum(u => u.Count);
        var t0Completed = scaleRows.Count(u => u.TimePoint == XyScaleTimePointEnum.T0);
        var t1Completed = scaleRows.Count(u => u.TimePoint == XyScaleTimePointEnum.T1);
        var t2Completed = scaleRows.Count(u => u.TimePoint == XyScaleTimePointEnum.T2);
        var t3Completed = scaleRows.Count(u => u.TimePoint == XyScaleTimePointEnum.T3);

        // 组装输出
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
        
        // 调用纯函数计算完整率和问题列表
        output.DataCompletenessRate = CalculateDataCompletenessRate(output);
        output.Issues = BuildDataIntegrityIssues(output);
        output.IsLockReady = output.Issues.Count == 0;

        await WriteAudit("ResearchDataIntegrityRead", projectId,
            string.Format("读取数据完整率报告：Rate={0}, Issues={1}", output.DataCompletenessRate, output.Issues.Count));
        return output;
    }

    /// <summary>
    /// 科研端查询本项目锁库版本历史。
    /// 展示所有锁库记录（包括每次锁库的版本号、哈希指纹和原因）。
    /// </summary>
    [HttpPost("data-lock/page"), DisplayName("心忆轻训科研锁库版本分页")]
    [XyAuthorize(XyRole.Research)]
    public async Task<SqlSugarPagedList<XyComplianceDataLockOutput>> DataLockPage(XyPageInput input)
    {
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

        await WriteAudit("ResearchDataLockRead", input.ProjectId,
            string.Format("科研锁库版本读取：Page={0}, PageSize={1}", input.Page, input.PageSize));
        return page;
    }

    /// <summary>
    /// 解锁已锁定的数据版本。
    /// 采用 PI/项目负责人权限 + 必填原因 + 审计事件完成最小闭环。
    /// </summary>
    /// <remarks>
    /// 🔓 解锁策略：
    /// 当前不新增审批表，解锁由 ResearchManager 权限用户操作，
    /// 必须填写解锁原因，操作记录写入审计日志。
    /// 对于正式科研数据，建议在伦理委员会批准后再解锁。
    /// </remarks>
    [HttpPost("data-lock/release"), DisplayName("心忆轻训数据锁库解锁")]
    [XyAuthorize(XyRole.ResearchManager)]
    public async Task ReleaseDataLock(XyDataUnlockInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Remark)) throw Oops.Oh("解锁原因不能为空");

        var entity = await _lockRep.GetByIdAsync(input.Id) ?? throw Oops.Oh("锁库版本不存在");
        await EnsureResearchProjectAccess(entity.ProjectId);

        if (!entity.IsLocked) return;
        entity.IsLocked = false;
        await _lockRep.AsUpdateable(entity).UpdateColumns(u => u.IsLocked).ExecuteCommandAsync();

        await WriteAudit("DataLockRelease", entity.ProjectId,
            string.Format("数据锁库解锁：LockVersion={0}, Remark={1}", entity.LockVersion, input.Remark));
    }

    /// <summary>
    /// 分页拉取训练 Session 流水详情。
    /// </summary>
    /// <remarks>
    /// 🔒 脱敏策略：
    /// 非 PI/管理员查看时，自动屏蔽被试编号，将设备检测 JSON 和
    /// 行为遥测 JSON 摘要化脱敏，防止学术偏见或不合规阅览。
    /// </remarks>
    /// <param name="input">分页查询参数</param>
    /// <returns>训练会话分页结果</returns>
    [HttpPost("training/session/page"), DisplayName("心忆轻训训练Session分页")]
    [XyAuthorize(XyRole.Research)]
    public async Task<SqlSugarPagedList<XyResearchTrainingSessionOutput>> SessionPage(XyPageInput input)
    {
        var canViewRaw = await CanViewRawResearchData();
        var projectIds = await GetAuthorizedProjectIds();

        var page = await _sessionRep.AsQueryable()
            .LeftJoin<XyParticipant>((u, p) => u.ParticipantId == p.Id)
            .WhereIF(projectIds != null, u => projectIds.Contains(u.ProjectId))
            .WhereIF(input.ProjectId.HasValue, u => u.ProjectId == input.ProjectId)
            .WhereIF(input.TaskId.HasValue, u => u.TaskId == input.TaskId)
            .WhereIF(input.ParticipantId.HasValue, u => u.ParticipantId == input.ParticipantId)
            .WhereIF(input.Status.HasValue, u => u.Status == (XySessionStatusEnum)input.Status.Value)
            .WhereIF(input.StartDate.HasValue, u => u.StartTime >= input.StartDate.Value)
            .WhereIF(input.EndDate.HasValue, u => u.StartTime < input.EndDate.Value.AddDays(1))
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

        // 脱敏处理：JSON 串摘要化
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

        await WriteAudit("ResearchSessionRead", input.ProjectId,
            string.Format("科研训练Session读取：Page={0}, PageSize={1}, Masked={2}", input.Page, input.PageSize, !canViewRaw));
        return page;
    }

    /// <summary>
    /// 获取某次训练 Session 内的 Trial 明细数据包。
    /// </summary>
    /// <remarks>
    /// 🔒 脱敏策略：
    /// 非特权用户查看时，彻底擦除刺激内容（StimulusContent）、
    /// 参数载荷（StimulusPayloadJson）和按键行为（KeyPressed），
    /// 确保临床双盲要求。
    /// </remarks>
    /// <param name="id">Session 主键 Id</param>
    /// <returns>Trial 流水列表</returns>
    [HttpGet("training/session/{id:long}/trials"), DisplayName("心忆轻训训练Trial明细")]
    [XyAuthorize(XyRole.Research)]
    public async Task<List<XyResearchTrialOutput>> Trials(long id)
    {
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

        await WriteAudit("ResearchTrialRead", session.ProjectId,
            string.Format("读取Trial明细：SessionId={0}, Count={1}, Masked={2}", id, rows.Count, !canViewRaw), session.ParticipantId);
        return rows;
    }

    /// <summary>
    /// 分页拉取被试的量表测评响应答卷。
    /// 非特权用户的被试编号会被模糊化处理。
    /// </summary>
    /// <param name="input">分页查询参数</param>
    /// <returns>量表响应分页结果</returns>
    [HttpPost("scale/response/page"), DisplayName("心忆轻训量表响应分页")]
    [XyAuthorize(XyRole.Research)]
    public async Task<SqlSugarPagedList<XyResearchScaleResponseOutput>> ScaleResponsePage(XyPageInput input)
    {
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

        // 科研内部：RCI/α/MCID（SD 与 α 来自项目范围内全量样本，与分页无关）
        await AnnotateReliableChangeAsync(page.Items, input.ProjectId, projectIds);

        // 脱敏处理
        if (!canViewRaw)
        {
            foreach (var item in page.Items)
            {
                item.ParticipantNo = XyDataMasker.MaskCode(item.ParticipantNo);
                item.IsMasked = true;
            }
        }

        await WriteAudit("ResearchScaleResponseRead", input.ProjectId,
            string.Format("科研量表响应读取：Page={0}, PageSize={1}, Masked={2}", input.Page, input.PageSize, !canViewRaw));
        return page;
    }

    /// <summary>
    /// 项目范围内全量样本 SD + 题项矩阵 α + 被试 T0 基线，调用纯函数标注。
    /// SD/α 绝不依赖当前页行数，避免分页导致 RCI 漂移。
    /// </summary>
    private async Task AnnotateReliableChangeAsync(
        IEnumerable<XyResearchScaleResponseOutput> items,
        long? filterProjectId,
        List<long> authorizedProjectIds)
    {
        var list = items as IList<XyResearchScaleResponseOutput> ?? items.ToList();
        if (list.Count == 0) return;

        var scaleIds = list.Select(u => u.ScaleId).Distinct().ToList();
        var pageParticipantIds = list.Select(u => u.ParticipantId).Distinct().ToList();

        // 全量：同权限项目 + 可选 ProjectId 过滤下的该量表全部答卷（分页无关）
        var fullSample = await _scaleResponseRep.AsQueryable()
            .LeftJoin<XyParticipant>((u, p) => u.ParticipantId == p.Id)
            .Where((u, p) => scaleIds.Contains(u.ScaleId))
            .WhereIF(authorizedProjectIds != null, (u, p) => authorizedProjectIds.Contains(p.ProjectId))
            .WhereIF(filterProjectId.HasValue, (u, p) => p.ProjectId == filterProjectId)
            .Select((u, p) => new
            {
                u.Id,
                u.ParticipantId,
                u.ScaleId,
                u.TimePoint,
                u.TotalScore,
                u.SubmittedTime
            })
            .ToListAsync();

        var sdByScale = fullSample
            .GroupBy(u => u.ScaleId)
            .ToDictionary(
                g => g.Key,
                g => XyPsychometrics.SampleStandardDeviation(g.Select(x => (double)x.TotalScore).ToList()));

        // 基线：仅需当前页被试的 T0（可从全量样本取，仍与分页无关）
        var baselines = fullSample
            .Where(u => u.TimePoint == XyScaleTimePointEnum.T0 && pageParticipantIds.Contains(u.ParticipantId))
            .GroupBy(u => (u.ParticipantId, u.ScaleId))
            .ToDictionary(
                g => g.Key,
                g => (double)g.OrderBy(x => x.SubmittedTime).First().TotalScore);

        // 量表级 α：优先 T0 题项矩阵，不足 2 人则用全时点
        var alphaByScale = await ComputeCronbachAlphaByScaleAsync(fullSample.Select(u => (u.Id, u.ScaleId, u.TimePoint)).ToList());

        foreach (var item in list)
        {
            sdByScale.TryGetValue(item.ScaleId, out var sd);
            alphaByScale.TryGetValue(item.ScaleId, out var alpha);
            double? baseline = baselines.TryGetValue((item.ParticipantId, item.ScaleId), out var pre) ? pre : null;

            // T0 行也回填 α/SD（便于科研浏览）；RCI/MCID 仅非 T0 且有基线时计算
            var ann = XyPsychometrics.AnnotateResponse(
                postScore: (double)item.TotalScore,
                baselineScore: item.TimePoint == XyScaleTimePointEnum.T0 ? null : baseline,
                sampleSd: sd,
                cronbachAlpha: alpha,
                lowerIsBetter: true);

            item.CronbachAlpha = ann.CronbachAlpha;
            item.ReliabilityUsed = ann.ReliabilityUsed;
            item.SampleSd = ann.SampleSd;
            if (ann.BaselineScore.HasValue)
            {
                item.BaselineScore = (decimal)ann.BaselineScore.Value;
                item.ReliableChangeIndex = ann.ReliableChangeIndex;
                item.ReliableChangeCategory = ann.ReliableChangeCategory;
                item.ReliableChangeLabel = ann.ReliableChangeLabel;
                item.ReliableChangeDirection = ann.ReliableChangeDirection;
                item.McidThreshold = ann.McidThreshold;
                item.MeetsMcid = ann.MeetsMcid;
            }
        }
    }

    /// <summary>
    /// 按量表构建被试×题目得分矩阵并计算 α（优先 T0；不足则全时点）。
    /// </summary>
    private async Task<Dictionary<long, double?>> ComputeCronbachAlphaByScaleAsync(
        List<(long Id, long ScaleId, XyScaleTimePointEnum TimePoint)> responses)
    {
        var result = new Dictionary<long, double?>();
        if (responses.Count == 0) return result;

        // 先收集所有量表待计算答卷 Id，单次批量查库并按 ResponseId 建索引，消除按量表 N+1 查询与 O(N×M) 内层扫描
        var idsByScale = new Dictionary<long, List<long>>();
        var allResponseIds = new HashSet<long>();
        foreach (var scaleGroup in responses.GroupBy(u => u.ScaleId))
        {
            var t0Ids = scaleGroup.Where(u => u.TimePoint == XyScaleTimePointEnum.T0).Select(u => u.Id).ToList();
            var ids = t0Ids.Count >= 2 ? t0Ids : scaleGroup.Select(u => u.Id).ToList();
            if (ids.Count < 2)
            {
                result[scaleGroup.Key] = null;
                continue;
            }
            idsByScale[scaleGroup.Key] = ids;
            foreach (var id in ids) allResponseIds.Add(id);
        }

        if (allResponseIds.Count == 0) return result;

        var idList = allResponseIds.ToList();
        var allAnswers = await _scaleAnswerRep.AsQueryable()
            .Where(u => idList.Contains(u.ResponseId))
            .Select(u => new { u.ResponseId, u.QuestionId, u.Score })
            .ToListAsync();
        var answersByResponse = allAnswers.ToLookup(u => u.ResponseId);

        foreach (var (scaleId, ids) in idsByScale)
        {
            var questionOrder = ids
                .SelectMany(id => answersByResponse[id])
                .Select(u => u.QuestionId)
                .Distinct()
                .OrderBy(u => u)
                .ToList();
            if (questionOrder.Count < 2)
            {
                result[scaleId] = null;
                continue;
            }

            var matrix = new List<IReadOnlyList<double>>(ids.Count);
            foreach (var responseId in ids)
            {
                var byQ = answersByResponse[responseId].ToDictionary(u => u.QuestionId, u => (double)u.Score);
                if (questionOrder.Any(q => !byQ.ContainsKey(q)))
                    continue; // 跳过未完成全题的答卷
                matrix.Add(questionOrder.Select(q => byQ[q]).ToList());
            }

            result[scaleId] = XyPsychometrics.TryCronbachAlpha(matrix);
        }

        return result;
    }

    /// <summary>
    /// 获取某张量表答卷内每一道题的答案及单项得分。
    /// 仅限 ResearchManager 或更高权限角色读取，杜绝实验信息泄露。
    /// </summary>
    /// <param name="id">量表答卷 ResponseId</param>
    /// <returns>题目得分及作答列表</returns>
    [HttpGet("scale/response/{id:long}/answers"), DisplayName("心忆轻训量表答案明细")]
    [XyAuthorize(XyRole.ResearchManager)]
    public async Task<List<XyResearchScaleAnswerOutput>> ScaleAnswers(long id)
    {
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

        await WriteAudit("ResearchScaleAnswerRead", participant.ProjectId,
            string.Format("读取量表答案明细：ResponseId={0}, Count={1}", id, rows.Count), participant.Id);
        return rows;
    }

    /// <summary>
    /// 对科研项目执行一键锁库操作。
    /// 锁库后项目数据处于只读归档状态，任何修改均被拒绝。
    /// </summary>
    /// <remarks>
    /// 🔒 锁库流程：
    /// 1. 校验项目可写（未锁库）
    /// 2. 检查数据完整率（IsLockReady）
    /// 3. 生成数据一致性哈希指纹（SHA256）
    /// 4. 创建 XyDataLock 记录
    /// 5. 写入审计日志
    /// 
    /// 哈希指纹的计算不包含锁库时间，确保同一数据快照的可复验性。
    /// </remarks>
    /// <param name="input">锁库输入，包含项目 Id 和锁库原因</param>
    /// <returns>数据指纹与锁库状态详情</returns>
    [HttpPost("data-lock"), DisplayName("心忆轻训数据锁库")]
    [XyAuthorize(XyRole.ResearchManager)]
    public async Task<object> DataLock(XyDataLockInput input)
    {
        var gate = ProjectLocks[HashCode.Combine(input.ProjectId) & 0x3F];
        await gate.WaitAsync();
        try
        {
            return await DataLockCore(input);
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task<object> DataLockCore(XyDataLockInput input)
    {
        await EnsureResearchProjectAccess(input.ProjectId);

        // 防止重复锁库
        if (await _lockRep.IsAnyAsync(u => u.ProjectId == input.ProjectId && u.IsLocked))
            throw Oops.Oh("该项目已经锁库");

        if (string.IsNullOrWhiteSpace(input.LockReason)) throw Oops.Oh("锁库原因不能为空");

        // 先计算完整率，不满足条件时拒绝锁库
        var integrity = await DataIntegrity(input.ProjectId);
        if (!integrity.IsLockReady)
            throw Oops.Oh($"数据完整率检查未通过，不能锁库：{string.Join("；", integrity.Issues)}");

        var sessionCount = await _sessionRep.AsQueryable().Where(u => u.ProjectId == input.ProjectId).CountAsync();
        var participantCount = integrity.ParticipantCount;

        // 生成防篡改的数据一致性指纹（SHA256）
        // 锁库时间不进入 Hash，确保同一数据快照可复验
        var hashPayload = JsonSerializer.Serialize(new
        {
            input.ProjectId,
            participantCount,
            sessionCount,
            integrity.TrialCount,
            integrity.ValidTrialCount,
            integrity.ScaleResponseCount,
            integrity.IsLockReady,
            Issues = integrity.Issues.OrderBy(u => u).ToList()
        });
        var hash = XyHash.Sha256(hashPayload);

        var entity = new XyDataLock
        {
            ProjectId = input.ProjectId,
            LockVersion = DateTime.Now.ToString("yyyyMMddHHmmss"),
            HashSha256 = hash,
            LockReason = input.LockReason
        };
        var newEntity = await _lockRep.AsInsertable(entity).ExecuteReturnEntityAsync();

        await WriteAudit("DataLock", input.ProjectId,
            string.Format("数据锁库：{0}，Hash={1}，完整率={2}", input.LockReason, hash, integrity.DataCompletenessRate));
        return new { projectId = input.ProjectId, dataLockId = newEntity.Id, dataHashSha256 = hash, status = "Locked" };
    }

    /// <summary>
    /// 阶段变迁状态守卫：校验切换的目标被试状态是否合法。
    /// 对于退出、失访或冻结等关键状态，强制要求填写操作原因。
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

        // 强制合规约束：失访、退出等严重事件必须在备注中记录原因
        if ((status == XyParticipantStatusEnum.Withdrawn || status == XyParticipantStatusEnum.Lost || status == XyParticipantStatusEnum.Frozen)
            && string.IsNullOrWhiteSpace(remark))
            throw Oops.Oh("退出、失访或冻结被试必须填写原因");
    }

    /// <summary>
    /// 数据完整率纯计算函数。
    /// 知情同意、RCT 分组、T0 基线测评、训练完成是全员必须项，
    /// 监护人授权仅对未成年人计算。
    /// </summary>
    /// <remarks>
    /// 📘 纯函数：
    /// 无副作用、不依赖外部状态、输入相同则输出相同。
    /// 该函数在 Domain/ 纯函数体系之外，但仍保持无副作用特性，可单元测试。
    /// </remarks>
    private static decimal CalculateDataCompletenessRate(XyResearchDataIntegrityOutput data)
    {
        if (data.ParticipantCount <= 0) return 0;

        // 分母 = 所有被试的必选项数量（4项）+ 未成年人的监护授权项
        var required = data.ParticipantCount * 4 + data.GuardianRequiredCount;
        if (required <= 0) return 0;

        // 分子 = 已完成项的总和
        var completed = data.ConsentCompletedCount
            + data.RctAssignedCount
            + data.T0CompletedCount
            + data.TrainingFinishedParticipants
            + data.GuardianCompletedCount;

        return Math.Round(completed * 1m / required, 4);
    }

    /// <summary>
    /// 构建锁库前数据完整性问题列表的纯函数。
    /// 将所有不满足条件的问题汇总，供用户逐条处理。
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
}
