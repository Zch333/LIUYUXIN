using Admin.NET.Application;
using Xunit;

namespace Admin.NET.Test.XinYi.Domain;

/// <summary>
/// 权限码目录契约测试（保留项 #16）。
/// 锁定菜单 Permission 字符串与角色域前缀映射，防止双轨漂移。
/// </summary>
public class XyPermissionCatalogTests
{
    [Fact]
    public void All_IsNonEmpty_NoDuplicates()
    {
        Assert.NotEmpty(XyPermissionCodes.All);
        Assert.Equal(XyPermissionCodes.All.Count, XyPermissionCodes.All.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void All_EveryCode_StartsWithXinyiPrefix()
    {
        foreach (var code in XyPermissionCodes.All)
        {
            Assert.StartsWith("xinyi:", code, StringComparison.Ordinal);
            Assert.DoesNotContain(' ', code);
        }
    }

    [Theory]
    [InlineData(XyPermissionCodes.ClientView, XyRole.Student)]
    [InlineData(XyPermissionCodes.ClientTraining, XyRole.Student)]
    [InlineData(XyPermissionCodes.TeacherDashboard, XyRole.Teacher)]
    [InlineData(XyPermissionCodes.TeacherRiskHandle, XyRole.Teacher)]
    [InlineData(XyPermissionCodes.ResearchExport, XyRole.Research)]
    [InlineData(XyPermissionCodes.AdminSchool, XyRole.Admin)]
    [InlineData(XyPermissionCodes.OperationRanking, XyRole.Operation)]
    [InlineData(XyPermissionCodes.ComplianceAudit, XyRole.Compliance)]
    public void ResolveRoleDomain_Matches_Prefix(string code, XyRole expected)
    {
        Assert.Equal(expected, XyPermissionCodes.ResolveRoleDomain(code));
    }

    [Fact]
    public void ResolveRoleDomain_UnknownPrefix_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            XyPermissionCodes.ResolveRoleDomain("other:system:foo"));
    }

    [Fact]
    public void CanonicalSeedPermissions_AreCoveredByCatalog()
    {
        // 与 SysMenuSeedData 心忆菜单 Permission 集合对齐（运行时不读种子文件，防漂移用常量镜像）
        string[] seedMirror =
        [
            "xinyi:client:view", "xinyi:client:training", "xinyi:client:scale", "xinyi:client:report", "xinyi:client:data-request",
            "xinyi:teacher:dashboard", "xinyi:teacher:class-view", "xinyi:teacher:risk-view", "xinyi:teacher:risk-handle", "xinyi:teacher:referral",
            "xinyi:research:project", "xinyi:research:participant", "xinyi:research:rct", "xinyi:research:report", "xinyi:research:data-lock", "xinyi:research:export",
            "xinyi:admin:school", "xinyi:admin:account", "xinyi:admin:task", "xinyi:admin:scale", "xinyi:admin:content", "xinyi:admin:audit",
            "xinyi:operation:dashboard", "xinyi:operation:growth", "xinyi:operation:ranking",
            "xinyi:compliance:data-request", "xinyi:compliance:export-approve", "xinyi:compliance:audit"
        ];

        foreach (var code in seedMirror)
            Assert.Contains(code, XyPermissionCodes.All);
    }
}
