using Admin.NET.Application;
using Xunit;

namespace Admin.NET.Test.XinYi.Domain;

/// <summary>
/// 导出用途/来源守卫单元测试。
/// 锁定审阅报告 review-2 P0-1 修复：科研申请数据集类型收敛为封闭枚举白名单；
/// 个人数据任务（含存量前缀格式）在任何通道判定中都不会落入科研侧。
/// </summary>
public class XyExportPurposeGuardTests
{
    [Theory]
    // 封闭枚举内的数据集（含前端现用值与历史别名）
    [InlineData("TrialLongTable")]
    [InlineData("TrainingTrialDetails")]
    [InlineData("TrainingSession")]
    [InlineData("SessionSummary")]
    [InlineData("ScaleResponse")]
    [InlineData("ScaleResponses")]
    [InlineData("ScaleLongTable")]
    [InlineData("ParticipantInfo")]
    [InlineData("Participants")]
    [InlineData("DataIntegrity")]
    [InlineData("Integrity")]
    [InlineData(" triallongtable ")] // 大小写与首尾空白不敏感
    public void IsAllowedResearchDatasetType_Whitelisted_ReturnsTrue(string datasetType)
    {
        Assert.True(XyExportPurposeGuard.IsAllowedResearchDatasetType(datasetType));
    }

    [Theory]
    // 用途混淆攻击面：个人数据前缀 / 未知字符串 / 空值一律拒绝
    [InlineData("PersonalData:456")]
    [InlineData("personaldata:1")]
    [InlineData("PERSONALDATA:99")]
    [InlineData("PersonalData")]
    [InlineData("DropTable;--")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void IsAllowedResearchDatasetType_NotWhitelisted_ReturnsFalse(string? datasetType)
    {
        Assert.False(XyExportPurposeGuard.IsAllowedResearchDatasetType(datasetType));
    }

    [Fact]
    public void ResolveEffectivePurpose_StoredFieldWins()
    {
        // 新模型：Purpose 字段显式落库
        Assert.Equal(XyExportPurpose.SubjectAccessRequest,
            XyExportPurposeGuard.ResolveEffectivePurpose(XyExportPurpose.SubjectAccessRequest, "TrialLongTable"));
        Assert.Equal(XyExportPurpose.ResearchDeidentified,
            XyExportPurposeGuard.ResolveEffectivePurpose(XyExportPurpose.ResearchDeidentified, "TrialLongTable"));
    }

    [Fact]
    public void ResolveEffectivePurpose_LegacyPrefixFallsBackToSubjectAccess()
    {
        // 存量任务：Purpose 字段默认 Research，但 DatasetType 前缀仍标识个人数据 → 必须按 SAR 兜底
        Assert.Equal(XyExportPurpose.SubjectAccessRequest,
            XyExportPurposeGuard.ResolveEffectivePurpose(XyExportPurpose.ResearchDeidentified, "PersonalData:456"));
    }

    [Fact]
    public void IsResearchChannelAllowed_BlocksSubjectAccessInBothModels()
    {
        Assert.False(XyExportPurposeGuard.IsResearchChannelAllowed(XyExportPurpose.SubjectAccessRequest, "PersonalData:1"));
        Assert.False(XyExportPurposeGuard.IsResearchChannelAllowed(XyExportPurpose.ResearchDeidentified, "PersonalData:1"));
        Assert.True(XyExportPurposeGuard.IsResearchChannelAllowed(XyExportPurpose.ResearchDeidentified, "TrialLongTable"));
    }
}
