using System.ComponentModel;
using Furion.DatabaseAccessor;
using Furion.FriendlyException;
using Microsoft.AspNetCore.Http;

namespace Admin.NET.Application;

/// <summary>
/// 心忆轻训合规端服务。
/// 面向学术伦理审查委员会、数据保护官(DPO)以及科研 PI，提供受试者个人数据主权生命周期请求审批、
/// 科研数据导出审批、下载历史操作日志核对审计及知情同意签署链一致性审计等合规风控。
/// 科研端数据访问方法（DataLockPage, SessionPage, Trials 等）已移至 ResearchAppService.cs。
/// </summary>
[ApiDescriptionSettings("心忆轻训合规端", Name = "XyCompliance", Order = 105)]
[Route("api/xinyi/compliance")]
[Authorize]
[XyAuthorize(XyRole.Compliance)]
public class ComplianceAppService : IDynamicApiController, ITransient
{
    private readonly UserManager _userManager;
    private readonly XyAccessGuard _accessGuard;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly SqlSugarRepository<XyProject> _projectRep;
    private readonly SqlSugarRepository<XyProjectMember> _projectMemberRep;
    private readonly SqlSugarRepository<SysUser> _sysUserRep;
    private readonly SqlSugarRepository<XyParticipant> _participantRep;
    private readonly SqlSugarRepository<XyTrainingPlan> _trainingPlanRep;
    private readonly SqlSugarRepository<XyDataRequest> _dataRequestRep;
    private readonly SqlSugarRepository<XyExportJob> _exportRep;
    private readonly SqlSugarRepository<XyExportDownloadLog> _downloadLogRep;
    private readonly SqlSugarRepository<XyAuditEvent> _auditRep;
    private readonly SqlSugarRepository<XyConsentRecord> _consentRecordRep;
    private readonly SqlSugarRepository<XyGuardianConsent> _guardianConsentRep;
    private readonly SqlSugarRepository<XyRiskAlert> _riskAlertRep;
    private readonly SqlSugarRepository<XyDataLock> _dataLockRep;

    public ComplianceAppService(
        UserManager userManager,
        XyAccessGuard accessGuard,
        IHttpContextAccessor httpContextAccessor,
        SqlSugarRepository<XyProject> projectRep,
        SqlSugarRepository<XyProjectMember> projectMemberRep,
        SqlSugarRepository<SysUser> sysUserRep,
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
        _httpContextAccessor = httpContextAccessor;
        _projectRep = projectRep;
        _projectMemberRep = projectMemberRep;
        _sysUserRep = sysUserRep;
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

    // ============================================================================
    // 合规端数据主权与审计方法（api/xinyi/compliance 路由前缀）
    // ============================================================================

    [HttpPost("data-request/page"), DisplayName("心忆轻训数据申请分页")]
    public async Task<SqlSugarPagedList<XyComplianceDataRequestOutput>> DataRequestPage(XyPageInput input)
    {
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

        foreach (var item in page.Items) item.ParticipantNo = XyDataMasker.MaskCode(item.ParticipantNo);

        await WriteComplianceAudit("ComplianceDataRequestRead", input.ParticipantId, null, $"合规数据申请分页读取：Page={input.Page}, PageSize={input.PageSize}");
        return page;
    }

    [HttpPost("data-request/approve"), DisplayName("心忆轻训数据申请审批")]
    [UnitOfWork]
    public async Task ApproveDataRequest(XyApproveInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Remark)) throw Oops.Oh("审批意见不能为空");

        var entity = await _dataRequestRep.GetByIdAsync(input.Id) ?? throw Oops.Oh("数据申请不存在");
        var participant = await EnsureComplianceParticipantAccess(entity.ParticipantId);

        entity.Status = input.Approved ? XyReviewStatusEnum.Processing : XyReviewStatusEnum.Rejected;
        await _dataRequestRep.AsUpdateable(entity).UpdateColumns(u => u.Status).ExecuteCommandAsync();

        if (input.Approved)
            await ExecuteApprovedDataRequest(entity, participant, input.Remark);

        await WriteComplianceAudit("DataRequestApprove", entity.ParticipantId, participant.ProjectId, $"数据申请{(input.Approved ? "通过" : "拒绝")}：{input.Remark}");
    }

    [HttpPost("export/page"), DisplayName("心忆轻训导出申请分页")]
    public async Task<SqlSugarPagedList<XyComplianceExportJobOutput>> ExportPage(XyPageInput input)
    {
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
                FileUrl = string.IsNullOrWhiteSpace(u.FileUrl) ? null : "ready",
                CreateTime = u.CreateTime
            })
            .ToPagedListAsync(input.Page, input.PageSize);

        await WriteComplianceAudit("ComplianceExportRead", null, input.ProjectId, $"合规导出申请分页读取：Page={input.Page}, PageSize={input.PageSize}");
        return page;
    }

    [HttpPost("export/approve"), DisplayName("心忆轻训导出审批")]
    public async Task ApproveExport(XyApproveInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Remark)) throw Oops.Oh("审批意见不能为空");

        var entity = await _exportRep.GetByIdAsync(input.Id) ?? throw Oops.Oh("导出申请不存在");
        await EnsureComplianceProjectAccess(entity.ProjectId);

        // 审批通过置 Approved（排队态）：Worker 以条件更新原子领取后才转 Processing，
        // 避免多实例同时读到 Processing 任务重复生成（审阅报告 P1-4）。
        entity.Status = input.Approved ? XyReviewStatusEnum.Approved : XyReviewStatusEnum.Rejected;

        await _exportRep.AsUpdateable(entity).UpdateColumns(u => u.Status).ExecuteCommandAsync();
        await WriteComplianceAudit("ExportApprove", null, entity.ProjectId, $"导出申请{(input.Approved ? "通过" : "拒绝")}：{input.Remark}");
    }

    [HttpPost("download-log"), DisplayName("心忆轻训记录导出下载")]
    public async Task LogExportDownload(XyLogDownloadInput input)
    {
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
            IpAddress = ResolveClientIp()
        });
        await WriteComplianceAudit("ExportDownload", null, exportJob.ProjectId, $"记录导出下载：ExportJobId={input.ExportJobId}");
    }

    [HttpGet("export/download/{id:long}"), DisplayName("心忆轻训合规导出下载")]
    public async Task<FileResult> DownloadExport(long id)
    {

        var exportJob = await _exportRep.GetByIdAsync(id) ?? throw Oops.Oh("导出任务不存在");
        await EnsureComplianceProjectAccess(exportJob.ProjectId);
        AssertExportDownloadable(exportJob);

        var download = await ReadExportForDownload(exportJob);

        await _downloadLogRep.InsertAsync(new XyExportDownloadLog
        {
            ExportJobId = id,
            DownloadUserId = _userManager.UserId,
            DownloadTime = DateTime.Now,
            IpAddress = ResolveClientIp()
        });
        await WriteComplianceAudit("ExportDownload", null, exportJob.ProjectId, $"合规端下载导出文件：ExportJobId={id}");

        return new FileContentResult(download.Content, download.ContentType) { FileDownloadName = download.FileName };
    }

    [HttpPost("download-log/page"), DisplayName("心忆轻训下载日志分页")]
    public async Task<SqlSugarPagedList<XyComplianceDownloadLogOutput>> DownloadLogPage(XyPageInput input)
    {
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

        foreach (var item in page.Items) item.IpAddress = XyDataMasker.MaskIp(item.IpAddress);

        await WriteComplianceAudit("ComplianceDownloadLogRead", null, input.ProjectId, $"下载日志分页读取：Page={input.Page}, PageSize={input.PageSize}");
        return page;
    }

    [HttpPost("audit/page"), DisplayName("心忆轻训操作审计分页")]
    public async Task<SqlSugarPagedList<XyComplianceAuditEventOutput>> AuditPage(XyPageInput input)
    {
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

        foreach (var item in page.Items) item.PayloadSummary = XyDataMasker.JsonSummary(item.PayloadSummary);

        await WriteComplianceAudit("ComplianceAuditRead", input.ParticipantId, input.ProjectId, $"操作审计分页读取：Page={input.Page}, PageSize={input.PageSize}");
        return page;
    }

    [HttpPost("consent/page"), DisplayName("心忆轻训知情同意记录分页")]
    public async Task<SqlSugarPagedList<XyComplianceConsentRecordOutput>> ConsentPage(XyPageInput input)
    {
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
            item.SignatureHash = XyDataMasker.MaskCode(item.SignatureHash);
        }

        await WriteComplianceAudit("ComplianceConsentRead", input.ParticipantId, null, $"知情同意记录分页读取：Page={input.Page}, PageSize={input.PageSize}");
        return page;
    }

    [HttpPost("guardian-consent/page"), DisplayName("心忆轻训家长授权分页")]
    public async Task<SqlSugarPagedList<XyComplianceGuardianConsentOutput>> GuardianConsentPage(XyPageInput input)
    {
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
            item.GuardianName = XyDataMasker.MaskName(item.GuardianName);
        }

        await WriteComplianceAudit("ComplianceGuardianConsentRead", input.ParticipantId, null, $"家长授权记录分页读取：Page={input.Page}, PageSize={input.PageSize}");
        return page;
    }

    [HttpPost("risk-audit/page"), DisplayName("心忆轻训风险处理审计分页")]
    public async Task<SqlSugarPagedList<XyComplianceRiskAuditOutput>> RiskAuditPage(XyPageInput input)
    {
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

        await WriteComplianceAudit("ComplianceRiskAuditRead", input.ParticipantId, null, $"风险审计分页读取：Page={input.Page}, PageSize={input.PageSize}");
        return page;
    }

    [HttpPost("data-lock/page"), DisplayName("心忆轻训数据锁库审计分页")]
    public async Task<SqlSugarPagedList<XyComplianceDataLockOutput>> DataLockPage(XyPageInput input)
    {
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

        await WriteComplianceAudit("ComplianceDataLockRead", null, input.ProjectId, $"锁库审计分页读取：Page={input.Page}, PageSize={input.PageSize}");
        return page;
    }

    // ============================================================================
    // 私有辅助方法
    // ============================================================================

    private async Task ExecuteApprovedDataRequest(XyDataRequest request, XyParticipant participant, string remark)
    {
        switch (request.RequestType)
        {
            case XyDataRequestTypeEnum.Export:
                await _exportRep.InsertAsync(new XyExportJob
                {
                    ProjectId = participant.ProjectId,
                    DatasetType = $"PersonalData:{participant.Id}",
                    ApplyReason = $"个人数据导出申请 RequestId={request.Id}; Remark={remark}",
                    Status = XyReviewStatusEnum.Approved
                });
                await WriteComplianceAudit("DataRequestExportQueued", participant.Id, participant.ProjectId,
                    $"个人数据导出申请已进入生成队列：RequestId={request.Id}, Remark={remark}");
                break;

            case XyDataRequestTypeEnum.Delete:
                await AnonymizeParticipant(participant);
                request.Status = XyReviewStatusEnum.Completed;
                await _dataRequestRep.AsUpdateable(request).UpdateColumns(u => u.Status).ExecuteCommandAsync();
                await WriteComplianceAudit("DataRequestDeleteAnonymized", participant.Id, participant.ProjectId,
                    $"个人数据删除申请已完成去标识化：RequestId={request.Id}, Remark={remark}");
                break;

            case XyDataRequestTypeEnum.Withdraw:
                participant.Status = XyParticipantStatusEnum.Withdrawn;
                participant.ConsentStatus = XyConsentStatusEnum.Withdrawn;
                await _participantRep.AsUpdateable(participant).UpdateColumns(u => new { u.Status, u.ConsentStatus }).ExecuteCommandAsync();
                await _trainingPlanRep.AsUpdateable()
                    .SetColumns(u => u.IsEnabled == false)
                    .Where(u => u.ParticipantId == participant.Id)
                    .ExecuteCommandAsync();
                request.Status = XyReviewStatusEnum.Completed;
                await _dataRequestRep.AsUpdateable(request).UpdateColumns(u => u.Status).ExecuteCommandAsync();
                await WriteComplianceAudit("DataRequestWithdrawEffective", participant.Id, participant.ProjectId,
                    $"退出研究申请已生效并停用个人训练计划：RequestId={request.Id}, Remark={remark}");
                break;

            default:
                throw Oops.Oh("不支持的数据申请类型");
        }
    }

    private async Task AnonymizeParticipant(XyParticipant participant)
    {
        var anonymousCode = $"ANON-{participant.ProjectId}-{Guid.NewGuid():N}";
        var originalUserId = participant.UserId;

        participant.UserId = 0;
        participant.ParticipantNo = anonymousCode;
        participant.GradeName = string.Empty;
        participant.Gender = string.Empty;
        participant.AgeRange = string.Empty;
        participant.ConsentStatus = XyConsentStatusEnum.Withdrawn;
        participant.GuardianConsentStatus = XyConsentStatusEnum.Withdrawn;
        participant.RctGroupId = null;
        participant.RiskLevel = XyRiskLevelEnum.Green;
        participant.Status = XyParticipantStatusEnum.Withdrawn;

        await _participantRep.AsUpdateable(participant)
            .UpdateColumns(u => new
            {
                u.UserId,
                u.ParticipantNo,
                u.GradeName,
                u.Gender,
                u.AgeRange,
                u.ConsentStatus,
                u.GuardianConsentStatus,
                u.RctGroupId,
                u.RiskLevel,
                u.Status
            })
            .ExecuteCommandAsync();

        await _trainingPlanRep.AsUpdateable()
            .SetColumns(u => u.IsEnabled == false)
            .Where(u => u.ParticipantId == participant.Id)
            .ExecuteCommandAsync();

        if (originalUserId <= 0) return;

        await _sysUserRep.AsUpdateable()
            .SetColumns(u => u.RealName == anonymousCode)
            .SetColumns(u => u.NickName == anonymousCode)
            .SetColumns(u => u.Phone == null)
            .SetColumns(u => u.IdCardNum == null)
            .SetColumns(u => u.Email == null)
            .SetColumns(u => u.Address == null)
            .SetColumns(u => u.EmergencyContact == null)
            .SetColumns(u => u.EmergencyPhone == null)
            .SetColumns(u => u.EmergencyAddress == null)
            .SetColumns(u => u.Status == StatusEnum.Disable)
            .Where(u => u.Id == originalUserId)
            .ExecuteCommandAsync();
    }

    private string ResolveClientIp()
    {
        var httpContext = _httpContextAccessor.HttpContext;
        var forwardedFor = httpContext?.Request.Headers["X-Forwarded-For"].FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(forwardedFor))
            return forwardedFor.Split(',')[0].Trim();

        return httpContext?.Connection.RemoteIpAddress?.ToString() ?? string.Empty;
    }

    private async Task<List<long>?> GetComplianceProjectIds()
    {
        if (await _accessGuard.HasAnyRole([XyResearchAccessPolicy.SystemAdminRoleCode, XyResearchAccessPolicy.ComplianceOfficerRoleCode])) return null;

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

    private async Task EnsureComplianceProjectAccess(long projectId)
    {
        var projectIds = await GetComplianceProjectIds();
        if (projectIds != null && !projectIds.Contains(projectId)) throw Oops.Oh("无该项目合规数据访问权限");
    }

    private async Task<XyParticipant> EnsureComplianceParticipantAccess(long participantId)
    {
        var participant = await _participantRep.GetByIdAsync(participantId) ?? throw Oops.Oh("被试不存在");
        await EnsureComplianceProjectAccess(participant.ProjectId);
        return participant;
    }

    private static void AssertExportDownloadable(XyExportJob exportJob)
    {
        if (exportJob.Status != XyReviewStatusEnum.Completed || string.IsNullOrWhiteSpace(exportJob.FileUrl))
            throw Oops.Oh("导出任务尚未生成完成，不能下载");
        if (exportJob.ExpireTime.HasValue && exportJob.ExpireTime.Value < DateTime.Now)
            throw Oops.Oh("导出文件已过期，请重新申请");
    }

    private static async Task<XyExportDownloadFile> ReadExportForDownload(XyExportJob exportJob)
    {
        try
        {
            // XYENC2 必须用写入时的同一 AAD 验签；XYENC1 遗留文件由解密层忽略 AAD
            return await XyExportFileStore.ReadForDownloadAsync(
                exportJob.FileUrl, CancellationToken.None, XyExportJobWorker.BuildAssociatedData(exportJob));
        }
        catch (FileNotFoundException)
        {
            throw Oops.Oh("导出文件不存在或已清理，请重新申请");
        }
        catch (Exception)
        {
            throw Oops.Oh("导出文件不可读取，请联系管理员复核");
        }
    }

    private Task WriteComplianceAudit(string action, long? participantId, long? projectId, string summary)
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
