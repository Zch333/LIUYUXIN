using Admin.NET.Core.Service;
using Furion.FriendlyException;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 学生端个人数据申请协作服务：查询本人申请进度，并下载本人已完成的个人数据副本。
/// 无 HTTP 路由；由 ClientAppService 门面委托。
/// </summary>
public sealed class ClientDataRequestService : ITransient
{
    private readonly ClientGateService _gate;
    private readonly UserManager _userManager;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly SqlSugarRepository<XyDataRequest> _dataRequestRep;
    private readonly SqlSugarRepository<XyExportJob> _exportRep;
    private readonly SqlSugarRepository<XyAuditEvent> _auditRep;
    private readonly XyExportDownloadService _exportDownloadService;

    public ClientDataRequestService(
        ClientGateService gate,
        UserManager userManager,
        IHttpContextAccessor httpContextAccessor,
        SqlSugarRepository<XyDataRequest> dataRequestRep,
        SqlSugarRepository<XyExportJob> exportRep,
        SqlSugarRepository<XyAuditEvent> auditRep,
        XyExportDownloadService exportDownloadService)
    {
        _gate = gate;
        _userManager = userManager;
        _httpContextAccessor = httpContextAccessor;
        _dataRequestRep = dataRequestRep;
        _exportRep = exportRep;
        _auditRep = auditRep;
        _exportDownloadService = exportDownloadService;
    }

    /// <summary>
    /// 查询当前学生最近 100 条个人数据申请。
    /// 导出型申请的即时状态由关联 ExportJob 裁决，避免等待状态同步 Worker 后才看到结果。
    /// </summary>
    public async Task<List<XyClientDataRequestOutput>> List()
    {
        var participant = await _gate.RequireStudentAccess();
        var requests = await _dataRequestRep.AsQueryable().ClearFilter()
            .Where(u => u.ParticipantId == participant.Id && !u.IsDelete)
            .OrderByDescending(u => u.CreateTime)
            .Take(100)
            .Select(u => new XyClientDataRequestOutput
            {
                Id = u.Id,
                RequestType = u.RequestType,
                Reason = u.Reason,
                Status = u.Status,
                CreateTime = u.CreateTime,
                ReviewTime = u.ReviewTime,
                ReviewRemark = u.ReviewRemark
            })
            .ToListAsync();

        var exportRequestIds = requests
            .Where(u => u.RequestType == XyDataRequestTypeEnum.Export)
            .Select(u => u.Id)
            .ToList();
        if (exportRequestIds.Count == 0) return requests;

        // 严格限定数据主体用途、来源和本人 ParticipantId，防止科研导出或他人导出混入学生视图。
        var exportJobs = await _exportRep.AsQueryable().ClearFilter()
            .Where(u => !u.IsDelete
                && u.Origin == XyExportOrigin.DataRequest
                && u.Purpose == XyExportPurpose.SubjectAccessRequest
                && u.SubjectParticipantId == participant.Id
                && u.ProjectId == participant.ProjectId
                && u.DataRequestId.HasValue
                && exportRequestIds.Contains(u.DataRequestId.Value))
            .OrderByDescending(u => u.Id)
            .Select(u => new
            {
                u.Id,
                u.DataRequestId,
                u.Status,
                u.ExpireTime,
                u.FileUrl
            })
            .ToListAsync();

        // 正常设计下一个申请只派生一个导出任务；若历史数据重复，取最新任务并仍执行全部用途/归属约束。
        var latestExportByRequest = exportJobs
            .Where(u => u.DataRequestId.HasValue)
            .GroupBy(u => u.DataRequestId!.Value)
            .ToDictionary(u => u.Key, u => u.First());
        var now = DateTime.Now;

        foreach (var item in requests)
        {
            if (!latestExportByRequest.TryGetValue(item.Id, out var exportJob)) continue;

            item.ExportStatus = exportJob.Status;
            item.ExpireTime = exportJob.ExpireTime;
            item.Status = XyDataRequestExportLifecycle.ResolveClientStatus(item.Status, exportJob.Status);
            item.CanDownload = XyDataRequestExportLifecycle.CanDownload(
                item.Status,
                exportJob.Status,
                !string.IsNullOrWhiteSpace(exportJob.FileUrl),
                exportJob.ExpireTime,
                now);
        }

        return requests;
    }

    /// <summary>
    /// 下载当前学生本人已审批、已生成且未过期的个人数据副本。
    /// 路由参数是 DataRequestId；服务端再次校验申请归属和导出用途，不信任前端传入的 ExportJobId。
    /// </summary>
    public async Task<FileResult> Download(long dataRequestId)
    {
        var participant = await _gate.RequireStudentAccess();
        var requestRows = await _dataRequestRep.AsQueryable().ClearFilter()
            .Where(u => u.Id == dataRequestId
                && u.ParticipantId == participant.Id
                && u.RequestType == XyDataRequestTypeEnum.Export
                && !u.IsDelete)
            .Take(1)
            .ToListAsync();
        var request = requestRows.FirstOrDefault() ?? throw Oops.Oh("个人数据导出申请不存在");

        var exportRows = await _exportRep.AsQueryable().ClearFilter()
            .Where(u => !u.IsDelete
                && u.DataRequestId == request.Id
                && u.SubjectParticipantId == participant.Id
                && u.ProjectId == participant.ProjectId
                && u.Origin == XyExportOrigin.DataRequest
                && u.Purpose == XyExportPurpose.SubjectAccessRequest)
            .OrderByDescending(u => u.Id)
            .Take(1)
            .ToListAsync();
        var exportJob = exportRows.FirstOrDefault() ?? throw Oops.Oh("个人数据导出任务尚未创建");
        AssertDownloadable(request, exportJob);

        var requestAborted = _httpContextAccessor.HttpContext?.RequestAborted ?? CancellationToken.None;
        return await _exportDownloadService.ExecuteDownloadAsync(
            exportJob,
            _userManager.UserId,
            ResolveClientIp(),
            "学生个人数据",
            requestAborted,
            () => _auditRep.InsertAsync(new XyAuditEvent
            {
                UserId = _userManager.UserId,
                ParticipantId = participant.Id,
                ProjectId = participant.ProjectId,
                Action = "ClientPersonalDataExportDownload",
                Summary = $"学生本人下载个人数据副本：DataRequestId={request.Id}, ExportJobId={exportJob.Id}",
                EventTime = DateTime.Now
            }));
    }

    private static void AssertDownloadable(XyDataRequest request, XyExportJob exportJob)
    {
        var effectiveStatus = XyDataRequestExportLifecycle.ResolveClientStatus(request.Status, exportJob.Status);
        if (effectiveStatus != XyReviewStatusEnum.Completed
            || exportJob.Status != XyReviewStatusEnum.Completed
            || string.IsNullOrWhiteSpace(exportJob.FileUrl))
            throw Oops.Oh("个人数据申请尚未完成，暂不可下载");
        if (exportJob.ExpireTime.HasValue && exportJob.ExpireTime.Value <= DateTime.Now)
            throw Oops.Oh("个人数据文件已过期，请重新提交导出申请");
    }

    private string ResolveClientIp()
        => _httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString() ?? string.Empty;
}
