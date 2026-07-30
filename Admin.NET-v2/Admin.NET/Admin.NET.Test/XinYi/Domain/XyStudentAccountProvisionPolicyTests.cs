using Admin.NET.Application;
using Xunit;

namespace Admin.NET.Test.XinYi.Domain;

public sealed class XyStudentAccountProvisionPolicyTests
{
    [Fact]
    public void AssessCandidate_AllConditionsSatisfied_AllowsProvisioning()
    {
        var decision = XyStudentAccountProvisionPolicy.AssessCandidate(
            new(true, true, true, true, false));

        Assert.True(decision.CanProvision);
        Assert.Empty(decision.Issues);
    }

    [Fact]
    public void AssessCandidate_AlreadyLinked_IsRejected()
    {
        var decision = XyStudentAccountProvisionPolicy.AssessCandidate(
            new(true, true, true, true, true));

        Assert.False(decision.CanProvision);
        Assert.Contains(decision.Issues, issue => issue.Code == "ACCOUNT_ALREADY_LINKED");
    }

    [Fact]
    public void AssessCandidate_CrossTenant_IsRejected()
    {
        var decision = XyStudentAccountProvisionPolicy.AssessCandidate(
            new(true, true, false, true, false));

        Assert.False(decision.CanProvision);
        Assert.Contains(decision.Issues, issue => issue.Code == "ACCOUNT_TENANT_MISMATCH");
    }

    [Fact]
    public void AssessCandidate_MissingStudentRole_IsRejected()
    {
        var decision = XyStudentAccountProvisionPolicy.AssessCandidate(
            new(true, true, true, false, false));

        Assert.False(decision.CanProvision);
        Assert.Contains(decision.Issues, issue => issue.Code == "STUDENT_ROLE_MISSING");
    }

    [Fact]
    public void AssessScope_AllConditionsSatisfied_AllowsProvisioning()
    {
        var decision = XyStudentAccountProvisionPolicy.AssessScope(
            new(true, true, true, true, true, true, true));

        Assert.True(decision.CanProvision);
        Assert.Empty(decision.Issues);
    }

    [Fact]
    public void AssessScope_ClassOutsideSchool_IsRejected()
    {
        var decision = XyStudentAccountProvisionPolicy.AssessScope(
            new(true, true, true, true, false, true, true));

        Assert.False(decision.CanProvision);
        Assert.Contains(decision.Issues, issue => issue.Code == "CLASS_SCHOOL_MISMATCH");
    }

    [Fact]
    public void AssessScope_ProjectOutsideSchool_IsRejected()
    {
        var decision = XyStudentAccountProvisionPolicy.AssessScope(
            new(true, true, true, true, true, false, true));

        Assert.False(decision.CanProvision);
        Assert.Contains(decision.Issues, issue => issue.Code == "PROJECT_SCHOOL_MISMATCH");
    }

    [Fact]
    public void AssessScope_DuplicateParticipantNo_IsRejected()
    {
        var decision = XyStudentAccountProvisionPolicy.AssessScope(
            new(true, true, true, true, true, true, false));

        Assert.False(decision.CanProvision);
        Assert.Contains(decision.Issues, issue => issue.Code == "PARTICIPANT_NO_DUPLICATE");
    }

    [Fact]
    public void AssessScope_ProjectUnavailable_IsRejected()
    {
        var decision = XyStudentAccountProvisionPolicy.AssessScope(
            new(true, false, true, true, true, true, true));

        Assert.False(decision.CanProvision);
        Assert.Contains(decision.Issues, issue => issue.Code == "PROJECT_UNAVAILABLE");
    }
}
