using System.Collections.Frozen;
using Furion.FriendlyException;

namespace Admin.NET.Application;

// ============================================================================
// 心忆轻训 RBAC（基于角色的访问控制）策略与守卫
// 本文件包含两个核心角色：
//   1. XyResearchAccessPolicy：静态纯函数集合，定义角色编码常量与映射逻辑
//   2. XyAccessGuard：注入到 DI 的服务守卫，负责运行时校验当前用户角色
// ============================================================================

/// <summary>
/// 心忆轻训角色访问策略（静态纯函数集合）。
/// 这里集中维护角色编码常量和映射逻辑，避免角色编码硬编码散落在各个 AppService 中。
///
/// 🧠 设计原则（BLUE.MD 4.3 角色准入）：
/// - 所有角色编码字符串全部集中在此，一处变更全局生效
/// - GetRoleCodes() 是 XyRole 枚举（AOP 特性参数）到实际角色编码的纯函数映射
/// - 角色组（如 TeacherRoleCodes）定义"某类角色下应包含哪些具体角色编码"
/// - HasAnyAllowedRole() 是通用的角色判断纯函数，可单元测试
///
/// 📘 C# 语法：
/// - FrozenSet&lt;string&gt;：.NET 8+ 冻结集合，构建后真正不可变（审阅报告 P2-12：
///   static readonly string[] 只锁定字段引用，数组内容仍可被篡改，不能作为权限边界）
/// - params string[]：可变参数，允许调用时传任意数量的字符串参数
/// - StringComparer.OrdinalIgnoreCase：不区分大小写的字符串比较器
/// </summary>
public static class XyResearchAccessPolicy
{
    // ================================================================
    // 角色编码常量（与数据库 SysRole 表中的 Code 字段一一对应）
    // 命名规则：角色英文名 + RoleCode，如 StudentRoleCode = "xinyi_student"
    // ================================================================

    /// <summary>学生/被试角色编码</summary>
    public const string StudentRoleCode = "xinyi_student";
    /// <summary>教师角色编码（班级日常监管）</summary>
    public const string TeacherRoleCode = "xinyi_teacher";
    /// <summary>班主任/辅导员角色编码（学生管理）</summary>
    public const string ClassAdvisorRoleCode = "xinyi_class_advisor";
    /// <summary>心理委员角色编码（同辈支持）</summary>
    public const string PsychologicalCommissionerRoleCode = "xinyi_psychological_commissioner";
    /// <summary>项目负责人角色编码（科研项目管理）</summary>
    public const string ProjectOwnerRoleCode = "xinyi_project_owner";
    /// <summary>PI（Principal Investigator）首席研究员角色编码</summary>
    public const string PiRoleCode = "xinyi_pi";
    /// <summary>数据分析员角色编码（原始数据访问 + 分析导出）</summary>
    public const string DataAnalystRoleCode = "xinyi_data_analyst";
    /// <summary>学校管理员角色编码（学校/班级/账号配置）</summary>
    public const string SchoolAdminRoleCode = "xinyi_school_admin";
    /// <summary>系统管理员角色编码（全局配置）</summary>
    public const string SystemAdminRoleCode = "xinyi_system_admin";
    /// <summary>演示访客角色编码（仅脱敏演示数据）</summary>
    public const string DemoViewerRoleCode = "xinyi_demo_viewer";
    /// <summary>合规专员角色编码（审批/审计）</summary>
    public const string ComplianceOfficerRoleCode = "xinyi_compliance_officer";
    /// <summary>运营经理角色编码（运营看板/分析）</summary>
    public const string OperationManagerRoleCode = "xinyi_operation_manager";

    // ================================================================
    // 角色组集合：定义每个业务域包含的具体角色编码。
    // FrozenSet 构建后真正不可变（内容不可篡改），且 Contains 为 O(1)。
    // ================================================================

    /// <summary>管理员域角色组</summary>
    public static FrozenSet<string> AdminRoleCodes { get; } = ToRoleSet(SchoolAdminRoleCode, SystemAdminRoleCode);

    /// <summary>
    /// 教师域角色组：教师、班主任、心理委员都属于"教师端"范围，
    /// 管理员也包含在内（管理员可以看到所有教师端数据）。
    /// </summary>
    public static FrozenSet<string> TeacherRoleCodes { get; } = ToRoleSet(
        TeacherRoleCode,
        ClassAdvisorRoleCode,
        PsychologicalCommissionerRoleCode,
        SchoolAdminRoleCode,
        SystemAdminRoleCode);

    /// <summary>
    /// 科研域角色组（含查看权限）。
    /// 项目负责人、PI、数据分析员、演示访客可以在科研端查看数据，
    /// 管理员也包含在内。
    /// </summary>
    public static FrozenSet<string> ResearchRoleCodes { get; } = ToRoleSet(
        ProjectOwnerRoleCode,
        PiRoleCode,
        DataAnalystRoleCode,
        DemoViewerRoleCode,
        SystemAdminRoleCode);

    /// <summary>科研管理域角色组（含写入/管理权限，高于 Research）</summary>
    public static FrozenSet<string> ResearchManagerRoleCodes { get; } = ToRoleSet(
        ProjectOwnerRoleCode,
        PiRoleCode,
        SystemAdminRoleCode);

    /// <summary>原始研究数据访问角色组（最严格，只有核心科研人员可访问）</summary>
    public static FrozenSet<string> RawResearchDataRoleCodes { get; } = ToRoleSet(
        ProjectOwnerRoleCode,
        PiRoleCode,
        SystemAdminRoleCode);

    /// <summary>合规域角色组</summary>
    public static FrozenSet<string> ComplianceRoleCodes { get; } = ToRoleSet(ComplianceOfficerRoleCode, PiRoleCode, SystemAdminRoleCode);

    /// <summary>运营域角色组</summary>
    public static FrozenSet<string> OperationRoleCodes { get; } = ToRoleSet(
        OperationManagerRoleCode,
        DataAnalystRoleCode,
        ProjectOwnerRoleCode,
        PiRoleCode,
        SchoolAdminRoleCode,
        SystemAdminRoleCode);

    /// <summary>项目成员角色组（可以加入项目团队的角色）</summary>
    public static FrozenSet<string> ProjectMemberRoleCodes { get; } = ToRoleSet(
        ProjectOwnerRoleCode,
        PiRoleCode,
        DataAnalystRoleCode,
        DemoViewerRoleCode);

    /// <summary>构建不区分大小写的冻结角色集合</summary>
    private static FrozenSet<string> ToRoleSet(params string[] roleCodes)
        => roleCodes.ToFrozenSet(StringComparer.OrdinalIgnoreCase);

    // ================================================================
    // 纯函数：角色判断方法
    // 所有方法均为纯函数，可单元测试
    // ================================================================

    /// <summary>
    /// 判断用户角色编码集合中是否包含任一允许的角色编码。
    /// 
    /// 📘 语法：
    /// - IEnumerable&lt;string&gt;：泛型接口，表示一个可枚举的字符串序列
    /// - IReadOnlyCollection&lt;string&gt;：只读集合接口保证不被修改
    /// - params bool isSuperAdmin：super admin 在整个项目被授予最大权限
    /// 
    /// ✅ 纯函数：输入相同则输出相同。
    /// </summary>
    /// <param name="userRoleCodes">当前用户的角色编码集合</param>
    /// <param name="allowedRoleCodes">允许通过的角色编码白名单</param>
    /// <param name="isSuperAdmin">是否为超级管理员</param>
    /// <returns>true 表示有权限</returns>
    public static bool HasAnyAllowedRole(
        IEnumerable<string> userRoleCodes,
        IReadOnlyCollection<string> allowedRoleCodes,
        bool isSuperAdmin = false)
    {
        // 超级管理员不受角色限制
        if (isSuperAdmin) return true;
        if (userRoleCodes == null || allowedRoleCodes == null || allowedRoleCodes.Count == 0) return false;

        // Where + Select + Any 链式 Linq 查询：
        // 1. Where 过滤空白编码
        // 2. Select 去除两端空格
        // 3. Any 判断是否有任一编码出现在允许集合中（FrozenSet/HashSet Contains 为 O(1)）
        return userRoleCodes
            .Where(u => !string.IsNullOrWhiteSpace(u))
            .Select(u => u.Trim())
            .Any(allowedRoleCodes.Contains);
    }

    /// <summary>是否可以查看原始研究数据</summary>
    public static bool CanViewRawResearchData(IEnumerable<string> userRoleCodes, bool isSuperAdmin = false)
        => HasAnyAllowedRole(userRoleCodes, RawResearchDataRoleCodes, isSuperAdmin);

    /// <summary>是否可以访问科研端</summary>
    public static bool CanAccessResearch(IEnumerable<string> userRoleCodes, bool isSuperAdmin = false)
        => HasAnyAllowedRole(userRoleCodes, ResearchRoleCodes, isSuperAdmin);

    /// <summary>是否可以管理科研端（含写入操作）</summary>
    public static bool CanManageResearch(IEnumerable<string> userRoleCodes, bool isSuperAdmin = false)
        => HasAnyAllowedRole(userRoleCodes, ResearchManagerRoleCodes, isSuperAdmin);

    /// <summary>判断角色编码是否属于合法的项目成员角色</summary>
    public static bool IsValidProjectMemberRole(string roleCode)
        => HasAnyAllowedRole(new[] { roleCode }, ProjectMemberRoleCodes);

    /// <summary>
    /// 将角色域枚举映射到实际系统角色编码列表。
    /// 这是 AOP 特性 [XyAuthorize(XyRole.Teacher)] 的后端映射引擎。
    /// 
    /// 📘 C# 语法：switch 表达式（Switch Expression）是 C# 8.0 引入的特性，
    /// 比传统的 switch 语句更简洁：不需要 case 和 break，直接返回值。
    /// 所有分支必须穷举（Exhaustive），否则编译器报错。
    /// 使用弃元模式 _（Discard Pattern）处理不可能的分支。
    /// </summary>
    /// <param name="role">角色域枚举值</param>
    /// <returns>对应的角色编码只读集合</returns>
    public static IReadOnlyCollection<string> GetRoleCodes(XyRole role) => role switch
    {
        XyRole.Student => [StudentRoleCode],
        XyRole.Teacher => TeacherRoleCodes,
        XyRole.Admin => AdminRoleCodes,
        XyRole.Research => ResearchRoleCodes,
        XyRole.ResearchManager => ResearchManagerRoleCodes,
        XyRole.Compliance => ComplianceRoleCodes,
        XyRole.Operation => OperationRoleCodes,
        _ => throw new InvalidOperationException($"不支持的心忆轻训角色域：{role}")
    };
}

/// <summary>
/// 心忆轻训 RBAC 运行时守卫（注入到 DI 的服务类）。
/// 负责：
/// 1. 查询当前登录用户的角色（查 SysUserRole 关联表）
/// 2. 调用 XyResearchAccessPolicy 判断是否有权限
/// 3. 无权时抛出 403 异常（Furion 的 Oops.Oh 友好异常）
///
/// 🧠 设计：虽然现在推荐使用 [XyAuthorize] AOP 特性，但这些方法在复杂的
/// 业务逻辑内部权限检查场景中仍有用途。标注 [Obsolete] 提示新代码应优先使用 AOP 方式。
///
/// 📘 语法：ITransient 是 Furion 框架的 DI 生命周期接口，
/// 每次请求都创建新实例（与 AddScoped 等价）。
/// </summary>
public class XyAccessGuard : ITransient
{
    private const string RoleCacheItemKey = "xy:req:user_role_codes";

    private readonly UserManager _userManager;
    private readonly SqlSugarRepository<SysUserRole> _userRoleRep;
    private readonly Microsoft.AspNetCore.Http.IHttpContextAccessor? _httpContextAccessor;
    private HashSet<string>? _localRoleCodes;

    /// <summary>当前登录用户 Id</summary>
    public long UserId => _userManager.UserId;

    public XyAccessGuard(
        UserManager userManager,
        SqlSugarRepository<SysUserRole> userRoleRep,
        Microsoft.AspNetCore.Http.IHttpContextAccessor? httpContextAccessor = null)
    {
        _userManager = userManager;
        _userRoleRep = userRoleRep;
        _httpContextAccessor = httpContextAccessor;
    }

    /// <summary>
    /// 检查是否具有任一指定角色。
    /// 同一 HTTP 请求内仅查库一次加载用户角色集合（缓存于 HttpContext.Items），
    /// 消除 [XyAuthorize] 与业务方法内部二次/三次重复 JOIN SysUserRole/SysRole 的 DB 开销，且零跨请求陈旧风险。
    /// </summary>
    public async Task<bool> HasAnyRole(IReadOnlyCollection<string> roleCodes)
    {
        if (_userManager.SuperAdmin) return true;
        if (roleCodes == null || roleCodes.Count == 0) return false;

        var userRoleCodes = await GetCurrentUserRoleCodesAsync();
        return XyResearchAccessPolicy.HasAnyAllowedRole(userRoleCodes, roleCodes, isSuperAdmin: false);
    }

    /// <summary>
    /// 确保当前用户具有任一指定角色，否则抛出 403 异常。
    /// </summary>
    public async Task EnsureAnyRole(IReadOnlyCollection<string> roleCodes)
    {
        if (!await HasAnyRole(roleCodes))
            throw Oops.Oh("无心忆轻训接口访问权限");
    }

    private async Task<HashSet<string>> GetCurrentUserRoleCodesAsync()
    {
        if (_localRoleCodes != null) return _localRoleCodes;

        var httpItems = _httpContextAccessor?.HttpContext?.Items;
        var cacheKey = $"{RoleCacheItemKey}:{_userManager.UserId}";
        if (httpItems != null && httpItems.TryGetValue(cacheKey, out var cached) && cached is HashSet<string> cachedSet)
        {
            _localRoleCodes = cachedSet;
            return cachedSet;
        }

        var codes = await _userRoleRep.AsQueryable()
            .InnerJoin<SysRole>((userRole, role) => userRole.RoleId == role.Id)
            .Where((userRole, role) => userRole.UserId == _userManager.UserId)
            .Select((userRole, role) => role.Code)
            .ToListAsync();

        var set = new HashSet<string>(codes.Where(c => !string.IsNullOrWhiteSpace(c)), StringComparer.OrdinalIgnoreCase);
        _localRoleCodes = set;
        if (httpItems != null) httpItems[cacheKey] = set;
        return set;
    }
}
