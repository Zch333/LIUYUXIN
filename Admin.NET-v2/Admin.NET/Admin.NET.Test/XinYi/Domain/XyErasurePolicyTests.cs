using Admin.NET.Application;
using Xunit;

namespace Admin.NET.Test.XinYi.Domain;

/// <summary>
/// 个人数据擦除逐表策略单元测试。
/// 锁定审阅报告 P1-2 修复："删除申请"= 撤回直接身份绑定 + 逐表策略，
/// 直接标识符擦除、科研结果匿名保留、法定/审计记录最小化保留。
/// </summary>
public class XyErasurePolicyTests
{
    [Theory]
    // 直接标识符所在表必须擦除
    [InlineData("xy_participant", XyErasureStrategy.Erase)]
    [InlineData("sys_user", XyErasureStrategy.Erase)]
    [InlineData("xy_guardian_consent", XyErasureStrategy.Erase)]
    [InlineData("xy_training_plan", XyErasureStrategy.Erase)]
    // 科研结果数据匿名保留
    [InlineData("xy_training_session", XyErasureStrategy.RetainAnonymized)]
    [InlineData("xy_training_trial", XyErasureStrategy.RetainAnonymized)]
    [InlineData("xy_scale_response", XyErasureStrategy.RetainAnonymized)]
    [InlineData("xy_scale_answer", XyErasureStrategy.RetainAnonymized)]
    [InlineData("xy_risk_alert", XyErasureStrategy.RetainAnonymized)]
    [InlineData("xy_point_ledger", XyErasureStrategy.RetainAnonymized)]
    // 法定/审计记录最小化保留
    [InlineData("xy_consent_record", XyErasureStrategy.RetainMinimal)]
    [InlineData("xy_audit_event", XyErasureStrategy.RetainMinimal)]
    [InlineData("xy_export_download_log", XyErasureStrategy.RetainMinimal)]
    [InlineData("xy_data_request", XyErasureStrategy.RetainMinimal)]
    public void TableStrategies_MatchesExpectedPolicy(string table, XyErasureStrategy expected)
    {
        Assert.True(XyErasurePolicy.TableStrategies.TryGetValue(table, out var actual), $"缺少 {table} 的擦除策略");
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void TableStrategies_CoversAllPersonalDataBearingTables()
    {
        // 审阅报告 P1-2 点名未处理的关联表必须全部纳入策略目录
        string[] reviewNamedTables =
        [
            "xy_training_session", "xy_training_trial", "xy_scale_answer",
            "xy_scale_response", "xy_risk_alert", "xy_consent_record",
            "xy_guardian_consent", "xy_audit_event", "xy_point_ledger"
        ];

        foreach (var table in reviewNamedTables)
            Assert.True(XyErasurePolicy.TableStrategies.ContainsKey(table), $"审阅点名表 {table} 未纳入逐表策略");
    }

    [Fact]
    public void BuildDeletionAuditSummary_IsHonestAboutRetention()
    {
        var summary = XyErasurePolicy.BuildDeletionAuditSummary(42, "家长要求");

        // 审计措辞必须明确"去标识化 + 匿名保留"，不得暗示完整物理删除
        Assert.Contains("去标识化", summary);
        Assert.Contains("保留", summary);
        Assert.Contains("RequestId=42", summary);
        Assert.DoesNotContain("物理删除", summary);
    }
}
