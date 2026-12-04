using Furion.Schedule;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 个人数据导出任务终态同步 Worker。
/// ExportJob 负责异步文件生成；本 Worker 将 Completed/Closed 以 CAS 方式回写到来源 DataRequest，
/// 使学生端、合规端和审计链对同一业务流程保持一致。
/// </summary>
[JobDetail("xy_data_request_export_sync_worker", Description = "心忆个人数据申请导出状态同步", GroupName = "xinyi", Concurrent = false)]
[PeriodSeconds(30, TriggerId = "xy_data_request_export_sync_trigger", Description = "每30秒同步个人数据导出终态")]
public sealed class XyDataRequestExportSyncWorker : IJob
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<XyDataRequestExportSyncWorker> _logger;

    public XyDataRequestExportSyncWorker(
        IServiceScopeFactory scopeFactory,
        ILogger<XyDataRequestExportSyncWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public async Task ExecuteAsync(JobExecutingContext context, CancellationToken stoppingToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ISqlSugarClient>().CopyNew();

        // 兜底补偿查询：直接筛选处于终态且来源申请仍为 Processing 的导出任务，避免被大量运行中任务挤出窗口（消除饥饿）
        var terminalCandidates = await db.Queryable<XyExportJob>()
            .InnerJoin<XyDataRequest>((e, r) => e.DataRequestId == r.Id)
            .Where((e, r) => !e.IsDelete
                && !r.IsDelete
                && e.Origin == XyExportOrigin.DataRequest
                && e.Purpose == XyExportPurpose.SubjectAccessRequest
                && e.SubjectParticipantId == r.ParticipantId
                && (e.Status == XyReviewStatusEnum.Completed || e.Status == XyReviewStatusEnum.Closed)
                && r.RequestType == XyDataRequestTypeEnum.Export
                && r.Status == XyReviewStatusEnum.Processing)
            .OrderByDescending((e, r) => e.Id)
            .Select((e, r) => new
            {
                ExportJobId = e.Id,
                DataRequestId = r.Id,
                r.ParticipantId,
                e.ProjectId,
                ExportStatus = e.Status
            })
            .Take(100)
            .ToListAsync();

        var latestTerminals = terminalCandidates
            .GroupBy(u => u.DataRequestId)
            .Select(u => u.First())
            .Take(50)
            .ToList();
        if (latestTerminals.Count == 0) return;

        // 批量核验：若同一 DataRequestId 下存在更新的非终态导出任务，则跳过旧终态避免误关
        var candidateReqIds = latestTerminals.Select(u => u.DataRequestId).ToList();
        var latestJobIdByReq = (await db.Queryable<XyExportJob>()
            .Where(u => !u.IsDelete
                && u.DataRequestId.HasValue
                && candidateReqIds.Contains(u.DataRequestId.Value))
            .GroupBy(u => u.DataRequestId)
            .Select(u => new { DataRequestId = u.DataRequestId!.Value, MaxId = SqlFunc.AggregateMax(u.Id) })
            .ToListAsync())
            .ToDictionary(u => u.DataRequestId, u => u.MaxId);

        var rows = latestTerminals
            .Where(u => latestJobIdByReq.TryGetValue(u.DataRequestId, out var maxId) && maxId == u.ExportJobId)
            .ToList();

        foreach (var row in rows)
        {
            stoppingToken.ThrowIfCancellationRequested();
            var targetStatus = XyDataRequestExportLifecycle.ResolveTerminalRequestStatus(row.ExportStatus);
            if (!XyReviewStateMachine.CanTransitDataRequest(XyReviewStatusEnum.Processing, targetStatus))
            {
                _logger.LogError(
                    "个人数据申请状态机拒绝导出终态同步 DataRequestId={DataRequestId} Target={Target}",
                    row.DataRequestId,
                    targetStatus);
                continue;
            }

            await db.Ado.BeginTranAsync();
            try
            {
                // CAS：只有仍为 Processing 的来源申请能被当前任务终结；重复调度/并发实例影响行数为 0。
                var affected = await db.Updateable<XyDataRequest>()
                    .SetColumns(u => new XyDataRequest { Status = targetStatus })
                    .Where(u => u.Id == row.DataRequestId
                        && u.RequestType == XyDataRequestTypeEnum.Export
                        && u.Status == XyReviewStatusEnum.Processing)
                    .ExecuteCommandAsync();

                if (affected == 1)
                {
                    await db.Insertable(XyAuditWriter.CreateEvent(
                        null,
                        targetStatus == XyReviewStatusEnum.Completed
                            ? "DataRequestExportCompleted"
                            : "DataRequestExportClosed",
                        row.ParticipantId,
                        row.ProjectId,
                        $"个人数据导出申请终态同步：DataRequestId={row.DataRequestId}, ExportJobId={row.ExportJobId}, Status={targetStatus}")).ExecuteCommandAsync();
                }

                await db.Ado.CommitTranAsync();
            }
            catch (Exception ex)
            {
                await db.Ado.RollbackTranAsync();
                _logger.LogError(
                    ex,
                    "个人数据申请导出终态同步失败 DataRequestId={DataRequestId} ExportJobId={ExportJobId}",
                    row.DataRequestId,
                    row.ExportJobId);
            }
        }
    }
}
