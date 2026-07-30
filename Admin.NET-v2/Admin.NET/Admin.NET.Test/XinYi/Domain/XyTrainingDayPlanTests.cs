using Admin.NET.Application;
using Xunit;

namespace Admin.NET.Test.XinYi.Domain;

/// <summary>今日计划择优纯函数 + A/B 查询次数估计。</summary>
public sealed class XyTrainingDayPlanTests
{
    private static readonly DateOnly Day0 = new(2026, 6, 24);

    [Fact]
    public void ComputeDayNo_NoStart_Is1()
    {
        Assert.Equal(1, XyTrainingDayPlan.ComputeDayNo(Day0, null));
    }

    [Fact]
    public void ComputeDayNo_SameDay_Is1()
    {
        Assert.Equal(1, XyTrainingDayPlan.ComputeDayNo(Day0, Day0));
    }

    [Fact]
    public void ComputeDayNo_PlusOne_Is2()
    {
        Assert.Equal(2, XyTrainingDayPlan.ComputeDayNo(Day0.AddDays(1), Day0));
    }

    [Fact]
    public void PickTaskId_PrefersPersonalPlanOverProjectPlan()
    {
        var plans = new[]
        {
            new XyPlanSnap(1, ParticipantId: 100, Day0, Day0.ToDateTime(TimeOnly.MinValue)),
            new XyPlanSnap(2, ParticipantId: null, Day0, Day0.ToDateTime(TimeOnly.MinValue)),
        };
        var items = new[]
        {
            new XyPlanItemSnap(1, DayNo: 1, SortNo: 1, TaskId: 11),
            new XyPlanItemSnap(2, DayNo: 1, SortNo: 1, TaskId: 22),
        };
        Assert.Equal(11, XyTrainingDayPlan.PickTaskId(plans, items, Day0));
    }

    [Fact]
    public void PickTaskId_UsesDayNo_ThenFallsBackToFirstItem()
    {
        var plans = new[]
        {
            new XyPlanSnap(1, 100, Day0, Day0.ToDateTime(TimeOnly.MinValue)),
        };
        var items = new[]
        {
            new XyPlanItemSnap(1, DayNo: 1, SortNo: 1, TaskId: 101),
            new XyPlanItemSnap(1, DayNo: 2, SortNo: 1, TaskId: 102),
        };
        Assert.Equal(102, XyTrainingDayPlan.PickTaskId(plans, items, Day0.AddDays(1)));
        // day 99 不存在 → 回退首项 day1
        Assert.Equal(101, XyTrainingDayPlan.PickTaskId(plans, items, Day0.AddDays(98)));
    }

    [Fact]
    public void PickTaskId_Empty_ReturnsNull()
    {
        Assert.Null(XyTrainingDayPlan.PickTaskId([], [], Day0));
        Assert.Null(XyTrainingDayPlan.PickTaskId(
            [new XyPlanSnap(1, null, null, DateTime.UnixEpoch)],
            [],
            Day0));
    }

    [Fact]
    public void QueryCount_BatchBeatsLegacy_WhenMultiplePlans()
    {
        // A：3 个计划最坏 1+6+1=8
        var legacy = XyTrainingDayPlan.EstimateLegacyQueryCount(3);
        // B：2 + 1 = 3（命中批量）
        var batch = XyTrainingDayPlan.EstimateBatchQueryCount(foundTaskInBatch: true);
        Assert.Equal(8, legacy);
        Assert.Equal(3, batch);
        Assert.True(batch < legacy);
        // 节省比例 ≥ 50%
        Assert.True(batch <= legacy / 2);
    }
}
