using Admin.NET.Application;
using Xunit;

namespace Admin.NET.Test.XinYi.Domain;

/// <summary>
/// N-back 自适应难度阶梯算法单元测试。
/// 验证升级/降级触发条件、边界值、空输入。
/// </summary>
public class XyNBackAdaptiveTests
{
    [Fact]
    public void AdjustDifficulty_EmptyList_ReturnsCurrent()
    {
        Assert.Equal(2, XyNBackAdaptive.AdjustDifficulty(2, new List<double>()));
    }

    [Fact]
    public void AdjustDifficulty_FiveHighAccuracy_ReturnsUpgraded()
    {
        var rates = new List<double> { 0.85, 0.90, 0.82, 0.88, 0.95 };
        Assert.Equal(3, XyNBackAdaptive.AdjustDifficulty(2, rates));
    }

    [Fact]
    public void AdjustDifficulty_ThreeLowAccuracy_ReturnsDowngraded()
    {
        var rates = new List<double> { 0.30, 0.40, 0.45 };
        Assert.Equal(1, XyNBackAdaptive.AdjustDifficulty(2, rates));
    }

    [Fact]
    public void AdjustDifficulty_AtMaxN_DoesNotUpgrade()
    {
        var rates = new List<double> { 0.85, 0.90, 0.82, 0.88, 0.95 };
        Assert.Equal(3, XyNBackAdaptive.AdjustDifficulty(3, rates));
    }

    [Fact]
    public void AdjustDifficulty_AtMinN_DoesNotDowngrade()
    {
        var rates = new List<double> { 0.30, 0.40, 0.45 };
        Assert.Equal(1, XyNBackAdaptive.AdjustDifficulty(1, rates));
    }

    [Fact]
    public void AdjustDifficulty_MixedAccuracy_ReturnsSame()
    {
        var rates = new List<double> { 0.60, 0.70, 0.65 };
        Assert.Equal(2, XyNBackAdaptive.AdjustDifficulty(2, rates));
    }

    [Fact]
    public void AdjustDifficulty_FourHighAccuracy_NotEnoughForUpgrade()
    {
        var rates = new List<double> { 0.85, 0.90, 0.82, 0.88 };
        Assert.Equal(2, XyNBackAdaptive.AdjustDifficulty(2, rates));
    }

    [Fact]
    public void AdjustDifficulty_TwoLowAccuracy_NotEnoughForDowngrade()
    {
        var rates = new List<double> { 0.30, 0.40 };
        Assert.Equal(2, XyNBackAdaptive.AdjustDifficulty(2, rates));
    }

    [Fact]
    public void FormatLevel_ReturnsCorrectLabel()
    {
        Assert.Equal("1-back", XyNBackAdaptive.FormatLevel(1));
        Assert.Equal("2-back", XyNBackAdaptive.FormatLevel(2));
        Assert.Equal("3-back", XyNBackAdaptive.FormatLevel(3));
    }
}

/// <summary>
/// 情绪安全阀领域函数单元测试。
/// 验证压力显著高于基线判定、关怀降级、Stroop 中性词降级、呼吸休息触发。
/// </summary>
public class XyEmotionSafetyValveTests
{
    [Fact]
    public void ShouldTriggerCareDegradation_TooFewData_ReturnsFalse()
    {
        var recent = new List<double> { 3.0, 4.0 };
        Assert.False(XyEmotionSafetyValve.ShouldTriggerCareDegradation(8.0, recent));
    }

    [Fact]
    public void ShouldTriggerCareDegradation_HighStress_ReturnsTrue()
    {
        var recent = new List<double> { 3.0, 4.0, 3.5, 4.0, 3.0, 4.5, 3.5 };
        Assert.True(XyEmotionSafetyValve.ShouldTriggerCareDegradation(8.0, recent));
    }

    [Fact]
    public void ShouldTriggerCareDegradation_NormalStress_ReturnsFalse()
    {
        var recent = new List<double> { 3.0, 4.0, 3.5, 4.0, 3.0, 4.5, 3.5 };
        Assert.False(XyEmotionSafetyValve.ShouldTriggerCareDegradation(4.0, recent));
    }

    [Fact]
    public void ShouldTriggerCareDegradation_ZeroStdDev_HighStress_ReturnsTrue()
    {
        var recent = new List<double> { 5.0, 5.0, 5.0, 5.0, 5.0 };
        Assert.True(XyEmotionSafetyValve.ShouldTriggerCareDegradation(7.0, recent));
    }

    [Fact]
    public void ShouldTriggerCareDegradation_ZeroStdDev_NormalStress_ReturnsFalse()
    {
        var recent = new List<double> { 5.0, 5.0, 5.0, 5.0, 5.0 };
        Assert.False(XyEmotionSafetyValve.ShouldTriggerCareDegradation(5.0, recent));
    }

    [Fact]
    public void ApplyCareDegradation_Triggered_ReducesByOne()
    {
        Assert.Equal(1, XyEmotionSafetyValve.ApplyCareDegradation(2, true));
    }

    [Fact]
    public void ApplyCareDegradation_Triggered_AtMin_ReturnsMin()
    {
        Assert.Equal(1, XyEmotionSafetyValve.ApplyCareDegradation(1, true));
    }

    [Fact]
    public void ApplyCareDegradation_NotTriggered_ReturnsSame()
    {
        Assert.Equal(2, XyEmotionSafetyValve.ApplyCareDegradation(2, false));
    }

    [Fact]
    public void ShouldUseNeutralStroop_OrangeRisk_ReturnsTrue()
    {
        Assert.True(XyEmotionSafetyValve.ShouldUseNeutralStroop(XyRiskLevelEnum.Orange, false));
    }

    [Fact]
    public void ShouldUseNeutralStroop_RedRisk_ReturnsTrue()
    {
        Assert.True(XyEmotionSafetyValve.ShouldUseNeutralStroop(XyRiskLevelEnum.Red, false));
    }

    [Fact]
    public void ShouldUseNeutralStroop_GreenRisk_ValveTriggered_ReturnsTrue()
    {
        Assert.True(XyEmotionSafetyValve.ShouldUseNeutralStroop(XyRiskLevelEnum.Green, true));
    }

    [Fact]
    public void ShouldUseNeutralStroop_GreenRisk_ValveNotTriggered_ReturnsFalse()
    {
        Assert.False(XyEmotionSafetyValve.ShouldUseNeutralStroop(XyRiskLevelEnum.Green, false));
    }

    [Fact]
    public void ShouldInsertBreak_AtThreshold_ReturnsTrue()
    {
        Assert.True(XyEmotionSafetyValve.ShouldInsertBreak(5));
    }

    [Fact]
    public void ShouldInsertBreak_BelowThreshold_ReturnsFalse()
    {
        Assert.False(XyEmotionSafetyValve.ShouldInsertBreak(4));
    }

    [Fact]
    public void ShouldInsertBreak_CustomThreshold_ReturnsCorrect()
    {
        Assert.True(XyEmotionSafetyValve.ShouldInsertBreak(3, threshold: 3));
        Assert.False(XyEmotionSafetyValve.ShouldInsertBreak(2, threshold: 3));
    }
}

/// <summary>
/// 空间导航自适应难度领域函数单元测试。
/// 验证连续正确升级、连续错误降级、边界值。
/// </summary>
public class XySpatialSpanAdaptiveTests
{
    [Fact]
    public void AdjustPathLength_EmptyList_ReturnsCurrent()
    {
        Assert.Equal(3, XySpatialSpanAdaptive.AdjustPathLength(3, new List<bool>()));
    }

    [Fact]
    public void AdjustPathLength_ThreeCorrect_ReturnsUpgraded()
    {
        var results = new List<bool> { true, true, true };
        Assert.Equal(4, XySpatialSpanAdaptive.AdjustPathLength(3, results));
    }

    [Fact]
    public void AdjustPathLength_TwoErrors_ReturnsDowngraded()
    {
        var results = new List<bool> { false, false };
        Assert.Equal(3, XySpatialSpanAdaptive.AdjustPathLength(4, results));
    }

    [Fact]
    public void AdjustPathLength_AtMax_DoesNotUpgrade()
    {
        var results = new List<bool> { true, true, true };
        Assert.Equal(8, XySpatialSpanAdaptive.AdjustPathLength(8, results));
    }

    [Fact]
    public void AdjustPathLength_AtMin_DoesNotDowngrade()
    {
        var results = new List<bool> { false, false };
        Assert.Equal(3, XySpatialSpanAdaptive.AdjustPathLength(3, results));
    }

    [Fact]
    public void AdjustPathLength_Mixed_ReturnsSame()
    {
        var results = new List<bool> { true, false, true };
        Assert.Equal(4, XySpatialSpanAdaptive.AdjustPathLength(4, results));
    }

    [Fact]
    public void AdjustPathLength_TwoCorrect_NotEnoughForUpgrade()
    {
        var results = new List<bool> { true, true };
        Assert.Equal(3, XySpatialSpanAdaptive.AdjustPathLength(3, results));
    }
}

/// <summary>
/// 数字倒背自适应难度领域函数单元测试。
/// 验证连续正确升级、错误降级、边界值。
/// </summary>
public class XyDigitBackwardAdaptiveTests
{
    [Fact]
    public void AdjustLength_CorrectAndConsecutive_ReturnsUpgraded()
    {
        Assert.Equal(4, XyDigitBackwardAdaptive.AdjustLength(3, lastCorrect: true, consecutiveCorrect: 2));
    }

    [Fact]
    public void AdjustLength_CorrectButNotConsecutive_ReturnsSame()
    {
        Assert.Equal(3, XyDigitBackwardAdaptive.AdjustLength(3, lastCorrect: true, consecutiveCorrect: 1));
    }

    [Fact]
    public void AdjustLength_Incorrect_ReturnsDowngraded()
    {
        Assert.Equal(3, XyDigitBackwardAdaptive.AdjustLength(4, lastCorrect: false, consecutiveCorrect: 0));
    }

    [Fact]
    public void AdjustLength_AtMax_DoesNotUpgrade()
    {
        Assert.Equal(7, XyDigitBackwardAdaptive.AdjustLength(7, lastCorrect: true, consecutiveCorrect: 3));
    }

    [Fact]
    public void AdjustLength_AtMin_DoesNotDowngrade()
    {
        Assert.Equal(2, XyDigitBackwardAdaptive.AdjustLength(2, lastCorrect: false, consecutiveCorrect: 0));
    }
}
