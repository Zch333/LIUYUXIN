using Furion.Schedule;
using Microsoft.Extensions.Logging;
using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 原始训练日志 90 天自动销毁后台 Worker（申报书 1.3 &amp; WP5.2.5.2）。
/// 对已结题满 90 天且无活跃锁库保护的项目，自动清理原始 Trial 与质控事件明细，
/// 仅保留脱敏聚合统计数据（XyTrainingSession / XyScaleResponse），并写入不可抵赖审计日志。
/// </summary>
[JobDetail("xy_raw_log_retention_worker", Description = "心忆轻训90天原始训练日志自动销毁", GroupName = "xinyi", Concurrent = false)]
[PeriodSeconds(21600, TriggerId = "xy_raw_log_retention_trigger", Description = "每6小时巡检结题满90天项目并销毁原始Trial日志")]
public class XyRawLogRetentionWorker : IJob
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<XyRawLogRetentionWorker> _logger;

    public XyRawLogRetentionWorker(IServiceScopeFactory scopeFactory, ILogger<XyRawLogRetentionWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public async Task ExecuteAsync(JobExecutingContext context, CancellationToken stoppingToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ISqlSugarClient>().CopyNew();

        var now = DateTime.Now;
        var completedProjects = await db.Queryable<XyProject>().ClearFilter()
            .Where(u => !u.IsDelete && u.Status == XyReviewStatusEnum.Completed && u.EndDate != null)
            .ToListAsync();

        foreach (var project in completedProjects)
        {
            stoppingToken.ThrowIfCancellationRequested();

            var hasActiveLock = await db.Queryable<XyDataLock>().ClearFilter()
                .AnyAsync(u => !u.IsDelete && u.ProjectId == project.Id && u.IsLocked);

            var decision = XyLogRetentionPolicy.EvaluateProjectRawLogPurge(
                project.Status,
                project.EndDate,
                hasActiveLock,
                now);
            if (!decision.ShouldPurge) continue;

            var sessionIds = await db.Queryable<XyTrainingSession>().ClearFilter()
                .Where(u => u.ProjectId == project.Id)
                .Select(u => u.Id)
                .ToListAsync();
            if (sessionIds.Count == 0) continue;

            var deletedTrials = await db.Deleteable<XyTrainingTrial>()
                .Where(u => sessionIds.Contains(u.SessionId))
                .ExecuteCommandAsync();
            var deletedQualityEvents = await db.Deleteable<XyTrainingQualityEvent>()
                .Where(u => sessionIds.Contains(u.SessionId))
                .ExecuteCommandAsync();

            if (deletedTrials == 0 && deletedQualityEvents == 0) continue;

            await db.Insertable(new XyAuditEvent
            {
                ProjectId = project.Id,
                Action = "RawTrainingLogPurged",
                Summary = $"项目结题满{XyLogRetentionPolicy.RawLogRetentionDays}天，已自动销毁原始Trial={deletedTrials}条、质控事件={deletedQualityEvents}条，仅保留脱敏聚合数据",
                EventTime = now
            }).ExecuteCommandAsync();

            _logger.LogInformation(
                "心忆轻训90天留存销毁完成 ProjectId={ProjectId} Trials={Trials} QualityEvents={QualityEvents}",
                project.Id, deletedTrials, deletedQualityEvents);
        }
    }
}
