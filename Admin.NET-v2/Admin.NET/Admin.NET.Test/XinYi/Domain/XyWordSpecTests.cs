using Admin.NET.Application;
using Xunit;

namespace Admin.NET.Test.XinYi.Domain;

/// <summary>
/// 申报书全功能对标单元测试：五套标准量表种子、动态负荷安全阀、星尘文创目录、伦理与知情同意条款。
/// </summary>
public class XyWordSpecTests
{
    [Fact]
    public void WordSpecScales_ContainAllFiveRequiredScalesWithExpectedQuestionAndOptionCounts()
    {
        var scales = new XyWordSpecScaleSeedData().HasData().ToList();
        var questions = new XyWordSpecScaleQuestionSeedData().HasData().ToList();
        var options = new XyWordSpecScaleOptionSeedData().HasData().ToList();

        Assert.Equal(5, scales.Count);
        Assert.Contains(scales, s => s.Code == "SAI-C-15");
        Assert.Contains(scales, s => s.Code == "SWMB-S");
        Assert.Contains(scales, s => s.Code == "LES-S");
        Assert.Contains(scales, s => s.Code == "NASA-TLX");
        Assert.Contains(scales, s => s.Code == "SUS");

        // 15 + 16 + 8 + 6 + 10 = 55 题，每题 5 个李克特选项 = 275 个选项
        Assert.Equal(55, questions.Count);
        Assert.Equal(275, options.Count);
        Assert.Equal(15, questions.Count(q => q.ScaleId == 1320200001001));
        Assert.Equal(16, questions.Count(q => q.ScaleId == 1320200001002));
        Assert.Equal(8,  questions.Count(q => q.ScaleId == 1320200001003));
        Assert.Equal(6,  questions.Count(q => q.ScaleId == 1320200001004));
        Assert.Equal(10, questions.Count(q => q.ScaleId == 1320200001005));

        // 幂等主键无冲突
        Assert.Equal(scales.Count, scales.Select(s => s.Id).Distinct().Count());
        Assert.Equal(questions.Count, questions.Select(q => q.Id).Distinct().Count());
        Assert.Equal(options.Count, options.Select(o => o.Id).Distinct().Count());
    }

    [Fact]
    public void RestDaySafetyValve_TriggersOnThreeLowAccuracySessionsOrTwoWeekSaicRise()
    {
        var lowAcc = XyEmotionSafetyValve.EvaluateRestDayRecommendation(
            new[] { 0.80, 0.45, 0.42, 0.38 },
            new[] { 46m, 47m, 47m });
        Assert.True(lowAcc.ShouldRest);
        Assert.Contains("休息1天", lowAcc.Message);
        Assert.True(XyFeedbackGenerator.IsCompliant(lowAcc.Message));

        var saicRise = XyEmotionSafetyValve.EvaluateRestDayRecommendation(
            new[] { 0.82, 0.85, 0.81 },
            new[] { 46m, 49m, 53m });
        Assert.True(saicRise.ShouldRest);
        Assert.True(XyFeedbackGenerator.IsCompliant(saicRise.Message));

        var stable = XyEmotionSafetyValve.EvaluateRestDayRecommendation(
            new[] { 0.78, 0.82, 0.85 },
            new[] { 48m, 47m, 46m });
        Assert.False(stable.ShouldRest);
        Assert.True(XyFeedbackGenerator.IsCompliant(stable.Message));
    }

    [Fact]
    public void StardustCatalog_ContainsMerchNotebookAndGeneratesAnonymousExplorerNames()
    {
        var notebook = XyStardustCatalog.Find("merch-notebook");
        Assert.NotNull(notebook);
        Assert.Equal(1000, notebook!.CostPoints);
        Assert.Null(XyStardustCatalog.Find("non-existent-item"));

        var rank1 = XyStardustCatalog.FormatAnonymousExplorerName(1);
        var rank2 = XyStardustCatalog.FormatAnonymousExplorerName(2);
        Assert.Contains("#01", rank1);
        Assert.Contains("#02", rank2);
        Assert.NotEqual(rank1, rank2);
    }

    [Fact]
    public void ConsentTemplate_ContainsEthicsApprovalHotlineAndRetentionCommitments()
    {
        var template = new XyPilotConsentTemplateSeedData().HasData().Single();
        Assert.Contains("SDNU2025-011-PSY", template.Content);
        Assert.Contains("0531-86180038", template.Content);
        Assert.Contains("90天", template.Content);
        Assert.Contains("48小时", template.Content);
    }
}
