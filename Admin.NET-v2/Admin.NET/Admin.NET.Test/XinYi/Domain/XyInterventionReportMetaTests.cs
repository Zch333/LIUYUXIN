using Admin.NET.Application;
using Xunit;

namespace Admin.NET.Test.XinYi.Domain;

/// <summary>CONSORT-EHEALTH / TIDieR 元数据纯函数单测（3.12.5 / BLUE 10B.7-J）。</summary>
public class XyInterventionReportMetaTests
{
    [Fact]
    public void BuildTidierFields_ContainsRequiredCodes()
    {
        var fields = XyInterventionReportMeta.BuildTidierFields("演示项目", 18, 12);
        var codes = fields.Select(f => f.Code).ToHashSet(StringComparer.Ordinal);
        Assert.Contains("TIDieR.1", codes);
        Assert.Contains("TIDieR.8", codes);
        Assert.Contains("CONSORT-EHEALTH.NonDiagnostic", codes);
        Assert.Contains("18", fields.First(f => f.Code == "TIDieR.8").Value);
        Assert.Contains("12", fields.First(f => f.Code == "TIDieR.8").Value);
    }

    [Fact]
    public void BuildTidierFields_DefaultDose_IsFiveMinuteMicroTraining()
    {
        var fields = XyInterventionReportMeta.BuildTidierFields();
        var dose = fields.First(f => f.Code == "TIDieR.8").Value;
        Assert.Contains("5 分钟", dose);
        Assert.Contains("20", dose);
    }

    [Fact]
    public void ResolveProtocol_ReadsJson_OrFallsBack()
    {
        var (s1, m1) = XyInterventionReportMeta.ResolveProtocol(null);
        Assert.Equal(20, s1);
        Assert.Equal(5, m1);

        var (s2, m2) = XyInterventionReportMeta.ResolveProtocol(
            """{"plannedSessions":12,"sessionMinutes":5}""");
        Assert.Equal(12, s2);
        Assert.Equal(5, m2);

        var (s3, m3) = XyInterventionReportMeta.ResolveProtocol("{not-json");
        Assert.Equal(20, s3);
        Assert.Equal(5, m3);
    }

    [Fact]
    public void BuildTidierFields_OverrideWins()
    {
        var fields = XyInterventionReportMeta.BuildTidierFields(
            overrides: new Dictionary<string, string> { ["TIDieR.1"] = "自定义干预名" });
        Assert.Equal("自定义干预名", fields.First(f => f.Code == "TIDieR.1").Value);
    }

    [Fact]
    public void ToWatermarkLines_PrefixHashAndNonDiagnostic()
    {
        var lines = XyInterventionReportMeta.ToWatermarkLines(
            XyInterventionReportMeta.BuildTidierFields());
        Assert.True(lines.Count > 5);
        Assert.All(lines, line => Assert.StartsWith("#", line));
        var joined = string.Join('\n', lines);
        Assert.DoesNotContain("焦虑症", joined);
        Assert.DoesNotContain("必须治疗", joined);
        Assert.Contains("NonDiagnostic", joined);
    }

    [Fact]
    public void EscapeCsvFragment_QuotesCommaAndQuotes()
    {
        Assert.Equal("plain", XyInterventionReportMeta.EscapeCsvFragment("plain"));
        Assert.Equal("\"a,b\"", XyInterventionReportMeta.EscapeCsvFragment("a,b"));
        Assert.Equal("\"say \"\"hi\"\"\"", XyInterventionReportMeta.EscapeCsvFragment("say \"hi\""));
    }

    [Fact]
    public void ToFlatMap_KeysMatchCodes()
    {
        var fields = XyInterventionReportMeta.BuildTidierFields();
        var map = XyInterventionReportMeta.ToFlatMap(fields);
        Assert.Equal(fields.Count, map.Count);
        Assert.Equal(fields[0].Value, map[fields[0].Code]);
    }
}
