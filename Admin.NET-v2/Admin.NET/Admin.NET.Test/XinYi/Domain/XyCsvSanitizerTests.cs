using Admin.NET.Application;
using Xunit;

namespace Admin.NET.Test.XinYi.Domain;

/// <summary>
/// CSV 公式注入消毒单元测试。
/// 锁定审阅报告 P1-6 修复：OWASP 危险起始字符必须被中和，数值单元格豁免，quoting 行为不回归。
/// </summary>
public class XyCsvSanitizerTests
{
    [Theory]
    [InlineData("=HYPERLINK(\"http://evil\",\"x\")")]
    [InlineData("+SUM(A1:A2)")]
    [InlineData("@info")]
    [InlineData("\tcmd")]
    [InlineData("\rcmd")]
    [InlineData("\ncmd")]
    [InlineData("-not-a-number")]  // 以 - 开头的非数值文本仍是注入面
    public void NeutralizeFormula_DangerousPrefix_GetsSingleQuotePrefixed(string malicious)
    {
        var result = XyCsvSanitizer.NeutralizeFormula(malicious);

        Assert.StartsWith("'", result);
        Assert.EndsWith(malicious, result);
    }

    [Theory]
    [InlineData("-0.68")]       // 负反应时偏离等合法数值
    [InlineData("-123")]
    [InlineData("+1.5")]
    public void NeutralizeFormula_NumericCell_IsExempt(string numeric)
    {
        Assert.Equal(numeric, XyCsvSanitizer.NeutralizeFormula(numeric));
    }

    [Theory]
    [InlineData("普通文本")]
    [InlineData("Participant-001")]
    public void NeutralizeFormula_SafeText_PassesThrough(string safe)
    {
        Assert.Equal(safe, XyCsvSanitizer.NeutralizeFormula(safe));
    }

    [Fact]
    public void NeutralizeFormula_NullOrEmpty_ReturnsEmpty()
    {
        Assert.Equal(string.Empty, XyCsvSanitizer.NeutralizeFormula(null));
        Assert.Equal(string.Empty, XyCsvSanitizer.NeutralizeFormula(string.Empty));
    }

    [Fact]
    public void Escape_FormulaInjection_IsNeutralized()
    {
        var result = XyCsvSanitizer.Escape("=cmd|'/c calc'!A1");

        Assert.StartsWith("'=", result);
    }

    [Fact]
    public void Escape_CommaAndQuote_StillQuoted()
    {
        Assert.Equal("\"a,b\"", XyCsvSanitizer.Escape("a,b"));
        Assert.Equal("\"say \"\"hi\"\"\"", XyCsvSanitizer.Escape("say \"hi\""));
    }

    [Fact]
    public void Escape_Newline_StillQuoted()
    {
        Assert.Equal("\"line1\nline2\"", XyCsvSanitizer.Escape("line1\nline2"));
    }

    [Fact]
    public void Escape_NullOrEmpty_ReturnsEmpty()
    {
        Assert.Equal(string.Empty, XyCsvSanitizer.Escape(null));
        Assert.Equal(string.Empty, XyCsvSanitizer.Escape(string.Empty));
    }
}
