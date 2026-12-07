namespace Admin.NET.Application;

/// <summary>
/// 原始训练日志 90 天自动销毁合规策略（Functional Core）。
/// 对应申报书 1.3 &amp; WP5.2.5.2：
/// 研究项目结束后 90 天内，自动销毁原始 Trial/质控日志，仅保留脱敏聚合统计数据；
/// 若项目仍处于锁库状态（Active DataLock），须先经审批解锁后方可执行销毁。
/// ✅ 纯函数：无 I/O，无副作用。
/// </summary>
public static class XyLogRetentionPolicy
{
    public const int RawLogRetentionDays = 90;

    public sealed record RetentionDecision(bool ShouldPurge, string Reason);

    public static RetentionDecision EvaluateProjectRawLogPurge(
        XyReviewStatusEnum projectStatus,
        DateTime? projectEndDate,
        bool hasActiveDataLock,
        DateTime now)
    {
        if (projectStatus != XyReviewStatusEnum.Completed)
            return new RetentionDecision(false, "项目尚未结题，暂不销毁原始日志");

        if (!projectEndDate.HasValue)
            return new RetentionDecision(false, "项目未设置结束日期，暂不销毁原始日志");

        if (hasActiveDataLock)
            return new RetentionDecision(false, "项目处于锁库保护中，需解锁审批后再执行销毁");

        var expireAt = projectEndDate.Value.AddDays(RawLogRetentionDays);
        if (now < expireAt)
            return new RetentionDecision(false, $"尚在 90 天合规留存期内（到期日 {expireAt:yyyy-MM-dd}）");

        return new RetentionDecision(true, $"项目已结题且超过 {RawLogRetentionDays} 天留存期，允许销毁原始 Trial 与质控日志");
    }
}
