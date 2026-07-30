namespace Admin.NET.Application;

// ============================================================================
// 今日训练计划择优（Functional Core）—— 性能优化 B 方案
// 纯函数：给定已排序计划列表 + 已加载的全部条目，O(plans+items) 选出 taskId。
// 外壳只做 2 次 SQL（plans + items 批量），禁止 foreach 内 2N 查询。
// ============================================================================

/// <summary>计划快照（应用层投影，已按 ParticipantId desc、CreateTime desc 排序）。</summary>
public sealed record XyPlanSnap(long Id, long? ParticipantId, DateOnly? StartDate, DateTime CreateTime);

/// <summary>计划条目快照（含任务 Id，条目已可乱序）。</summary>
public sealed record XyPlanItemSnap(long PlanId, int DayNo, int SortNo, long TaskId);

/// <summary>
/// 今日训练日计划择优纯函数。
/// </summary>
public static class XyTrainingDayPlan
{
    /// <summary>
    /// 计算计划内「今天」对应的 DayNo（第 1 天 = StartDate 当天；无 StartDate 则 1）。
    /// </summary>
    public static int ComputeDayNo(DateOnly today, DateOnly? planStartDate)
    {
        if (planStartDate is null) return 1;
        var days = today.DayNumber - planStartDate.Value.DayNumber;
        return days < 0 ? 1 : days + 1;
    }

    /// <summary>
    /// 从计划列表与条目中选出应执行的 TaskId。
    /// 规则：按 plans 顺序（调用方已排好优先级）→ 当日 DayNo 最小 SortNo → 否则该计划任意首项 → 下一计划。
    /// </summary>
    /// <returns>选中的 TaskId；无可用条目返回 null。</returns>
    public static long? PickTaskId(
        IReadOnlyList<XyPlanSnap> plans,
        IReadOnlyList<XyPlanItemSnap> items,
        DateOnly today)
    {
        if (plans is null || plans.Count == 0) return null;
        if (items is null || items.Count == 0) return null;

        var byPlan = items
            .Where(i => i.TaskId > 0 && i.PlanId > 0)
            .GroupBy(i => i.PlanId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<XyPlanItemSnap>)g.ToList());

        foreach (var plan in plans)
        {
            if (!byPlan.TryGetValue(plan.Id, out var list) || list.Count == 0)
                continue;

            var dayNo = ComputeDayNo(today, plan.StartDate);
            var dayMatch = list
                .Where(i => i.DayNo == dayNo)
                .OrderBy(i => i.SortNo)
                .FirstOrDefault();
            if (dayMatch is not null)
                return dayMatch.TaskId;

            var any = list
                .OrderBy(i => i.DayNo)
                .ThenBy(i => i.SortNo)
                .FirstOrDefault();
            if (any is not null)
                return any.TaskId;
        }

        return null;
    }

    /// <summary>
    /// A/B 对照用：旧实现最坏查询次数（1 plans + 2×N items + 1 fallback）。
    /// </summary>
    public static int EstimateLegacyQueryCount(int planCount, bool needFallback = true) =>
        1 + Math.Max(0, planCount) * 2 + (needFallback ? 1 : 0);

    /// <summary>
    /// A/B 对照用：B 方案查询次数（1 plans + 1 batch items + 0/1 task 或 fallback）。
    /// </summary>
    public static int EstimateBatchQueryCount(bool foundTaskInBatch, bool needFallbackTaskLoad = true) =>
        2 + (foundTaskInBatch || needFallbackTaskLoad ? 1 : 0);
}
