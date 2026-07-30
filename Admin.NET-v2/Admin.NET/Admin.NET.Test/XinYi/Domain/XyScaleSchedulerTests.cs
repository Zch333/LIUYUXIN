using Admin.NET.Application;
using Xunit;

namespace Admin.NET.Test.XinYi.Domain;

/// <summary>
/// 量表时点调度器单元测试（保留项 #10）。
/// 覆盖：训练周计算、T0 优先、阶段时点门槛、周测间隔、Feedback/T3 顺序。
/// </summary>
public class XyScaleSchedulerTests
{
    private static readonly DateOnly Day0 = new(2026, 1, 1);

    // ===== ComputeTrainingWeek =====

    [Fact]
    public void ComputeTrainingWeek_NullStart_Returns0()
    {
        Assert.Equal(0, XyScaleScheduler.ComputeTrainingWeek(Day0, null));
    }

    [Fact]
    public void ComputeTrainingWeek_StartDay_IsWeek1()
    {
        Assert.Equal(1, XyScaleScheduler.ComputeTrainingWeek(Day0, Day0));
    }

    [Fact]
    public void ComputeTrainingWeek_Day6_StillWeek1()
    {
        Assert.Equal(1, XyScaleScheduler.ComputeTrainingWeek(Day0.AddDays(6), Day0));
    }

    [Fact]
    public void ComputeTrainingWeek_Day7_IsWeek2()
    {
        Assert.Equal(2, XyScaleScheduler.ComputeTrainingWeek(Day0.AddDays(7), Day0));
    }

    [Fact]
    public void ComputeTrainingWeek_Day41_IsWeek6()
    {
        // 0-6=W1 … 35-41=W6
        Assert.Equal(6, XyScaleScheduler.ComputeTrainingWeek(Day0.AddDays(35), Day0));
    }

    [Fact]
    public void ComputeTrainingWeek_FutureStart_Returns0()
    {
        Assert.Equal(0, XyScaleScheduler.ComputeTrainingWeek(Day0, Day0.AddDays(3)));
    }

    // ===== PendingBaseline / T0 =====

    [Fact]
    public void Resolve_PendingBaseline_WithoutT0_ReturnsT0()
    {
        var result = XyScaleScheduler.ResolvePendingTimePoint(
            XyParticipantStatusEnum.PendingBaseline,
            Day0,
            new HashSet<XyScaleTimePointEnum>(),
            lastWeeklyDate: null,
            trainingWeek: 0);
        Assert.Equal(XyScaleTimePointEnum.T0, result);
    }

    [Fact]
    public void Resolve_PendingBaseline_WithT0_ReturnsNull()
    {
        var result = XyScaleScheduler.ResolvePendingTimePoint(
            XyParticipantStatusEnum.PendingBaseline,
            Day0,
            new HashSet<XyScaleTimePointEnum> { XyScaleTimePointEnum.T0 },
            lastWeeklyDate: null,
            trainingWeek: 0);
        Assert.Null(result);
    }

    [Fact]
    public void Resolve_Training_WithoutT0_ReturnsT0()
    {
        var result = XyScaleScheduler.ResolvePendingTimePoint(
            XyParticipantStatusEnum.Training,
            Day0,
            new HashSet<XyScaleTimePointEnum>(),
            lastWeeklyDate: null,
            trainingWeek: 3);
        Assert.Equal(XyScaleTimePointEnum.T0, result);
    }

    // ===== T0_5 / T1 / T2 / T3 (BLUE.MD 默认周次) =====

    [Fact]
    public void Resolve_Week1_AfterT0_ReturnsT0_5()
    {
        var result = XyScaleScheduler.ResolvePendingTimePoint(
            XyParticipantStatusEnum.Training,
            Day0.AddDays(7),
            new HashSet<XyScaleTimePointEnum> { XyScaleTimePointEnum.T0 },
            lastWeeklyDate: Day0,
            trainingWeek: 1);
        Assert.Equal(XyScaleTimePointEnum.T0_5, result);
    }

    [Fact]
    public void Resolve_Week6_AfterT0AndT0_5_ReturnsT1()
    {
        var result = XyScaleScheduler.ResolvePendingTimePoint(
            XyParticipantStatusEnum.Training,
            Day0.AddDays(40),
            new HashSet<XyScaleTimePointEnum>
            {
                XyScaleTimePointEnum.T0,
                XyScaleTimePointEnum.T0_5
            },
            lastWeeklyDate: Day0.AddDays(35),
            trainingWeek: 6);
        Assert.Equal(XyScaleTimePointEnum.T1, result);
    }

    [Fact]
    public void Resolve_Week12_ReturnsT2()
    {
        var completed = new HashSet<XyScaleTimePointEnum>
        {
            XyScaleTimePointEnum.T0,
            XyScaleTimePointEnum.T0_5,
            XyScaleTimePointEnum.T1
        };
        var result = XyScaleScheduler.ResolvePendingTimePoint(
            XyParticipantStatusEnum.Training,
            Day0.AddDays(84),
            completed,
            lastWeeklyDate: Day0.AddDays(80),
            trainingWeek: 12);
        Assert.Equal(XyScaleTimePointEnum.T2, result);
    }

    [Fact]
    public void Resolve_AfterT2_ReturnsFeedback()
    {
        var completed = new HashSet<XyScaleTimePointEnum>
        {
            XyScaleTimePointEnum.T0,
            XyScaleTimePointEnum.T0_5,
            XyScaleTimePointEnum.T1,
            XyScaleTimePointEnum.T2
        };
        var result = XyScaleScheduler.ResolvePendingTimePoint(
            XyParticipantStatusEnum.Training,
            Day0.AddDays(90),
            completed,
            lastWeeklyDate: Day0.AddDays(88),
            trainingWeek: 13);
        Assert.Equal(XyScaleTimePointEnum.Feedback, result);
    }

    [Fact]
    public void Resolve_Week16_AfterFeedback_ReturnsT3()
    {
        var completed = new HashSet<XyScaleTimePointEnum>
        {
            XyScaleTimePointEnum.T0,
            XyScaleTimePointEnum.T0_5,
            XyScaleTimePointEnum.T1,
            XyScaleTimePointEnum.T2,
            XyScaleTimePointEnum.Feedback
        };
        var result = XyScaleScheduler.ResolvePendingTimePoint(
            XyParticipantStatusEnum.Training,
            Day0.AddDays(112),
            completed,
            lastWeeklyDate: Day0.AddDays(110),
            trainingWeek: 16);
        Assert.Equal(XyScaleTimePointEnum.T3, result);
    }

    // ===== Weekly 可重复 =====

    [Fact]
    public void Resolve_AfterT0_NoWeeklyYet_ReturnsWeekly()
    {
        // 周 0 且无阶段门槛：应推周测
        var result = XyScaleScheduler.ResolvePendingTimePoint(
            XyParticipantStatusEnum.Training,
            Day0.AddDays(2),
            new HashSet<XyScaleTimePointEnum> { XyScaleTimePointEnum.T0 },
            lastWeeklyDate: null,
            trainingWeek: 0);
        Assert.Equal(XyScaleTimePointEnum.Weekly, result);
    }

    [Fact]
    public void Resolve_WeeklyWithinInterval_ReturnsNull()
    {
        var today = Day0.AddDays(10);
        var result = XyScaleScheduler.ResolvePendingTimePoint(
            XyParticipantStatusEnum.Training,
            today,
            new HashSet<XyScaleTimePointEnum>
            {
                XyScaleTimePointEnum.T0,
                XyScaleTimePointEnum.T0_5,
                XyScaleTimePointEnum.Weekly
            },
            lastWeeklyDate: today.AddDays(-3),
            trainingWeek: 2);
        Assert.Null(result);
    }

    [Fact]
    public void Resolve_WeeklyAfter7Days_ReturnsWeeklyAgain()
    {
        var today = Day0.AddDays(14);
        var result = XyScaleScheduler.ResolvePendingTimePoint(
            XyParticipantStatusEnum.Training,
            today,
            new HashSet<XyScaleTimePointEnum>
            {
                XyScaleTimePointEnum.T0,
                XyScaleTimePointEnum.T0_5,
                XyScaleTimePointEnum.Weekly
            },
            lastWeeklyDate: today.AddDays(-7),
            trainingWeek: 2);
        Assert.Equal(XyScaleTimePointEnum.Weekly, result);
    }

    [Fact]
    public void IsWeeklyDue_NullLast_IsTrue()
    {
        Assert.True(XyScaleScheduler.IsWeeklyDue(Day0, null));
    }

    [Fact]
    public void IsWeeklyDue_SameDay_IsFalse()
    {
        Assert.False(XyScaleScheduler.IsWeeklyDue(Day0, Day0));
    }

    [Fact]
    public void IsWeeklyDue_Exactly7Days_IsTrue()
    {
        Assert.True(XyScaleScheduler.IsWeeklyDue(Day0.AddDays(7), Day0));
    }

    // ===== 配置覆盖 =====

    [Fact]
    public void Resolve_CustomT1Week_UsesConfig()
    {
        var cfg = new XyScaleScheduleConfig(T1Week: 4);
        var completed = new HashSet<XyScaleTimePointEnum>
        {
            XyScaleTimePointEnum.T0,
            XyScaleTimePointEnum.T0_5
        };
        var result = XyScaleScheduler.ResolvePendingTimePoint(
            XyParticipantStatusEnum.Training,
            Day0.AddDays(28),
            completed,
            lastWeeklyDate: Day0.AddDays(25),
            trainingWeek: 4,
            cfg);
        Assert.Equal(XyScaleTimePointEnum.T1, result);
    }

    // ===== 终态 =====

    [Fact]
    public void Resolve_Completed_WithT0_ReturnsNull()
    {
        var result = XyScaleScheduler.ResolvePendingTimePoint(
            XyParticipantStatusEnum.Completed,
            Day0.AddDays(100),
            new HashSet<XyScaleTimePointEnum> { XyScaleTimePointEnum.T0 },
            lastWeeklyDate: Day0,
            trainingWeek: 14);
        Assert.Null(result);
    }

    [Fact]
    public void Resolve_Paused_CanStillGetWeekly()
    {
        var result = XyScaleScheduler.ResolvePendingTimePoint(
            XyParticipantStatusEnum.Paused,
            Day0.AddDays(10),
            new HashSet<XyScaleTimePointEnum>
            {
                XyScaleTimePointEnum.T0,
                XyScaleTimePointEnum.T0_5
            },
            lastWeeklyDate: Day0.AddDays(2),
            trainingWeek: 2);
        Assert.Equal(XyScaleTimePointEnum.Weekly, result);
    }

    [Fact]
    public void ParseFromJson_EmptyOrInvalid_FallsBackToDefault()
    {
        Assert.Equal(XyScaleScheduleConfig.Default, XyScaleScheduleConfig.ParseFromJson(null!));
        Assert.Equal(XyScaleScheduleConfig.Default, XyScaleScheduleConfig.ParseFromJson(""));
        Assert.Equal(XyScaleScheduleConfig.Default, XyScaleScheduleConfig.ParseFromJson("{not-json"));
    }

    [Fact]
    public void ParseFromJson_ReadsProjectOverrides()
    {
        var cfg = XyScaleScheduleConfig.ParseFromJson(
            """{"weeklyIntervalDays":14,"t1Week":4,"T2Week":8,"t3Week":12,"T0_5Week":1}""");
        Assert.Equal(14, cfg.WeeklyIntervalDays);
        Assert.Equal(1, cfg.T0_5Week);
        Assert.Equal(4, cfg.T1Week);
        Assert.Equal(8, cfg.T2Week);
        Assert.Equal(12, cfg.T3Week);
    }

    [Fact]
    public void Resolve_CustomConfig_T1AtWeek4()
    {
        var cfg = new XyScaleScheduleConfig(WeeklyIntervalDays: 7, T0_5Week: 1, T1Week: 4, T2Week: 8, T3Week: 12);
        var result = XyScaleScheduler.ResolvePendingTimePoint(
            XyParticipantStatusEnum.Training,
            Day0.AddDays(28),
            new HashSet<XyScaleTimePointEnum>
            {
                XyScaleTimePointEnum.T0,
                XyScaleTimePointEnum.T0_5
            },
            lastWeeklyDate: Day0.AddDays(21),
            trainingWeek: 4,
            config: cfg);
        Assert.Equal(XyScaleTimePointEnum.T1, result);
    }
}
