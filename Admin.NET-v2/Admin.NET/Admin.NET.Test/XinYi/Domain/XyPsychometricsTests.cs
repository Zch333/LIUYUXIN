using Admin.NET.Application;
using Xunit;

namespace Admin.NET.Test.XinYi.Domain;

/// <summary>心理测量学纯函数单测（BLUE.MD 10B.4 / 3.12.5 P0）。</summary>
public class XyPsychometricsTests
{
    [Fact]
    public void CronbachAlpha_PerfectParallelItems_IsOne()
    {
        // 3 道完全平行题（分值相同）→ α = 1
        IReadOnlyList<IReadOnlyList<double>> matrix =
        [
            [1, 1, 1],
            [2, 2, 2],
            [3, 3, 3],
            [4, 4, 4]
        ];
        var alpha = XyPsychometrics.CronbachAlpha(matrix);
        Assert.InRange(alpha, 0.999, 1.001);
    }

    [Fact]
    public void CronbachAlpha_RejectsTooFewItems()
    {
        IReadOnlyList<IReadOnlyList<double>> matrix = [[1], [2]];
        Assert.Throws<ArgumentException>(() => XyPsychometrics.CronbachAlpha(matrix));
    }

    [Fact]
    public void EvaluateReliableChange_LargeDrop_IsReliableDecrease_AndImprovementWhenLowerIsBetter()
    {
        // SD=10, r=0.9 → SEM≈3.162, SE_diff≈4.472; delta=-20 → RCI≈-4.47
        var result = XyPsychometrics.EvaluateReliableChange(
            preScore: 40,
            postScore: 20,
            reliability: 0.9,
            sampleSd: 10,
            lowerIsBetter: true);

        Assert.True(result.IsReliable);
        Assert.Equal("reliable_decrease", result.Category);
        Assert.Equal("改善", result.DirectionLabel);
        Assert.True(result.Rci < -1.96);
        Assert.DoesNotContain("诊断", result.ResearchLabel);
        Assert.DoesNotContain("焦虑症", result.ResearchLabel);
    }

    [Fact]
    public void EvaluateReliableChange_SmallChange_IsStable()
    {
        var result = XyPsychometrics.EvaluateReliableChange(
            preScore: 20,
            postScore: 21,
            reliability: 0.85,
            sampleSd: 8);

        Assert.False(result.IsReliable);
        Assert.Equal("stable", result.Category);
        Assert.Equal("稳定", result.DirectionLabel);
    }

    [Fact]
    public void EvaluateReliableChange_InvalidReliability_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            XyPsychometrics.EvaluateReliableChange(10, 12, reliability: 1.0, sampleSd: 5));
    }

    [Fact]
    public void MeetsMcid_LowerIsBetter()
    {
        Assert.True(XyPsychometrics.MeetsMcid(30, 24, mcid: 5, lowerIsBetter: true));
        Assert.False(XyPsychometrics.MeetsMcid(30, 27, mcid: 5, lowerIsBetter: true));
    }

    [Fact]
    public void SampleStandardDeviation_KnownValues()
    {
        // 2,4,4,4,5,5,7,9 → mean=5, sample SD ≈ 2.138
        var sd = XyPsychometrics.SampleStandardDeviation([2, 4, 4, 4, 5, 5, 7, 9]);
        Assert.InRange(sd, 2.0, 2.3);
    }

    [Fact]
    public void StudentSafeChangeNote_IsNonDiagnostic()
    {
        var note = XyPsychometrics.StudentSafeChangeNote();
        foreach (var term in XyFeedbackGenerator.ForbiddenTerms)
            Assert.DoesNotContain(term, note);
    }

    [Fact]
    public void ResolveReliability_UsesAlphaWhenValid()
    {
        Assert.Equal(0.91, XyPsychometrics.ResolveReliability(0.91));
        Assert.Equal(XyPsychometrics.DefaultReliability, XyPsychometrics.ResolveReliability(null));
        Assert.Equal(XyPsychometrics.DefaultReliability, XyPsychometrics.ResolveReliability(0));
        Assert.Equal(XyPsychometrics.DefaultReliability, XyPsychometrics.ResolveReliability(1.0));
    }

    [Fact]
    public void AnnotateResponse_UsesFullSampleSd_AndAlpha_AndMcid()
    {
        // 固定全量 SD=10、α=0.9；与分页无关：同一输入必得同一 RCI
        var a = XyPsychometrics.AnnotateResponse(
            postScore: 20, baselineScore: 40, sampleSd: 10, cronbachAlpha: 0.9, lowerIsBetter: true);
        var b = XyPsychometrics.AnnotateResponse(
            postScore: 20, baselineScore: 40, sampleSd: 10, cronbachAlpha: 0.9, lowerIsBetter: true);

        Assert.Equal(a.ReliableChangeIndex, b.ReliableChangeIndex);
        Assert.True(a.ReliableChangeIndex < -1.96);
        Assert.Equal(0.9, a.CronbachAlpha);
        Assert.Equal(0.9, a.ReliabilityUsed);
        Assert.Equal(10, a.SampleSd);
        Assert.True(a.MeetsMcid);
        Assert.Equal(XyPsychometrics.DefaultMcidFromSd(10), a.McidThreshold);
        Assert.Equal("改善", a.ReliableChangeDirection);
    }

    [Fact]
    public void AnnotateResponse_WithoutBaseline_StillReturnsAlphaAndSd()
    {
        var ann = XyPsychometrics.AnnotateResponse(
            postScore: 15, baselineScore: null, sampleSd: 8, cronbachAlpha: 0.88);
        Assert.Null(ann.ReliableChangeIndex);
        Assert.Null(ann.MeetsMcid);
        Assert.Equal(0.88, ann.CronbachAlpha);
        Assert.Equal(8, ann.SampleSd);
        Assert.Equal(0.88, ann.ReliabilityUsed);
    }

    [Fact]
    public void TryCronbachAlpha_ReturnsNull_WhenInsufficient()
    {
        Assert.Null(XyPsychometrics.TryCronbachAlpha([[1, 2]])); // 仅 1 人
        Assert.Null(XyPsychometrics.TryCronbachAlpha([[1], [2]])); // 仅 1 题
    }

    [Fact]
    public void AnnotateResponse_DifferentSd_ChangesRci_ProvingSdIsInputNotPageLocal()
    {
        var narrow = XyPsychometrics.AnnotateResponse(20, 40, sampleSd: 5, cronbachAlpha: 0.9);
        var wide = XyPsychometrics.AnnotateResponse(20, 40, sampleSd: 20, cronbachAlpha: 0.9);
        Assert.True(Math.Abs(narrow.ReliableChangeIndex!.Value) > Math.Abs(wide.ReliableChangeIndex!.Value));
    }
}
