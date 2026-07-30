using Admin.NET.Application;
using Xunit;

namespace Admin.NET.Test.XinYi.Domain;

/// <summary>
/// 科研端角色策略单元测试。
/// 验证演示访客/数据分析员只能进入脱敏科研视图，PI/项目负责人/系统管理员才可读取原始科研数据。
/// </summary>
public class XyResearchAccessPolicyTests
{
    [Fact]
    public void CanAccessResearch_DemoViewer_ReturnsTrue()
    {
        Assert.True(XyResearchAccessPolicy.CanAccessResearch(new[] { XyResearchAccessPolicy.DemoViewerRoleCode }));
    }

    [Fact]
    public void CanViewRawResearchData_DemoViewer_ReturnsFalse()
    {
        Assert.False(XyResearchAccessPolicy.CanViewRawResearchData(new[] { XyResearchAccessPolicy.DemoViewerRoleCode }));
    }

    [Fact]
    public void CanViewRawResearchData_DataAnalyst_ReturnsFalse()
    {
        Assert.False(XyResearchAccessPolicy.CanViewRawResearchData(new[] { XyResearchAccessPolicy.DataAnalystRoleCode }));
    }

    [Fact]
    public void CanViewRawResearchData_ProjectOwnerPiAndSystemAdmin_ReturnsTrue()
    {
        var rawDataRoles = new[]
        {
            XyResearchAccessPolicy.ProjectOwnerRoleCode,
            XyResearchAccessPolicy.PiRoleCode,
            XyResearchAccessPolicy.SystemAdminRoleCode
        };

        foreach (var roleCode in rawDataRoles)
        {
            Assert.True(XyResearchAccessPolicy.CanViewRawResearchData(new[] { roleCode }));
        }
    }

    [Fact]
    public void CanViewRawResearchData_TrimsAndIgnoresCase()
    {
        Assert.True(XyResearchAccessPolicy.CanViewRawResearchData(new[] { " XINYI_PI " }));
    }

    [Fact]
    public void CanViewRawResearchData_SuperAdminWithoutRole_ReturnsTrue()
    {
        Assert.True(XyResearchAccessPolicy.CanViewRawResearchData(Array.Empty<string>(), isSuperAdmin: true));
    }

    [Fact]
    public void CanManageResearch_DataAnalyst_ReturnsFalse()
    {
        Assert.False(XyResearchAccessPolicy.CanManageResearch(new[] { XyResearchAccessPolicy.DataAnalystRoleCode }));
    }

    [Fact]
    public void CanManageResearch_ProjectOwner_ReturnsTrue()
    {
        Assert.True(XyResearchAccessPolicy.CanManageResearch(new[] { XyResearchAccessPolicy.ProjectOwnerRoleCode }));
    }

    [Fact]
    public void IsValidProjectMemberRole_DemoViewer_ReturnsTrue()
    {
        Assert.True(XyResearchAccessPolicy.IsValidProjectMemberRole(XyResearchAccessPolicy.DemoViewerRoleCode));
    }

    [Fact]
    public void IsValidProjectMemberRole_Teacher_ReturnsFalse()
    {
        Assert.False(XyResearchAccessPolicy.IsValidProjectMemberRole(XyResearchAccessPolicy.TeacherRoleCode));
    }

    [Fact]
    public void IsValidProjectMemberRole_Blank_ReturnsFalse()
    {
        Assert.False(XyResearchAccessPolicy.IsValidProjectMemberRole(" "));
    }
}
