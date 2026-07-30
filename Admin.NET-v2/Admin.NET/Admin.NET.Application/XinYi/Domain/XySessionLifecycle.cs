namespace Admin.NET.Application;

/// <summary>
/// 训练 Session 生命周期领域纯函数（BLUE.MD / 保留项 #12）。
///
/// 背景：在"心忆轻训"中，前端每次训练开始时会调用 session/start 在数据库中创建一条
/// XySessionStatusEnum.Started 的记录。正常情况下训练结束后，前端会调用 session/upload
/// 和 session/finish 将状态更新为 Uploaded 或 Finished。
///
/// 但存在异常场景（如浏览器崩溃、断网、用户直接关闭页面等），导致 Session 长期处于 Started 状态，
/// 此类 Session 称为"孤儿 Session"（Orphan Session）。此模块负责判定孤儿并建议标记为 Interrupted。
///
/// ⚠ 纯函数：只负责判定逻辑，不执行任何数据库操作。副作用（查库/更新）由 Job/AppService 负责。
/// ✅ 纯函数：无副作用，输入相同则输出相同，可单元测试。
/// </summary>
public static class XySessionLifecycle
{
    /// <summary>
    /// 应用层执行 Session 命令前的纯判定结果。
    /// Apply 表示首次合法迁移；AlreadyApplied 表示可安全幂等返回；Reject 表示非法逆向或越级迁移。
    /// </summary>
    public enum TransitionDisposition
    {
        Apply,
        AlreadyApplied,
        Reject
    }

    /// <summary>
    /// 孤儿 Session 判定超时阈值（默认 2 小时）。
    /// 一次训练 Session 通常在 5~30 分钟内完成。超过 2 小时仍未上传可判定为异常中断。
    /// TimeSpan 是 .NET 的时间跨度结构体，表示一段持续的时间。
    /// </summary>
    public static readonly TimeSpan DefaultOrphanThreshold = TimeSpan.FromHours(2);

    /// <summary>
    /// 判断一个 Started 状态的 Session 是否应被判定为孤儿中断。
    /// 纯函数：仅依赖三个参数——当前状态、开始时间、当前时间，不查询任何外部状态。
    /// </summary>
    /// <param name="status">Session 当前状态，仅当为 Started 时可能判定为孤儿</param>
    /// <param name="startTime">Session 开始时间（session/start 时记录的时间戳）</param>
    /// <param name="now">判定时的当前时间</param>
    /// <param name="orphanThreshold">超时阈值（可选，不传则使用 DefaultOrphanThreshold）</param>
    /// <returns>true 表示应标记为孤儿中断</returns>
    public static bool ShouldAbandonOrphan(
        XySessionStatusEnum status,
        DateTime startTime,
        DateTime now,
        TimeSpan? orphanThreshold = null)  // 问号表示可空类型（Nullable&lt;TimeSpan&gt;）
    {
        // 非 Started 状态的 Session 不可能是孤儿
        if (status != XySessionStatusEnum.Started) return false;
        // 使用 ?? （null 合并运算符）：如果 orphanThreshold 为 null，则使用默认值
        var threshold = orphanThreshold ?? DefaultOrphanThreshold;
        // 阈值为零或负值时不判定（防止配置错误导致所有 Session 被误判）
        if (threshold <= TimeSpan.Zero) return false;
        // 核心判定：存在时长是否 >= 阈值
        return now - startTime >= threshold;
    }

    /// <summary>
    /// Session 快照值对象。
    /// sealed record（C# 9.0 记录类型）：用于将多个 Session 参数打包成一个不可变对象，
    /// 方便批量传递和单元测试。
    /// 主构造函数语法直接声明三个属性。
    /// </summary>
    /// <param name="Id">Session 主键 ID</param>
    /// <param name="Status">Session 当前生命周期状态</param>
    /// <param name="StartTime">Session 开始时间</param>
    public sealed record SessionSnapshot(long Id, XySessionStatusEnum Status, DateTime StartTime);

    /// <summary>判定 Upload 命令：只允许 Started → Uploaded，重复 Uploaded 幂等。</summary>
    public static TransitionDisposition DecideUpload(XySessionStatusEnum status) =>
        status switch
        {
            XySessionStatusEnum.Started => TransitionDisposition.Apply,
            XySessionStatusEnum.Uploaded => TransitionDisposition.AlreadyApplied,
            _ => TransitionDisposition.Reject
        };

    /// <summary>判定 Finish 命令：只允许 Uploaded → Finished，重复 Finished 幂等。</summary>
    public static TransitionDisposition DecideFinish(XySessionStatusEnum status) =>
        status switch
        {
            XySessionStatusEnum.Uploaded => TransitionDisposition.Apply,
            XySessionStatusEnum.Finished => TransitionDisposition.AlreadyApplied,
            _ => TransitionDisposition.Reject
        };

    /// <summary>
    /// 批量筛选应该被标记为中断的孤儿 Session ID 列表。
    /// 输入为 SessionSnapshot 值对象的枚举，在每个元素上调用 ShouldAbandonOrphan。
    /// 使用 LINQ 的 Where（过滤）和 Select（投影）管道操作。
    /// ✅ 纯函数。
    /// </summary>
    /// <param name="sessions">所有待检查的 Session 快照集合</param>
    /// <param name="now">判定时的当前时间</param>
    /// <param name="orphanThreshold">超时阈值（可选）</param>
    /// <returns>需要标记为中断的 Session ID 列表</returns>
    public static IReadOnlyList<long> SelectOrphanSessionIds(
        IEnumerable<SessionSnapshot> sessions,
        DateTime now,
        TimeSpan? orphanThreshold = null)
    {
        // LINQ 链式调用：Where 过滤出孤儿，Select 提取 Id，ToList 物化为 List&lt;long&gt;
        return sessions
            .Where(u => ShouldAbandonOrphan(u.Status, u.StartTime, now, orphanThreshold))
            .Select(u => u.Id)
            .ToList();
    }
}
