namespace Admin.NET.Application;

/// <summary>
/// 候选学生账号快照。快照只承载应用层已查询出的事实，不产生任何副作用。
/// </summary>
public sealed record XyCandidateAccountSnapshot(
    bool UserExists,
    bool UserEnabled,
    bool SameTenant,
    bool HasStudentRole,
    bool AlreadyLinked);

/// <summary>
/// 学生开户领域范围快照。
/// </summary>
public sealed record XyProvisionScopeSnapshot(
    bool ProjectExists,
    bool ProjectAvailable,
    bool SchoolExists,
    bool ClassExists,
    bool ClassMatchesSchool,
    bool ProjectMatchesSchool,
    bool ParticipantNoAvailable);

public sealed record XyProvisionIssue(string Code, string Message);

public sealed record XyProvisionDecision(bool CanProvision, IReadOnlyList<XyProvisionIssue> Issues);

/// <summary>
/// 学生账号开户资格纯函数策略。数据库查询和持久化由应用层负责。
/// </summary>
public static class XyStudentAccountProvisionPolicy
{
    public static XyProvisionDecision AssessCandidate(XyCandidateAccountSnapshot input) =>
        Decide(
        [
            (!input.UserExists, new("ACCOUNT_NOT_FOUND", "候选账号不存在")),
            (input.UserExists && !input.UserEnabled, new("ACCOUNT_DISABLED", "候选账号未启用")),
            (input.UserExists && !input.SameTenant, new("ACCOUNT_TENANT_MISMATCH", "候选账号不属于当前租户")),
            (input.UserExists && !input.HasStudentRole, new("STUDENT_ROLE_MISSING", "候选账号未分配学生角色")),
            (input.AlreadyLinked, new("ACCOUNT_ALREADY_LINKED", "候选账号已关联被试档案"))
        ]);

    public static XyProvisionDecision AssessScope(XyProvisionScopeSnapshot input) =>
        Decide(
        [
            (!input.ProjectExists, new("PROJECT_NOT_FOUND", "研究项目不存在")),
            (input.ProjectExists && !input.ProjectAvailable, new("PROJECT_UNAVAILABLE", "研究项目未通过审核或不在执行中")),
            (!input.SchoolExists, new("SCHOOL_NOT_FOUND", "学校不存在")),
            (!input.ClassExists, new("CLASS_NOT_FOUND", "班级不存在")),
            (input.ClassExists && !input.ClassMatchesSchool, new("CLASS_SCHOOL_MISMATCH", "班级不属于所选学校")),
            (input.ProjectExists && !input.ProjectMatchesSchool, new("PROJECT_SCHOOL_MISMATCH", "研究项目不属于所选学校")),
            (!input.ParticipantNoAvailable, new("PARTICIPANT_NO_DUPLICATE", "同一项目下被试编号已存在"))
        ]);

    private static XyProvisionDecision Decide(IEnumerable<(bool Failed, XyProvisionIssue Issue)> checks)
    {
        XyProvisionIssue[] issues = [.. checks.Where(check => check.Failed).Select(check => check.Issue)];
        return new(issues.Length == 0, issues);
    }
}
