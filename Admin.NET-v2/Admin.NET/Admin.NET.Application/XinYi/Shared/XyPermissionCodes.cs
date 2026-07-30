namespace Admin.NET.Application;

/// <summary>
/// 心忆轻训菜单 / 按钮权限码目录（保留项 #16）。
/// 与 <c>SysMenuSeedData</c> 的 <c>Permission</c> 字段、前端 <c>v-auth</c>、
/// <c>Web/src/api/xinyi/permissions.ts</c> 保持同源常量，避免魔法字符串漂移。
/// 运行时 API 守卫仍以 <see cref="XyAuthorizeAttribute"/> + <see cref="XyRole"/> 为准；
/// 本目录用于 UI 显隐与种子双轨对齐校验。
/// </summary>
public static class XyPermissionCodes
{
    // —— 学生端 ——
    public const string ClientView = "xinyi:client:view";
    public const string ClientTraining = "xinyi:client:training";
    public const string ClientScale = "xinyi:client:scale";
    public const string ClientReport = "xinyi:client:report";
    public const string ClientDataRequest = "xinyi:client:data-request";

    // —— 教师端 ——
    public const string TeacherDashboard = "xinyi:teacher:dashboard";
    public const string TeacherClassView = "xinyi:teacher:class-view";
    public const string TeacherRiskView = "xinyi:teacher:risk-view";
    public const string TeacherRiskHandle = "xinyi:teacher:risk-handle";
    public const string TeacherReferral = "xinyi:teacher:referral";

    // —— 科研端 ——
    public const string ResearchProject = "xinyi:research:project";
    public const string ResearchParticipant = "xinyi:research:participant";
    public const string ResearchRct = "xinyi:research:rct";
    public const string ResearchReport = "xinyi:research:report";
    public const string ResearchDataLock = "xinyi:research:data-lock";
    public const string ResearchExport = "xinyi:research:export";

    // —— 学校管理 ——
    public const string AdminSchool = "xinyi:admin:school";
    public const string AdminAccount = "xinyi:admin:account";
    public const string AdminTask = "xinyi:admin:task";
    public const string AdminScale = "xinyi:admin:scale";
    public const string AdminContent = "xinyi:admin:content";
    public const string AdminAudit = "xinyi:admin:audit";

    // —— 运营 ——
    public const string OperationDashboard = "xinyi:operation:dashboard";
    public const string OperationGrowth = "xinyi:operation:growth";
    public const string OperationRanking = "xinyi:operation:ranking";

    // —— 合规 ——
    public const string ComplianceDataRequest = "xinyi:compliance:data-request";
    public const string ComplianceExportApprove = "xinyi:compliance:export-approve";
    public const string ComplianceAudit = "xinyi:compliance:audit";

    /// <summary>全量权限码（去重、稳定顺序），供契约测试与种子对齐。</summary>
    public static IReadOnlyList<string> All { get; } =
    [
        ClientView, ClientTraining, ClientScale, ClientReport, ClientDataRequest,
        TeacherDashboard, TeacherClassView, TeacherRiskView, TeacherRiskHandle, TeacherReferral,
        ResearchProject, ResearchParticipant, ResearchRct, ResearchReport, ResearchDataLock, ResearchExport,
        AdminSchool, AdminAccount, AdminTask, AdminScale, AdminContent, AdminAudit,
        OperationDashboard, OperationGrowth, OperationRanking,
        ComplianceDataRequest, ComplianceExportApprove, ComplianceAudit
    ];

    /// <summary>
    /// 权限码 → 角色域映射（UI 码到 AOP 域的文档化双轨）。
    /// 用于契约测试：防止「菜单给了学生，域却是运营」类漂移。
    /// </summary>
    public static XyRole ResolveRoleDomain(string permissionCode)
    {
        if (string.IsNullOrWhiteSpace(permissionCode))
            throw new ArgumentException("权限码不能为空", nameof(permissionCode));

        var code = permissionCode.Trim();
        if (code.StartsWith("xinyi:client:", StringComparison.Ordinal)) return XyRole.Student;
        if (code.StartsWith("xinyi:teacher:", StringComparison.Ordinal)) return XyRole.Teacher;
        if (code.StartsWith("xinyi:research:", StringComparison.Ordinal)) return XyRole.Research;
        if (code.StartsWith("xinyi:admin:", StringComparison.Ordinal)) return XyRole.Admin;
        if (code.StartsWith("xinyi:operation:", StringComparison.Ordinal)) return XyRole.Operation;
        if (code.StartsWith("xinyi:compliance:", StringComparison.Ordinal)) return XyRole.Compliance;
        throw new ArgumentOutOfRangeException(nameof(permissionCode), code, "未知心忆权限码前缀");
    }
}
