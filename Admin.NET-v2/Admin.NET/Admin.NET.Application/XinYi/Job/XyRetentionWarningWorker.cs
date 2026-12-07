using Furion.Schedule;
using Microsoft.Extensions.Logging;
using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 流失预警与挽回后台 Worker（申报书 2.3.2 &amp; 3.2.3）。
/// - 连续 3~6 天未训练：向学生推送站内温和提醒（"你的星球正在黯淡，快来点亮"）；
/// - 连续 ≥7 天未训练：向学生推送轻量节奏鼓励，并向同校/班级心理教师推送温和跟进提醒；
/// - 每日幂等去重，避免重复打扰。
/// </summary>
[JobDetail("xy_retention_warning_worker", Description = "心忆轻训流失预警与挽回推送", GroupName = "xinyi", Concurrent = false)]
[PeriodSeconds(3600, TriggerId = "xy_retention_warning_trigger", Description = "每小时巡检断训天数并触发温和提醒")]
public class XyRetentionWarningWorker : IJob
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<XyRetentionWarningWorker> _logger;

    public XyRetentionWarningWorker(IServiceScopeFactory scopeFactory, ILogger<XyRetentionWarningWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public async Task ExecuteAsync(JobExecutingContext context, CancellationToken stoppingToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ISqlSugarClient>().CopyNew();

        var today = DateTime.Today;
        var activeParticipants = await db.Queryable<XyParticipant>().ClearFilter()
            .Where(u => !u.IsDelete
                && u.UserId > 0
                && u.Status == XyParticipantStatusEnum.Training)
            .ToListAsync();

        if (activeParticipants.Count == 0) return;

        var participantIds = activeParticipants.Select(u => u.Id).ToList();
        var latestSessions = await db.Queryable<XyTrainingSession>().ClearFilter()
            .Where(u => !u.IsDelete && u.Status == XySessionStatusEnum.Finished && participantIds.Contains(u.ParticipantId))
            .GroupBy(u => u.ParticipantId)
            .Select(u => new { u.ParticipantId, LastEndTime = SqlFunc.AggregateMax(u.EndTime) })
            .ToListAsync();
        var lastMap = latestSessions.ToDictionary(u => u.ParticipantId, u => u.LastEndTime);

        var todayNotifiedUsers = (await db.Queryable<XyNotification>().ClearFilter()
            .Where(u => !u.IsDelete && u.CreateTime >= today && u.Title == XyRetentionPolicy.AutoReminderTitle)
            .Select(u => u.UserId)
            .Distinct()
            .ToListAsync()).ToHashSet();

        var remindedCount = 0;
        var teacherFollowUpCount = 0;

        foreach (var participant in activeParticipants)
        {
            stoppingToken.ThrowIfCancellationRequested();

            var anchorDate = lastMap.TryGetValue(participant.Id, out var lastEnd) && lastEnd.HasValue
                ? lastEnd.Value.Date
                : (participant.CreateTime == default ? today : participant.CreateTime.Date);
            var inactiveDays = Math.Max(0, (int)(today - anchorDate).TotalDays);

            var decision = XyRetentionPolicy.EvaluateDropout(inactiveDays);
            if (decision.Action == XyRetentionPolicy.DropoutAction.None) continue;
            if (todayNotifiedUsers.Contains(participant.UserId)) continue;

            await db.Insertable(new XyNotification
            {
                UserId = participant.UserId,
                Title = decision.StudentTitle,
                Content = decision.StudentMessage,
                IsRead = false
            }).ExecuteCommandAsync();
            todayNotifiedUsers.Add(participant.UserId);
            remindedCount++;

            if (decision.Action == XyRetentionPolicy.DropoutAction.TeacherFollowUp &&
                !string.IsNullOrWhiteSpace(decision.TeacherAlertMessage))
            {
                await db.Insertable(new XyAuditEvent
                {
                    UserId = participant.UserId,
                    ParticipantId = participant.Id,
                    ProjectId = participant.ProjectId,
                    Action = "DropoutFollowUpTriggered",
                    Summary = $"连续 {inactiveDays} 天未训练，已触发7天温和跟进预警（被试编号={XyAuditWriter.SafeAuditValue(participant.ParticipantNo)}）",
                    EventTime = DateTime.Now
                }).ExecuteCommandAsync();
                teacherFollowUpCount++;
            }
        }

        if (remindedCount > 0 || teacherFollowUpCount > 0)
            _logger.LogInformation("心忆轻训流失预警巡检完成：学生提醒={RemindedCount}，7天跟进预警={FollowUpCount}", remindedCount, teacherFollowUpCount);
    }
}
