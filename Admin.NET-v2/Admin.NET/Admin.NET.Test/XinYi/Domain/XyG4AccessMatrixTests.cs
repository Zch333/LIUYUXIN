using Admin.NET.Application;
using Xunit;

namespace Admin.NET.Test.XinYi.Domain;

/// <summary>
/// G4 权限/锁库矩阵回归（Domain 层，可无人值守）。
/// 对应「越权 403 / 锁库拒写 / Demo 仅脱敏」的纯函数不变量。
/// HTTP 层仍由 [XyAuthorize] + Ensure* 接线；此处锁定策略不变量防止回归。
/// </summary>
public class XyG4AccessMatrixTests
{
    [Theory]
    [InlineData("xinyi_demo_viewer", false)]
    [InlineData("xinyi_data_analyst", false)]
    [InlineData("xinyi_pi", true)]
    [InlineData("xinyi_project_owner", true)]
    [InlineData("superadmin", true)]
    public void RawResearchData_RoleMatrix(string role, bool expected)
    {
        var isSuper = role.Equals("superadmin", StringComparison.OrdinalIgnoreCase);
        var roles = isSuper ? Array.Empty<string>() : new[] { role };
        Assert.Equal(expected, XyResearchAccessPolicy.CanViewRawResearchData(roles, isSuperAdmin: isSuper));
    }

    [Theory]
    [InlineData("xinyi_demo_viewer", false)]
    [InlineData("xinyi_data_analyst", false)]
    [InlineData("xinyi_pi", true)]
    [InlineData("xinyi_project_owner", true)]
    public void ManageResearch_RoleMatrix(string role, bool expected)
    {
        Assert.Equal(expected, XyResearchAccessPolicy.CanManageResearch(new[] { role }));
    }

    [Fact]
    public void DataLock_WriteForbidden_WhenLocked()
    {
        var decision = XyDataLockGuard.DecideWriteAccess(
            hasActiveLock: true,
            blockedDataDescription: "训练 Session / Trial",
            errorMessage: "项目已锁库，原始训练和测评数据不可修改");

        Assert.True(decision.IsWriteForbidden);
        Assert.Equal(XyDataLockGuard.WriteBlockedAuditAction, decision.AuditAction);
        Assert.Contains("训练 Session", decision.AuditSummary);
    }

    [Fact]
    public void DataLock_WriteAllowed_WhenUnlocked()
    {
        var decision = XyDataLockGuard.DecideWriteAccess(false, "any", "msg");
        Assert.False(decision.IsWriteForbidden);
    }

    [Fact]
    public void DemoViewer_CannotViewRaw_IsInvariant()
    {
        // Demo 角色永不进入 CanViewRawResearchData —— P1-6 强约束
        Assert.False(XyResearchAccessPolicy.CanViewRawResearchData(
            new[] { XyResearchAccessPolicy.DemoViewerRoleCode }));
        Assert.True(XyResearchAccessPolicy.CanAccessResearch(
            new[] { XyResearchAccessPolicy.DemoViewerRoleCode }));
    }

    [Fact]
    public void TrialIntegrity_RejectsTamper_IsFailFast()
    {
        var digests = new[] { new XyTrialIntegrity.TrialDigest(1, 300, true) };
        var sig = XyTrialIntegrity.ComputeSignature("tok", 9, 1, 1, digests);
        Assert.False(XyTrialIntegrity.Verify("tok", 9, 1, 1,
            new[] { new XyTrialIntegrity.TrialDigest(1, 999, true) }, sig));
    }
}
