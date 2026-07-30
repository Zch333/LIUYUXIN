using Admin.NET.Application;
using Xunit;

namespace Admin.NET.Test.XinYi.Integration;

/// <summary>
/// HTTP 403 契约（可无人值守）：锁定「路由域 → XyRole → 角色 Code」映射，
/// 防止 [XyAuthorize] 标注与策略表漂移。真 HTTP 见 <see cref="XyHttpForbiddenLiveSkeletonTests"/>。
/// </summary>
public class XyHttpForbiddenContractTests
{
    /// <summary>
    /// AppService 类级角色域（与代码特性对齐，变更须同步改测试）。
    /// </summary>
    public static TheoryData<string, XyRole, string> RouteRoleDomainMatrix => new()
    {
        { "api/xinyi/client", XyRole.Student, XyResearchAccessPolicy.StudentRoleCode },
        { "api/xinyi/teacher", XyRole.Teacher, XyResearchAccessPolicy.TeacherRoleCode },
        { "api/xinyi/admin", XyRole.Admin, XyResearchAccessPolicy.SchoolAdminRoleCode },
        { "api/xinyi/compliance", XyRole.Compliance, XyResearchAccessPolicy.ComplianceOfficerRoleCode },
        { "api/xinyi/operation", XyRole.Operation, XyResearchAccessPolicy.OperationManagerRoleCode },
    };

    [Theory]
    [MemberData(nameof(RouteRoleDomainMatrix))]
    public void Route_Domain_Allows_Canonical_Role(string route, XyRole domain, string mustAllowRole)
    {
        Assert.False(string.IsNullOrWhiteSpace(route));
        var codes = XyResearchAccessPolicy.GetRoleCodes(domain);
        Assert.Contains(mustAllowRole, codes, StringComparer.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(XyRole.Student, "xinyi_teacher", false)]
    [InlineData(XyRole.Student, "xinyi_student", true)]
    [InlineData(XyRole.Student, "xinyi_pi", false)]
    [InlineData(XyRole.Teacher, "xinyi_student", false)]
    [InlineData(XyRole.Teacher, "xinyi_teacher", true)]
    [InlineData(XyRole.Teacher, "xinyi_class_advisor", true)]
    [InlineData(XyRole.Research, "xinyi_student", false)]
    [InlineData(XyRole.Research, "xinyi_data_analyst", true)]
    [InlineData(XyRole.Research, "xinyi_demo_viewer", true)]
    [InlineData(XyRole.ResearchManager, "xinyi_data_analyst", false)]
    [InlineData(XyRole.ResearchManager, "xinyi_project_owner", true)]
    [InlineData(XyRole.ResearchManager, "xinyi_demo_viewer", false)]
    [InlineData(XyRole.Compliance, "xinyi_student", false)]
    [InlineData(XyRole.Compliance, "xinyi_compliance_officer", true)]
    [InlineData(XyRole.Operation, "xinyi_student", false)]
    [InlineData(XyRole.Operation, "xinyi_operation_manager", true)]
    [InlineData(XyRole.Admin, "xinyi_teacher", false)]
    [InlineData(XyRole.Admin, "xinyi_school_admin", true)]
    public void RoleDomain_Gate_Matches_Policy(XyRole domain, string actorRole, bool allowed)
    {
        var allowedCodes = XyResearchAccessPolicy.GetRoleCodes(domain);
        var actual = XyResearchAccessPolicy.HasAnyAllowedRole(new[] { actorRole }, allowedCodes);
        Assert.Equal(allowed, actual);
    }

    /// <summary>
    /// 学生越权访问 B 端域时必须全部为 false（手测 G 节 / Live 403 的 Domain 镜像）。
    /// </summary>
    [Fact]
    public void Student_Is_Denied_All_Backend_Domains()
    {
        var student = new[] { XyResearchAccessPolicy.StudentRoleCode };
        Assert.False(XyResearchAccessPolicy.HasAnyAllowedRole(student, XyResearchAccessPolicy.GetRoleCodes(XyRole.Teacher)));
        Assert.False(XyResearchAccessPolicy.HasAnyAllowedRole(student, XyResearchAccessPolicy.GetRoleCodes(XyRole.Admin)));
        Assert.False(XyResearchAccessPolicy.HasAnyAllowedRole(student, XyResearchAccessPolicy.GetRoleCodes(XyRole.Research)));
        Assert.False(XyResearchAccessPolicy.HasAnyAllowedRole(student, XyResearchAccessPolicy.GetRoleCodes(XyRole.ResearchManager)));
        Assert.False(XyResearchAccessPolicy.HasAnyAllowedRole(student, XyResearchAccessPolicy.GetRoleCodes(XyRole.Compliance)));
        Assert.False(XyResearchAccessPolicy.HasAnyAllowedRole(student, XyResearchAccessPolicy.GetRoleCodes(XyRole.Operation)));
        Assert.True(XyResearchAccessPolicy.HasAnyAllowedRole(student, XyResearchAccessPolicy.GetRoleCodes(XyRole.Student)));
    }

    [Fact]
    public void SuperAdmin_Bypasses_All_Domains()
    {
        foreach (XyRole domain in Enum.GetValues<XyRole>())
        {
            var codes = XyResearchAccessPolicy.GetRoleCodes(domain);
            Assert.True(XyResearchAccessPolicy.HasAnyAllowedRole(Array.Empty<string>(), codes, isSuperAdmin: true));
        }
    }

    /// <summary>
    /// Research 方法级：读=Research，写=ResearchManager（与 partial 标注一致）。
    /// </summary>
    [Theory]
    [InlineData("xinyi_data_analyst", true, false)]
    [InlineData("xinyi_demo_viewer", true, false)]
    [InlineData("xinyi_project_owner", true, true)]
    [InlineData("xinyi_pi", true, true)]
    [InlineData("xinyi_student", false, false)]
    public void Research_ReadWrite_Split(string role, bool canRead, bool canWrite)
    {
        Assert.Equal(canRead, XyResearchAccessPolicy.CanAccessResearch(new[] { role }));
        Assert.Equal(canWrite, XyResearchAccessPolicy.CanManageResearch(new[] { role }));
    }
}
