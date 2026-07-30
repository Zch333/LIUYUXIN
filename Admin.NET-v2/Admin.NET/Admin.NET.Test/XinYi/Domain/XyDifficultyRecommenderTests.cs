using Admin.NET.Application;
using Xunit;

namespace Admin.NET.Test.XinYi.Domain;

/// <summary>
/// 难度推荐编排纯函数单测（V1.1 G3 / BLUE.MD 27A-G3）。
/// </summary>
public class XyDifficultyRecommenderTests
{
    [Fact]
    public void ForNBack_Upgrades_WhenFiveHighAccuracy()
    {
        var acc = Enumerable.Repeat(0.9, 5).ToList();
        var rec = XyDifficultyRecommender.ForNBack(
            2, acc, todayStress: 3, recent7DayStresses: [3, 3, 3], consecutiveFailures: 0, XyRiskLevelEnum.Green);
        Assert.Equal(3, rec.Level);
        Assert.False(rec.CareDegraded);
        Assert.Equal("backend-adaptive-v1", rec.Source);
    }

    [Fact]
    public void ForNBack_CareDegrades_WhenStressSpike()
    {
        var acc = new List<double> { 0.7, 0.7 };
        var rec = XyDifficultyRecommender.ForNBack(
            2, acc, todayStress: 9, recent7DayStresses: [3, 3, 3, 3], consecutiveFailures: 0, XyRiskLevelEnum.Green);
        Assert.True(rec.CareDegraded);
        Assert.Equal(1, rec.Level); // 2 基础不变 → 关怀降级 -1
    }

    [Fact]
    public void ForStroop_UsesNeutral_WhenOrangeRisk()
    {
        var rec = XyDifficultyRecommender.ForStroop(3, [3, 3, 3], 0, XyRiskLevelEnum.Orange);
        Assert.True(rec.UseNeutralStroop);
    }

    [Fact]
    public void ForSpatialSpan_Upgrades_OnThreeCorrect()
    {
        var rec = XyDifficultyRecommender.ForSpatialSpan(3, [true, true, true], 0);
        Assert.Equal(4, rec.Level);
    }

    [Fact]
    public void ForDigitBackward_Upgrades_OnTwoCorrect()
    {
        var rec = XyDifficultyRecommender.ForDigitBackward(3, lastCorrect: true, consecutiveCorrect: 2, consecutiveFailures: 0);
        Assert.Equal(4, rec.Level);
    }

    [Fact]
    public void ForNBack_InsertsBreak_WhenConsecutiveFailuresReachThreshold()
    {
        var rec = XyDifficultyRecommender.ForNBack(
            2, [0.4], todayStress: 3, recent7DayStresses: [3, 3, 3], consecutiveFailures: 5, XyRiskLevelEnum.Green);
        Assert.True(rec.InsertBreak);
    }

    [Fact]
    public void None_ReturnsNaLabel()
    {
        var rec = XyDifficultyRecommender.None();
        Assert.Equal("n/a", rec.LevelLabel);
        Assert.False(rec.InsertBreak);
    }
}
