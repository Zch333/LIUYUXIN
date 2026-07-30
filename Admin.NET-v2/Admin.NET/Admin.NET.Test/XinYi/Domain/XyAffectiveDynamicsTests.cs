using Admin.NET.Application;
using Xunit;

namespace Admin.NET.Test.XinYi.Domain;

/// <summary>
/// XyAffectiveDynamics 纯函数单元测试（BLUE.MD 10B.6 补丁 F，AR(1) 情绪惯性）。
/// 无人值守可运行：--filter "FullyQualifiedName~XyAffectiveDynamicsTests"。
/// </summary>
public class XyAffectiveDynamicsTests
{
    [Fact]
    public void Analyze_InsufficientSamples_ReturnsInsufficient()
    {
        var d = XyAffectiveDynamics.Analyze(new double[] { 3, 4, 5 });
        Assert.False(d.HasEnoughData);
        Assert.Equal(0, d.Inertia);
    }

    [Fact]
    public void Analyze_SmoothMonotonicSeries_HasHighInertia()
    {
        // 平滑单调序列 → 强正一阶自相关（惯性偏高）。
        // 手算校验：{2..10}(n=9) 的 lag-1 自相关 = (40/9)/(60/9) ≈ 0.667 > 0.6 阈值。
        var d = XyAffectiveDynamics.Analyze(new double[] { 2, 3, 4, 5, 6, 7, 8, 9, 10 });
        Assert.True(d.HasEnoughData);
        Assert.True(d.Inertia > XyAffectiveDynamics.HighInertiaThreshold);
    }

    [Fact]
    public void DeriveAlert_TodayFarAbovePersonalBaseline_EscalatesAtLeastYellow()
    {
        // 长期低压力后当日骤升 → 个体内基线显著偏移
        var d = XyAffectiveDynamics.Analyze(new double[] { 2, 2, 2, 2, 2, 9 });
        var (level, _) = XyAffectiveDynamics.DeriveAlert(d, trainingInterrupted: false);
        Assert.True(level >= XyRiskLevelEnum.Yellow);
    }

    [Fact]
    public void DeriveAlert_StableSeries_StaysGreen()
    {
        var d = XyAffectiveDynamics.Analyze(new double[] { 4, 5, 4, 5, 4, 5 });
        var (level, _) = XyAffectiveDynamics.DeriveAlert(d, trainingInterrupted: false);
        Assert.Equal(XyRiskLevelEnum.Green, level);
    }

    [Fact]
    public void MetacognitiveRestructuring_AlwaysPassesComplianceCheck()
    {
        // 补丁 A：元认知重构文案必然通过非诊断化校验
        Assert.True(XyFeedbackGenerator.IsCompliant(XyFeedbackGenerator.MetacognitiveRestructuring(0.9, true)));
        Assert.True(XyFeedbackGenerator.IsCompliant(XyFeedbackGenerator.MetacognitiveRestructuring(0.5, false)));
        Assert.True(XyFeedbackGenerator.IsCompliant(XyFeedbackGenerator.MetacognitiveRestructuring(0.2, false)));
    }
}
