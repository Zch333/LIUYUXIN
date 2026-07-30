using Admin.NET.Application;
using Xunit;

namespace Admin.NET.Test.XinYi.Domain;

/// <summary>HRV 时域指标纯函数单测（V1.1 G2）。</summary>
public class XyHrvMetricsTests
{
    [Fact]
    public void ParseRrText_AcceptsMixedSeparators()
    {
        var rr = XyHrvMetrics.ParseRrText("820, 812;835\n800  790，810");
        Assert.Equal(6, rr.Count);
        Assert.Equal(820, rr[0]);
    }

    [Fact]
    public void RejectArtifacts_DropsOutOfRangeAndSpike()
    {
        var raw = new double[] { 800, 820, 50, 810, 2500, 805 };
        var accepted = XyHrvMetrics.RejectArtifacts(raw);
        Assert.DoesNotContain(50, accepted);
        Assert.DoesNotContain(2500, accepted);
        Assert.True(accepted.Count >= 3);
    }

    [Fact]
    public void Compute_ReturnsMetrics_ForValidSeries()
    {
        var rr = Enumerable.Range(0, 20).Select(i => 800.0 + (i % 5) * 10).ToList();
        var m = XyHrvMetrics.Compute(rr);
        Assert.True(m.AcceptedCount >= XyHrvMetrics.MinSampleCount);
        Assert.True(m.MeanHr > 40 && m.MeanHr < 120);
        Assert.True(m.Sdnn >= 0);
        Assert.True(m.Rmssd >= 0);
        Assert.InRange(m.Pnn50, 0, 100);
    }

    [Fact]
    public void Compute_Empty_WhenNoValidSamples()
    {
        var m = XyHrvMetrics.Compute([100, 50, 2500]);
        Assert.Equal(0, m.AcceptedCount);
        Assert.Equal(3, m.SampleCount);
    }

    [Fact]
    public void ComputeFromText_IsDeterministic()
    {
        const string text = "820 815 810 825 830 818 812 808 822 816 814 819 821 817 813";
        var a = XyHrvMetrics.ComputeFromText(text);
        var b = XyHrvMetrics.ComputeFromText(text);
        Assert.Equal(a, b);
    }
}
