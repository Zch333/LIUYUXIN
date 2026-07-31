using Admin.NET.Application;
using Xunit;

namespace Admin.NET.Test.XinYi.Domain;

/// <summary>
/// 科研导出字段策略单元测试。
/// 锁定审阅报告 P1-1 修复：科研去标识化导出必须删除/泛化可关联标识列
/// （ParticipantNo、SchoolId、ClassId、精确时间戳），数据主体访问导出保持完整。
/// </summary>
public class XyExportFieldPolicyTests
{
    [Theory]
    [InlineData("PersonalData:123", XyExportPurpose.SubjectAccessRequest)]
    [InlineData("personaldata:1", XyExportPurpose.SubjectAccessRequest)]
    [InlineData("ParticipantInfo", XyExportPurpose.ResearchDeidentified)]
    [InlineData("TrainingTrialDetails", XyExportPurpose.ResearchDeidentified)]
    [InlineData("ScaleResponse", XyExportPurpose.ResearchDeidentified)]
    [InlineData(null, XyExportPurpose.ResearchDeidentified)] // 未知类型默认严格策略（Fail Safe）
    [InlineData("", XyExportPurpose.ResearchDeidentified)]
    public void ResolvePurpose_MapsDatasetType(string? datasetType, XyExportPurpose expected)
    {
        Assert.Equal(expected, XyExportFieldPolicy.ResolvePurpose(datasetType));
    }

    [Fact]
    public void ApplyPolicy_ParticipantDeidentified_RemovesRelinkableColumns()
    {
        var rows = new List<Dictionary<string, object>>
        {
            new()
            {
                ["SubjectKey"] = "abc",
                ["ParticipantNo"] = "RCT2026-0001",
                ["ProjectId"] = 10L,
                ["SchoolId"] = 3L,
                ["ClassId"] = 7L,
                ["GradeName"] = "初二",
                ["Gender"] = "女",
                ["AgeRange"] = "12-14岁",
                ["IsMinor"] = true,
                ["ConsentStatus"] = 1,
                ["GuardianConsentStatus"] = 1,
                ["RctGroupId"] = 5L,
                ["RiskLevel"] = 2,
                ["Status"] = 3
            }
        };

        var result = XyExportFieldPolicy.ApplyPolicy(rows, XyExportFieldPolicy.Participants, XyExportPurpose.ResearchDeidentified);
        var row = Assert.Single(result);

        // 准标识符与敏感画像列必须删除
        Assert.DoesNotContain("ParticipantNo", row.Keys);
        Assert.DoesNotContain("SchoolId", row.Keys);
        Assert.DoesNotContain("ClassId", row.Keys);
        Assert.DoesNotContain("GradeName", row.Keys);
        Assert.DoesNotContain("ConsentStatus", row.Keys);
        Assert.DoesNotContain("GuardianConsentStatus", row.Keys);
        Assert.DoesNotContain("RiskLevel", row.Keys);
        // 纵向分析必需字段保留
        Assert.Equal("abc", row["SubjectKey"]);
        Assert.Equal(10L, row["ProjectId"]);
        Assert.Equal("女", row["Gender"]);
        Assert.Equal("12-14岁", row["AgeRange"]);
        Assert.Equal(5L, row["RctGroupId"]);
        Assert.Equal(3, row["Status"]);
    }

    [Fact]
    public void ApplyPolicy_SessionDeidentified_GeneralizesTimestampsAndDerivesDuration()
    {
        var start = new DateTime(2026, 7, 20, 14, 30, 15, 123);
        var end = start.AddMilliseconds(90500);
        var rows = new List<Dictionary<string, object>>
        {
            new()
            {
                ["SessionKey"] = "s1",
                ["SubjectKey"] = "p1",
                ["ParticipantNo"] = "RCT2026-0001",
                ["StartTime"] = start,
                ["EndTime"] = end,
                ["TotalTrialsCount"] = 60
            }
        };

        var result = XyExportFieldPolicy.ApplyPolicy(rows, XyExportFieldPolicy.Sessions, XyExportPurpose.ResearchDeidentified);
        var row = Assert.Single(result);

        Assert.DoesNotContain("ParticipantNo", row.Keys);
        // 精确时间戳泛化到日精度
        Assert.Equal("2026-07-20", row["StartTime"]);
        Assert.Equal("2026-07-20", row["EndTime"]);
        // 墙钟泛化前派生会话时长，保留分析价值
        Assert.Equal(90500L, row["SessionDurationMs"]);
        Assert.Equal(60, row["TotalTrialsCount"]);
    }

    [Fact]
    public void ApplyPolicy_TrialDeidentified_GeneralizesWallClockButKeepsReactionMetrics()
    {
        var showTime = new DateTime(2026, 7, 20, 14, 30, 15, 123);
        var rows = new List<Dictionary<string, object>>
        {
            new()
            {
                ["TrialKey"] = "t1",
                ["ParticipantNo"] = "RCT2026-0001",
                ["ActualShowTime"] = showTime,
                ["ResponseTime"] = showTime.AddMilliseconds(450),
                ["ReactionTimeMs"] = 450,
                ["IsCorrect"] = true
            }
        };

        var result = XyExportFieldPolicy.ApplyPolicy(rows, XyExportFieldPolicy.Trials, XyExportPurpose.ResearchDeidentified);
        var row = Assert.Single(result);

        Assert.DoesNotContain("ParticipantNo", row.Keys);
        Assert.Equal("2026-07-20", row["ActualShowTime"]);
        Assert.Equal("2026-07-20", row["ResponseTime"]);
        // 毫秒级反应指标是科研结果变量本身，必须原样保留
        Assert.Equal(450, row["ReactionTimeMs"]);
        Assert.Equal(true, row["IsCorrect"]);
    }

    [Fact]
    public void ApplyPolicy_SubjectAccessRequest_KeepsEverythingUntouched()
    {
        var rows = new List<Dictionary<string, object>>
        {
            new()
            {
                ["ParticipantNo"] = "RCT2026-0001",
                ["SchoolId"] = 3L,
                ["StartTime"] = new DateTime(2026, 7, 20, 14, 30, 15)
            }
        };

        var result = XyExportFieldPolicy.ApplyPolicy(rows, XyExportFieldPolicy.Participants, XyExportPurpose.SubjectAccessRequest);

        // 数据主体访问导出返回原行集合（不删除、不泛化）
        Assert.Same(rows, result);
        Assert.Equal("RCT2026-0001", result[0]["ParticipantNo"]);
        Assert.Equal(3L, result[0]["SchoolId"]);
        Assert.Equal(new DateTime(2026, 7, 20, 14, 30, 15), result[0]["StartTime"]);
    }

    [Fact]
    public void ApplyPolicy_Deidentified_DoesNotMutateInputRows()
    {
        var original = new Dictionary<string, object>
        {
            ["ParticipantNo"] = "RCT2026-0001",
            ["SubjectKey"] = "abc"
        };
        var rows = new List<Dictionary<string, object>> { original };

        var result = XyExportFieldPolicy.ApplyPolicy(rows, XyExportFieldPolicy.Participants, XyExportPurpose.ResearchDeidentified);

        // 不可变变换：入参行必须原样保留（函数式核心无副作用）
        Assert.True(original.ContainsKey("ParticipantNo"));
        Assert.DoesNotContain("ParticipantNo", result[0].Keys);
        Assert.NotSame(original, result[0]);
    }

    [Fact]
    public void ApplyPolicy_EmptyRows_ReturnsEmpty()
    {
        var result = XyExportFieldPolicy.ApplyPolicy([], XyExportFieldPolicy.Trials, XyExportPurpose.ResearchDeidentified);
        Assert.Empty(result);
    }
}
