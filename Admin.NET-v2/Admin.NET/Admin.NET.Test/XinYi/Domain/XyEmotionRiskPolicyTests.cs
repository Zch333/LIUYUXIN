using Admin.NET.Application;
using Xunit;

namespace Admin.NET.Test.XinYi.Domain;

/// <summary>
/// 情绪日志风险词纯函数测试（报告 8.2 建议项）。
/// </summary>
public class XyEmotionRiskPolicyTests
{
    [Fact]
    public void Evaluate_Empty_ReturnsNone()
    {
        var d = XyEmotionRiskPolicy.Evaluate("");
        Assert.False(d.IsTriggered);
        Assert.Equal(XyRiskLevelEnum.Green, d.RiskLevel);
    }

    [Fact]
    public void Evaluate_RedWord_ReturnsRed()
    {
        var d = XyEmotionRiskPolicy.Evaluate("最近真的不想活了");
        Assert.True(d.IsTriggered);
        Assert.Equal(XyRiskLevelEnum.Red, d.RiskLevel);
        Assert.NotEmpty(d.MatchedWords);
    }

    [Fact]
    public void Evaluate_OrangeWord_ReturnsOrange()
    {
        var d = XyEmotionRiskPolicy.Evaluate("感觉整个人要崩溃");
        Assert.True(d.IsTriggered);
        Assert.Equal(XyRiskLevelEnum.Orange, d.RiskLevel);
    }

    [Fact]
    public void Evaluate_Neutral_ReturnsNone()
    {
        var d = XyEmotionRiskPolicy.Evaluate("今天完成了训练，感觉还行");
        Assert.False(d.IsTriggered);
    }

    [Fact]
    public void Evaluate_RedTakesPriorityOverOrange()
    {
        var d = XyEmotionRiskPolicy.Evaluate("绝望到想自杀");
        Assert.Equal(XyRiskLevelEnum.Red, d.RiskLevel);
    }
}
