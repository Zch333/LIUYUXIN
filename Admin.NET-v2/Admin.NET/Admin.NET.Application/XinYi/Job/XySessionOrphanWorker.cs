using Furion.Schedule;
using SqlSugar;

namespace Admin.NET.Application;

// ============================================================================
// 孤儿 Session 清理后台任务（Background Job）。
// 
// 🧠 业务背景：
//   当被试开始一次训练 Session（调用 startSession API）但中途异常退出（浏览器崩溃、
//   断网、突然关机等），Session 会永远停留在 "Started" 状态，永远不会收到
//   uploadSession/finishSession 调用。这些"孤儿" Session 会导致：
//   1. RCT 数据统计中的 Session 完成率偏低（大量未完成的假会话）
//   2. 数据库中的脏数据积压
//   
// ✅ 解决方案：后台定时任务扫描超过 2 小时仍为 Started 的 Session，
//   自动标记为 Interrupted 并记录审计日志。
// ============================================================================

/// <summary>
/// 孤儿训练 Session 补偿任务。
/// 每 5 分钟扫描一次数据库，将超过 2 小时仍停留在 Started 状态的会话
/// 自动标记为 Interrupted（中断）。
/// 
/// 🧠 设计原则（BLUE.MD 保留项 #12）：
/// - 使用 XySessionLifecycle.Domain 纯函数做确定性判定，
///   Job 只负责"查库+写库"的副作用操作
/// - 每次最多处理 50 条，避免长事务阻塞
/// - 非并发执行（Concurrent = false），防止重复处理
/// 
/// 📘 Furion Schedule 语法：
/// [JobDetail] 特性声明定时任务的元数据（Id、描述、分组）
/// [PeriodSeconds(300)] 声明执行间隔（300 秒 = 5 分钟）
/// IJob 接口是 Furion 定时任务的统一回调接口，ExecuteAsync 在每次触发时调用。
/// </summary>
[JobDetail("xy_session_orphan_worker", Description = "心忆轻训孤儿Session清理", GroupName = "xinyi", Concurrent = false)]
[PeriodSeconds(300, TriggerId = "xy_session_orphan_trigger", Description = "每5分钟扫描孤儿Started会话")]
public class XySessionOrphanWorker : IJob
{
    /// <summary>
    /// IServiceScopeFactory：用于创建独立的 DI 作用域。
    /// 定时任务运行在后台线程中，没有正常的 HTTP 请求作用域，
    /// 因此需要手动创建作用域来解析 Scoped 生命周期的服务。
    /// 📘 主构造函数（Primary Constructor）：C# 12 的新语法，
    /// 构造函数参数直接在类名后的括号中声明，编译器自动生成只读字段。
    /// </summary>
    private readonly IServiceScopeFactory _scopeFactory;

    public XySessionOrphanWorker(IServiceScopeFactory scopeFactory) => _scopeFactory = scopeFactory;

    public async Task ExecuteAsync(JobExecutingContext context, CancellationToken stoppingToken)
    {
        // 创建独立 DI 作用域，避免与请求上下文冲突
        using var scope = _scopeFactory.CreateScope();
        // CopyNew() 创建新的数据库连接实例，避免与主请求共用连接
        var db = scope.ServiceProvider.GetRequiredService<ISqlSugarClient>().CopyNew();

        var now = DateTime.Now;
        // 计算截止时间：当前时间 - 2 小时（默认孤儿阈值）
        var cutoff = now - XySessionLifecycle.DefaultOrphanThreshold;

        // 查询超过截止时间的 Started 会话（最多 50 条，避免一次处理太多）
        var candidates = await db.Queryable<XyTrainingSession>()
            .Where(u => u.Status == XySessionStatusEnum.Started && u.StartTime <= cutoff)
            .OrderBy(u => u.StartTime)
            .Take(50)
            .Select(u => new { u.Id, u.Status, u.StartTime, u.ProjectId, u.ParticipantId })
            .ToListAsync();

        // 使用 Domain 纯函数做确定性判定（可单元测试的判定逻辑）
        var orphanIds = XySessionLifecycle.SelectOrphanSessionIds(
            candidates.Select(u => new XySessionLifecycle.SessionSnapshot(u.Id, u.Status, u.StartTime)),
            now);

        // 没有孤儿 Session，提前返回
        if (orphanIds.Count == 0) return;

        // 执行更新：仅修改 Status 和 EndTime 两列，不影响其他字段
        await db.Updateable<XyTrainingSession>()
            .SetColumns(u => u.Status == XySessionStatusEnum.Interrupted)
            .SetColumns(u => u.EndTime == now)
            .Where(u => orphanIds.Contains(u.Id) && u.Status == XySessionStatusEnum.Started)
            .ExecuteCommandAsync();

        // 记录审计日志：标记每个被中断的 Session 的 Id 和起始时间
        var auditRows = candidates
            .Where(u => orphanIds.Contains(u.Id))
            .Select(row => new XyAuditEvent
            {
                ProjectId = row.ProjectId,
                ParticipantId = row.ParticipantId,
                Action = "SessionOrphanInterrupted",
                Summary = $"孤儿 Started Session 自动中断：SessionId={row.Id}, StartTime={row.StartTime:O}",
                EventTime = now
            })
            .ToList();
        if (auditRows.Count > 0)
            await db.Insertable(auditRows).ExecuteCommandAsync();
    }
}
