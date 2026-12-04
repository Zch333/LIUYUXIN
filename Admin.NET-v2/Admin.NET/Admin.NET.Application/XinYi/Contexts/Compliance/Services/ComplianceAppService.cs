using Admin.NET.Core.Service;
using System.ComponentModel;
using Furion.DatabaseAccessor;
using Furion.FriendlyException;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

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
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly SysCacheService _sysCacheService;
    private readonly SysOnlineUserService _sysOnlineUserService;
    private readonly ILogger<ComplianceAppService> _logger;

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
        SqlSugarRepository<XyDataLock> dataLockRep,
        IServiceScopeFactory scopeFactory,
        SysCacheService sysCacheService,
        SysOnlineUserService sysOnlineUserService,
        ILogger<ComplianceAppService> logger)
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
        _scopeFactory = scopeFactory;
        _sysCacheService = sysCacheService;
        _sysOnlineUserService = sysOnlineUserService;
        _logger = logger;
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
        // 审批意见必填：合规要求审批必须留下书面理由
        if (string.IsNullOrWhiteSpace(input.Remark)) throw Oops.Oh("审批意见不能为空");

        // 查询数据申请记录：不存在则 Fail Fast
        var entity = await _dataRequestRep.GetByIdAsync(input.Id) ?? throw Oops.Oh("数据申请不存在");
        // 合规访问校验：确保当前用户有权访问该被试的数据（ABAC 数据范围控制）
        var participant = await EnsureComplianceParticipantAccess(entity.ParticipantId);
        // 状态机校验：只有 Pending 状态的申请才能审批
        if (!XyReviewStateMachine.IsApprovable(entity.Status)) throw Oops.Oh("数据申请已审批，不能重复审批");

        // 审阅报告 P1-3：审批状态转换必须是带旧状态条件的数据库 CAS
        // 并发/重入下仅一个请求能完成 Pending→目标态 转换
        // 副作用动作（导出/删除/退出）不会重复执行
        var target = XyReviewStateMachine.ResolveDataRequestApprovalTarget(input.Approved);
        var reviewTime = DateTime.Now;
        // CAS 更新：只更新 Status == Pending 的记录，防止并发重复审批
        // affected != 1 说明状态已被其他请求改变（并发冲突）
        var affected = await _dataRequestRep.AsUpdateable()
            .SetColumns(u => new XyDataRequest
            {
                Status = target,
                ReviewUserId = _userManager.UserId,
                ReviewTime = reviewTime,
                ReviewRemark = input.Remark
            })
            .Where(u => u.Id == input.Id && u.Status == XyReviewStatusEnum.Pending)
            .ExecuteCommandAsync();
        if (affected != 1) throw Oops.Oh("数据申请状态已变化，不能重复审批");

        // 审批通过时执行对应的副作用动作（导出/删除/退出）
        if (input.Approved)
        {
            entity.Status = target;
            await ExecuteApprovedDataRequest(entity, participant, input.Remark);
        }

        // 写入合规审计日志：记录审批行为（合规要求）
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
                CreateTime = u.CreateTime,
                Purpose = u.Purpose,
                ReviewUserId = u.ReviewUserId,
                ReviewTime = u.ReviewTime,
                ReviewRemark = u.ReviewRemark
            })
            .ToPagedListAsync(input.Page, input.PageSize);

        // 审阅报告 P1-5：可下载状态由服务端权威裁决（完成态 + 文件就绪 + 未过期），
        // 前端不再自行用状态码+文件字段拼凑（与 AssertExportDownloadable 语义保持一致）。
        var now = DateTime.Now;
        foreach (var item in page.Items)
            item.CanDownload = item.Status == XyReviewStatusEnum.Completed
                && !string.IsNullOrWhiteSpace(item.FileUrl)
                && (item.ExpireTime == null || item.ExpireTime > now);

        await WriteComplianceAudit("ComplianceExportRead", null, input.ProjectId, $"合规导出申请分页读取：Page={input.Page}, PageSize={input.PageSize}");
        return page;
    }

    [HttpPost("export/approve"), DisplayName("心忆轻训导出审批")]
    [UnitOfWork]
    public async Task ApproveExport(XyApproveInput input)
    {
        // 审批意见必填：合规要求审批必须留下书面理由
        if (string.IsNullOrWhiteSpace(input.Remark)) throw Oops.Oh("审批意见不能为空");

        // 查询导出申请记录：不存在则 Fail Fast
        var entity = await _exportRep.GetByIdAsync(input.Id) ?? throw Oops.Oh("导出申请不存在");
        // 合规访问校验：确保当前用户有权访问该项目的数据（ABAC 数据范围控制）
        await EnsureComplianceProjectAccess(entity.ProjectId);
        // 状态机校验：只有 Pending 状态的申请才能审批
        if (!XyReviewStateMachine.IsApprovable(entity.Status)) throw Oops.Oh("导出申请已审批，不能重复审批");

        // 审阅报告 P1-3：审批状态转换必须是带旧状态条件的数据库 CAS
        // 无此前置条件时 Completed→Approved 会让 Worker 重复生成、Rejected→Approved 可回退审批结论
        // 审批通过置 Approved（排队态）：Worker 以条件更新原子领取后才转 Processing
        var target = XyReviewStateMachine.ResolveExportApprovalTarget(input.Approved);
        var reviewTime = DateTime.Now;
        // CAS 更新：只更新 Status == Pending 的记录，防止并发重复审批
        var affected = await _exportRep.AsUpdateable()
            .SetColumns(u => new XyExportJob
            {
                Status = target,
                ReviewUserId = _userManager.UserId,
                ReviewTime = reviewTime,
                ReviewRemark = input.Remark
            })
            .Where(u => u.Id == input.Id && u.Status == XyReviewStatusEnum.Pending)
            .ExecuteCommandAsync();
        if (affected != 1) throw Oops.Oh("导出申请状态已变化，不能重复审批");

        // 写入合规审计日志：记录审批行为（合规要求）
        await WriteComplianceAudit("ExportApprove", null, entity.ProjectId, $"导出申请{(input.Approved ? "通过" : "拒绝")}：{input.Remark}");
    }

    /// <summary>
    /// 兼容保留旧路由，但禁止客户端直接写权威下载审计。
    /// 权威记录只允许由真实下载路径在文件验签解密成功后追加。
    /// </summary>
    [HttpPost("download-log"), DisplayName("心忆轻训记录导出下载（已停用）")]
    public Task RejectStandaloneDownloadLog()
        => throw Oops.Oh("下载审计由实际文件下载自动记录，请直接使用导出下载功能");

    [HttpGet("export/download/{id:long}"), DisplayName("心忆轻训合规导出下载")]
    public async Task<FileResult> DownloadExport(long id)
    {
        // 查询导出任务记录：不存在则 Fail Fast
        var exportJob = await _exportRep.GetByIdAsync(id) ?? throw Oops.Oh("导出任务不存在");
        // 合规访问校验：确保当前用户有权下载该项目的导出文件（ABAC 数据范围控制）
        await EnsureComplianceProjectAccess(exportJob.ProjectId);
        // 断言导出任务可下载：完成态 + 文件就绪 + 未过期
        AssertExportDownloadable(exportJob);

        // 客户端断开连接时中止文件读取与解密（RequestAborted 贯穿下载链路）
        var requestAborted = _httpContextAccessor.HttpContext?.RequestAborted ?? CancellationToken.None;
        XyExportDownloadStream? download = null;
        XyExportDownloadLog? downloadLog = null;
        // 所有权转移标记：流已交给 FileStreamResult 管理，当前方法不再负责释放
        var ownershipTransferred = false;
        try
        {
            // 读取导出文件并验签解密：返回 XYENC3 分块解密流
            download = await ReadExportForDownload(exportJob, requestAborted);

            // 审阅报告 P0-2：验签通过只记 Started；终态 Completed/Aborted 由下载追踪流
            // 在流传输结束（读到 EOF / 中途关闭）时回写，客户端无法伪造"下载完成"
            // 这是关键的审计语义：Started 表示开始下载，Completed/Aborted 表示真正完成/中断
            downloadLog = await _downloadLogRep.AsInsertable(new XyExportDownloadLog
            {
                ExportJobId = id,
                DownloadUserId = _userManager.UserId,
                DownloadTime = DateTime.Now,
                IpAddress = ResolveClientIp(),
                Status = XyExportDownloadStatusEnum.Started
            }).ExecuteReturnEntityAsync();
            await WriteComplianceAudit("ExportDownload", null, exportJob.ProjectId, $"合规端下载导出文件：ExportJobId={id}");

            // 流式响应：XYENC3 分块边解密边下发，避免全量明文驻留内存（P1-OOM）
            // XyExportDownloadTrackingStream 包装解密流，在流关闭时自动回写审计终态
            var trackedContent = new XyExportDownloadTrackingStream(download.Content, downloadLog.Id, _scopeFactory, _logger);
            var result = new FileStreamResult(trackedContent, download.ContentType) { FileDownloadName = download.FileName };
            // 标记所有权已转移：FileStreamResult 会负责释放流资源
            ownershipTransferred = true;
            return result;
        }
        catch
        {
            // 在 ASP.NET 接管流之前发生异常时，必须由当前方法释放解密流并终结 Started。
            // 终结辅助方法自身只记录告警，绝不覆盖原始业务异常。
            if (!ownershipTransferred)
            {
                if (download is not null) await DisposeDownloadContentAsync(download);
                if (downloadLog is not null) await AbortDownloadLogAsync(downloadLog.Id);
            }

            throw;
        }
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
                IpAddress = u.IpAddress,
                Status = u.Status,
                CompletedTime = u.CompletedTime,
                TransferredBytes = u.TransferredBytes
            })
            .ToPagedListAsync(input.Page, input.PageSize);

        foreach (var item in page.Items) item.IpAddress = XyDataMasker.MaskIp(item.IpAddress);

        await WriteComplianceAudit("ComplianceDownloadLogRead", null, input.ProjectId, $"下载日志分页读取：Page={input.Page}, PageSize={input.PageSize}");
        return page;
    }

    [HttpPost("audit/page"), DisplayName("心忆轻训操作审计分页")]
    // 合规端操作审计分页：向合规官/系统管理员/项目 PI 提供全平台操作留痕查询，是事后审计核查的主入口
    public async Task<SqlSugarPagedList<XyComplianceAuditEventOutput>> AuditPage(XyPageInput input)
    {
        // 数据范围收缩：平台级角色返回 null 表示全局可见，项目 PI 仅能查看名下项目的审计事件
        var projectIds = await GetComplianceProjectIds();

        // 项目范围过滤是权限底线，先于业务条件生效，防止跨项目读取他组操作留痕
        var page = await _auditRep.AsQueryable()
            .WhereIF(projectIds != null, u => u.ProjectId.HasValue && projectIds.Contains(u.ProjectId.Value))
            // 项目/被试/关键词三级可选过滤：关键词同时命中动作名与摘要，便于按操作类型或对象快速定位
            .WhereIF(input.ProjectId.HasValue, u => u.ProjectId == input.ProjectId)
            .WhereIF(input.ParticipantId.HasValue, u => u.ParticipantId == input.ParticipantId)
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword), u => u.Action.Contains(input.Keyword) || u.Summary.Contains(input.Keyword))
            // 按事件时间倒序：最新留痕在前，符合审计追溯习惯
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

        // 载荷摘要可能包含手机号/被试编号等个人标识，输出前统一脱敏，避免合规端查询界面二次泄露
        foreach (var item in page.Items) item.PayloadSummary = XyDataMasker.JsonSummary(item.PayloadSummary);

        // 审计自我留痕：查阅审计记录本身即敏感操作，同样写入审计事件，防止"查审计"行为脱离监管
        await WriteComplianceAudit("ComplianceAuditRead", input.ParticipantId, input.ProjectId, $"操作审计分页读取：Page={input.Page}, PageSize={input.PageSize}");
        return page;
    }

    [HttpPost("consent/page"), DisplayName("心忆轻训知情同意记录分页")]
    // 知情同意记录分页：签署模板版本 + 签名哈希构成签署链证据，供伦理与合规核查"谁在何时签了哪个版本"
    public async Task<SqlSugarPagedList<XyComplianceConsentRecordOutput>> ConsentPage(XyPageInput input)
    {
        var projectIds = await GetComplianceProjectIds();

        // 关联被试表取被试编号；项目范围过滤以被试所属项目为锚，保证与数据范围口径一致
        var page = await _consentRecordRep.AsQueryable()
            .LeftJoin<XyParticipant>((u, p) => u.ParticipantId == p.Id)
            .WhereIF(projectIds != null, (u, p) => projectIds.Contains(p.ProjectId))
            // 按被试过滤签署记录，便于核查单个被试的完整同意链
            .WhereIF(input.ParticipantId.HasValue, (u, p) => u.ParticipantId == input.ParticipantId)
            // 按签署时间倒序：最近一次同意状态排前，反映当前有效的同意版本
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

        // 被试编号与签名哈希均为高敏标识：编号可反查真人，哈希可被离线字典攻击，输出前必须脱敏
        foreach (var item in page.Items)
        {
            item.ParticipantNo = XyDataMasker.MaskCode(item.ParticipantNo);
            item.SignatureHash = XyDataMasker.MaskCode(item.SignatureHash);
        }

        // 查阅同意记录属合规敏感操作，写入审计留痕
        await WriteComplianceAudit("ComplianceConsentRead", input.ParticipantId, null, $"知情同意记录分页读取：Page={input.Page}, PageSize={input.PageSize}");
        return page;
    }

    [HttpPost("guardian-consent/page"), DisplayName("心忆轻训家长授权分页")]
    // 家长授权分页：未成年被试须有监护人书面授权（文件引用存 MinIO），授权状态是数据合规准入的必要条件
    public async Task<SqlSugarPagedList<XyComplianceGuardianConsentOutput>> GuardianConsentPage(XyPageInput input)
    {
        var projectIds = await GetComplianceProjectIds();

        // 关联被试表取编号并按其所属项目过滤，保证监护人授权记录与项目数据范围对齐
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

        // 监护人姓名与被试编号均为个人标识，按 Masker 规则脱敏后再输出
        foreach (var item in page.Items)
        {
            item.ParticipantNo = XyDataMasker.MaskCode(item.ParticipantNo);
            item.GuardianName = XyDataMasker.MaskName(item.GuardianName);
        }

        // 家长授权属未成年人保护敏感记录，查阅行为写入审计留痕
        await WriteComplianceAudit("ComplianceGuardianConsentRead", input.ParticipantId, null, $"家长授权记录分页读取：Page={input.Page}, PageSize={input.PageSize}");
        return page;
    }

    [HttpPost("risk-audit/page"), DisplayName("心忆轻训风险处理审计分页")]
    // 风险处理审计分页：展示风险预警触发到处置的完整闭环（触发/处置时间成对留痕），处置时效本身是可审计项
    public async Task<SqlSugarPagedList<XyComplianceRiskAuditOutput>> RiskAuditPage(XyPageInput input)
    {
        var projectIds = await GetComplianceProjectIds();

        // 关联被试表取编号并按项目范围过滤；风险等级与触发原因不脱敏，供合规研判原始依据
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

        // 被试编号脱敏后再输出；风险等级/触发原因保留原文，是合规研判所需的核心证据
        foreach (var item in page.Items) item.ParticipantNo = XyDataMasker.MaskCode(item.ParticipantNo);

        // 风险数据属高敏范畴，查阅行为写入审计留痕
        await WriteComplianceAudit("ComplianceRiskAuditRead", input.ParticipantId, null, $"风险审计分页读取：Page={input.Page}, PageSize={input.PageSize}");
        return page;
    }

    [HttpPost("data-lock/page"), DisplayName("心忆轻训数据锁库审计分页")]
    // 锁库审计分页：锁库版本 + 全量哈希是锁库写保护的核心证据链——锁定后原始数据不可改，导出必须关联锁库版本溯源
    public async Task<SqlSugarPagedList<XyComplianceDataLockOutput>> DataLockPage(XyPageInput input)
    {
        var projectIds = await GetComplianceProjectIds();

        // 按项目范围过滤；哈希与锁库原因不做脱敏，是核验数据未被篡改的原始依据
        var page = await _dataLockRep.AsQueryable()
            .WhereIF(projectIds != null, u => projectIds.Contains(u.ProjectId))
            .WhereIF(input.ProjectId.HasValue, u => u.ProjectId == input.ProjectId)
            // 按创建时间倒序：最近一次锁库版本排前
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

        // 锁库记录属合规关键证据，查阅行为写入审计留痕
        await WriteComplianceAudit("ComplianceDataLockRead", null, input.ProjectId, $"锁库审计分页读取：Page={input.Page}, PageSize={input.PageSize}");
        return page;
    }

    // ============================================================================
    // 私有辅助方法
    // ============================================================================

    // 已批准数据申请的执行分发：按申请类型落地不同合规动作，每个分支都必须落审计留痕
    private async Task ExecuteApprovedDataRequest(XyDataRequest request, XyParticipant participant, string remark)
    {
        switch (request.RequestType)
        {
            case XyDataRequestTypeEnum.Export:
                // 审阅报告 review-2 P0-1：个人数据任务只能由已批准的数据请求内部创建，
                // 用途/来源/主体不可变字段显式落库，不再依赖 DatasetType 字符串前缀表达法律目的。
                // 由已批准的数据请求派生导出任务：状态直接置 Approved 继承审批结论，不再重复走人工审批
                await _exportRep.InsertAsync(new XyExportJob
                {
                    ProjectId = participant.ProjectId,
                    DatasetType = $"PersonalData:{participant.Id}",
                    Purpose = XyExportPurpose.SubjectAccessRequest,
                    Origin = XyExportOrigin.DataRequest,
                    DataRequestId = request.Id,
                    SubjectParticipantId = participant.Id,
                    ApplyReason = $"个人数据导出申请 RequestId={request.Id}; Remark={remark}",
                    Status = XyReviewStatusEnum.Approved
                });
                // 导出动作留痕：记录主体与项目，便于回溯"谁发起了本次个人数据导出"
                await WriteComplianceAudit("DataRequestExportQueued", participant.Id, participant.ProjectId,
                    $"个人数据导出申请已进入生成队列：RequestId={request.Id}, Remark={remark}");
                break;

            case XyDataRequestTypeEnum.Delete:
                // 审阅报告 P1-2：删除=按 XyErasurePolicy 逐表策略的"撤回直接身份绑定"，
                // 科研结果数据匿名保留、法定/审计记录最小化保留，不做物理删除暗示。
                // 擦除落地后申请流转为 Completed；擦除摘要统一由策略层生成，保证各调用点措辞一致
                await AnonymizeParticipant(participant);
                request.Status = XyReviewStatusEnum.Completed;
                await _dataRequestRep.AsUpdateable(request).UpdateColumns(u => u.Status).ExecuteCommandAsync();
                // 删除（匿名化）留痕：摘要由 ErasurePolicy 统一构建，是向监管证明"最小化保留"的书面证据
                await WriteComplianceAudit("DataRequestDeleteAnonymized", participant.Id, participant.ProjectId,
                    XyErasurePolicy.BuildDeletionAuditSummary(request.Id, remark));
                break;

            case XyDataRequestTypeEnum.Withdraw:
                // 退出研究状态流转：被试状态与同意状态同步撤回，退出后不再具备继续参与训练的法律基础
                participant.Status = XyParticipantStatusEnum.Withdrawn;
                participant.ConsentStatus = XyConsentStatusEnum.Withdrawn;
                await _participantRep.AsUpdateable(participant).UpdateColumns(u => new { u.Status, u.ConsentStatus }).ExecuteCommandAsync();
                // 停用个人训练计划：仅禁用不删除，保留历史训练数据供科研追溯
                await _trainingPlanRep.AsUpdateable()
                    .SetColumns(u => u.IsEnabled == false)
                    .Where(u => u.ParticipantId == participant.Id)
                    .ExecuteCommandAsync();
                request.Status = XyReviewStatusEnum.Completed;
                await _dataRequestRep.AsUpdateable(request).UpdateColumns(u => u.Status).ExecuteCommandAsync();
                // PIPL 撤回即生效：同步吊销在线会话并拉黑活跃 Token，杜绝僵尸会话窗口
                await RevokeActiveUserSessionAsync(participant.UserId, "PIPL-Withdraw");
                // 退出生效留痕：审计写明"已停用训练计划"，证明退出申请不仅改了状态位、连带停用了数据产生通道
                await WriteComplianceAudit("DataRequestWithdrawEffective", participant.Id, participant.ProjectId,
                    $"退出研究申请已生效并停用个人训练计划：RequestId={request.Id}, Remark={remark}");
                break;

            // 未知申请类型 Fail Fast：新增类型未接入执行分支时必须显式阻断，防止被静默漏处理
            default:
                throw Oops.Oh("不支持的数据申请类型");
        }
    }

    /// <summary>
    /// 按 XyErasurePolicy 逐表策略执行"撤回直接身份绑定"。
    /// 审阅报告 P1-2：此前遗漏 SchoolId/ClassId 准标识符与监护人授权记录，
    /// 现已纳入擦除范围；科研结果表（Session/Trial/量表/积分/预警）仅经 ParticipantId
    /// 串联，身份解绑后按 RetainAnonymized 策略匿名保留；审计/签署链按 RetainMinimal 保留。
    /// </summary>
    private async Task AnonymizeParticipant(XyParticipant participant)
    {
        // 匿名编码带项目前缀 + 随机段：同项目内无碰撞，且无法从编码反推原始身份
        var anonymousCode = $"ANON-{participant.ProjectId}-{Guid.NewGuid():N}";
        // 先留存账号绑定关系再覆盖：编号即将被匿名编码替换，后续擦除系统账号依赖此原始值
        var originalUserId = participant.UserId;

        // 撤回直接身份绑定：账号引用与编号立即脱钩，科研结果表仅靠 ParticipantId 串联、保持匿名可分析
        participant.UserId = 0;
        participant.ParticipantNo = anonymousCode;
        // 学校/班级/年级/性别/年龄段属准标识符：组合后可重识别个体，必须一并清零（审阅报告 P1-2 补齐项）
        participant.SchoolId = 0;
        participant.ClassId = 0;
        participant.GradeName = string.Empty;
        participant.Gender = string.Empty;
        participant.AgeRange = string.Empty;
        participant.ConsentStatus = XyConsentStatusEnum.Withdrawn;
        participant.GuardianConsentStatus = XyConsentStatusEnum.Withdrawn;
        // 分组引用置空并回落最低风险档：匿名化后不再参与分组比较与风险追踪
        participant.RctGroupId = null;
        participant.RiskLevel = XyRiskLevelEnum.Green;
        participant.Status = XyParticipantStatusEnum.Withdrawn;

        // 仅更新擦除字段白名单：锁定最小改动面，避免误触科研追溯所需的其他字段
        await _participantRep.AsUpdateable(participant)
            .UpdateColumns(u => new
            {
                u.UserId,
                u.ParticipantNo,
                u.SchoolId,
                u.ClassId,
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

        // 停用个人训练计划：身份解绑后不再产生新训练数据，禁用而非删除以保留历史轨迹
        await _trainingPlanRep.AsUpdateable()
            .SetColumns(u => u.IsEnabled == false)
            .Where(u => u.ParticipantId == participant.Id)
            .ExecuteCommandAsync();

        // 监护人授权记录：姓名与授权文件引用为直接标识符，擦除并撤回状态
        await _guardianConsentRep.AsUpdateable()
            .SetColumns(u => u.GuardianName == anonymousCode)
            .SetColumns(u => u.FileId == null)
            .SetColumns(u => u.Status == XyConsentStatusEnum.Withdrawn)
            .Where(u => u.ParticipantId == participant.Id)
            .ExecuteCommandAsync();

        // 边界条件：无账号绑定的导入型被试不存在系统账号记录，直接返回避免无效更新
        if (originalUserId <= 0) return;

        // 系统账号同步擦除：实名/昵称与全部联系方式、证件号清空，账号禁用以切断登录通道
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

        // PIPL 擦除即生效：立即拉黑活跃 Token 并强制在线连接下线
        await RevokeActiveUserSessionAsync(originalUserId, "PIPL-Delete");
    }

    private async Task RevokeActiveUserSessionAsync(long userId, string reason)
    {
        if (userId <= 0) return;
        _sysCacheService.Set($"{CacheConst.KeyBlacklist}{userId}", $"{reason}:{DateTime.UtcNow:O}");
        try
        {
            await _sysOnlineUserService.ForceOffline(userId);
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "PIPL 强制下线通知忽略（用户可能无活跃 SignalR 连接）：UserId={UserId}", userId);
        }
    }

    // 审计留痕用客户端 IP 溯源：IP 是下载日志的定位依据，必须取自服务端受信链路，客户端无法伪造
    private string ResolveClientIp()
    {
        // 🛡️ 审阅报告 P1-5：业务代码绝不直接信任 X-Forwarded-For 原始请求头（直连客户端可伪造）。
        // 只读取 ForwardedHeaders 中间件处理后的 Connection.RemoteIpAddress：
        // 中间件仅在直接对端是受信代理时才用转发头重写 RemoteIpAddress（Startup.cs UseForwardedHeaders），
        // 受信代理名单由 ForwardedHeaders:KnownProxies 配置收窄。
        return _httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString() ?? string.Empty;
    }

    // 合规数据范围守卫核心：平台级角色返回 null 表示不受项目限制；项目 PI 返回名下项目 ID 白名单
    private async Task<List<long>?> GetComplianceProjectIds()
    {
        // 系统管理员与合规官对全平台合规数据全局可见，null 即"不过滤"哨兵值
        if (await _accessGuard.HasAnyRole([XyResearchAccessPolicy.SystemAdminRoleCode, XyResearchAccessPolicy.ComplianceOfficerRoleCode])) return null;

        // PI 身份双重来源：项目负责人字段直查 + 项目成员表 xinyi_pi 角色，防止 PI 交接或多角色下漏掉项目范围
        var piProjectIds = await _projectRep.AsQueryable()
            .Where(u => u.PiUserId == _userManager.UserId)
            .Select(u => u.Id)
            .ToListAsync();

        var memberProjectIds = await _projectMemberRep.AsQueryable()
            .Where(u => u.UserId == _userManager.UserId && u.RoleCode == "xinyi_pi")
            .Select(u => u.ProjectId)
            .ToListAsync();

        // 两来源并集去重：任一来源命中即视为有权访问该项目的合规数据
        return piProjectIds.Concat(memberProjectIds).Distinct().ToList();
    }

    // 项目级合规访问校验：平台角色直接放行（null），项目角色越界即 Fail Fast，后续操作无需重复判断
    private async Task EnsureComplianceProjectAccess(long projectId)
    {
        var projectIds = await GetComplianceProjectIds();
        // 边界条件：仅当存在白名单（非平台角色）时才校验归属，白名单不含目标项目即越权拒止
        if (projectIds != null && !projectIds.Contains(projectId)) throw Oops.Oh("无该项目合规数据访问权限");
    }

    // 被试级合规访问校验：先确认存在性，再按被试所属项目校验数据范围，阻断跨项目枚举被试
    private async Task<XyParticipant> EnsureComplianceParticipantAccess(long participantId)
    {
        var participant = await _participantRep.GetByIdAsync(participantId) ?? throw Oops.Oh("被试不存在");
        // 复用项目级校验：统一的数据范围闸口，避免各调用点自行实现导致口径不一致
        await EnsureComplianceProjectAccess(participant.ProjectId);
        return participant;
    }

    // 下载前置校验（不变量）：导出必须处于 Completed 且文件就位才可下载，是验签与审计前的最后一道业务闸口
    private static void AssertExportDownloadable(XyExportJob exportJob)
    {
        // 状态与文件双重校验：任一不满足即拒止，防止下载未生成或已被清理的文件
        if (exportJob.Status != XyReviewStatusEnum.Completed || string.IsNullOrWhiteSpace(exportJob.FileUrl))
            throw Oops.Oh("导出任务尚未生成完成，不能下载");
        // 有效期边界：过期文件须重新申请，符合"导出数据限期可获取"的最小化留存原则
        if (exportJob.ExpireTime.HasValue && exportJob.ExpireTime.Value < DateTime.Now)
            throw Oops.Oh("导出文件已过期，请重新申请");
    }

    private static async Task<XyExportDownloadStream> ReadExportForDownload(XyExportJob exportJob, CancellationToken cancellationToken)
    {
        try
        {
            // XYENC3/XYENC2 必须用写入时的同一 AAD 验签；XYENC1 遗留文件由解密层忽略 AAD。
            // XYENC3 先全量验签（pre-verify）再返回流式解密句柄，保证"验签成功才记下载审计"的语义不变。
            return await XyExportFileStore.OpenVerifiedDownloadAsync(
                exportJob.FileUrl, cancellationToken, XyExportJobWorker.BuildAssociatedData(exportJob));
        }
        // 文件缺失：统一业务话术，不暴露实际存储路径与内部目录结构
        catch (FileNotFoundException)
        {
            throw Oops.Oh("导出文件不存在或已清理，请重新申请");
        }
        // 客户端主动中断下载：非错误场景，原样重抛交由框架处理
        catch (OperationCanceledException)
        {
            throw;
        }
        // 其他读取异常（验签失败/文件损坏等）：统一脱敏话术，内部细节不外泄
        catch (Exception)
        {
            throw Oops.Oh("导出文件不可读取，请联系管理员复核");
        }
    }

    // 前置失败兜底：异常路径下显式释放解密流，释放失败只告警不抛出，绝不掩盖原始业务异常
    private async Task DisposeDownloadContentAsync(XyExportDownloadStream download)
    {
        try
        {
            await download.Content.DisposeAsync();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "心忆合规导出下载前置失败，解密流释放失败");
        }
    }

    // Started 终态裁决：仅当记录仍为 Started 才回写 Aborted，与追踪流的 Completed 互斥，防止终态被覆盖
    private async Task AbortDownloadLogAsync(long logId)
    {
        try
        {
            await _downloadLogRep.AsUpdateable()
                .SetColumns(u => new XyExportDownloadLog
                {
                    Status = XyExportDownloadStatusEnum.Aborted,
                    CompletedTime = DateTime.Now
                })
                // 条件更新自带乐观并发保护：已被追踪流终结为 Completed 的记录不会被误改回 Aborted
                .Where(u => u.Id == logId && u.Status == XyExportDownloadStatusEnum.Started)
                .ExecuteCommandAsync();
        }
        catch (Exception ex)
        {
            // 终结失败仅告警：审计终态回写失败不应吞掉原始下载异常
            _logger.LogWarning(ex, "心忆合规导出下载 Started 终结失败 LogId={LogId}", logId);
        }
    }

    // 审计事件统一写入入口（副作用）：所有合规端读取与审批/流转动作均经此留痕，操作者与时间由服务端权威生成
    private Task WriteComplianceAudit(string action, long? participantId, long? projectId, string summary)
    {
        return _auditRep.InsertAsync(new XyAuditEvent
        {
            // 操作者取自服务端会话而非客户端参数，保证审计主体不可伪造
            UserId = _userManager.UserId,
            ParticipantId = participantId,
            ProjectId = projectId,
            Action = action,
            Summary = summary,
            EventTime = DateTime.Now
        });
    }
}
