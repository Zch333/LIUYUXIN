# 心忆轻训 XyAccessGuard AOP 改造方案

> **状态**：历史实现方案文档；“未执行任何代码修改”只描述成文当时，不代表当前实现状态。是否已落地必须以当前代码、测试和 `xinyi_implementation_plan.md` v2.17 为准。
> **发布边界**：本方案不构成权限运行验收；当前正式发布为 **No-Go**，见 [`../docs/CURRENT-STATUS.md`](../docs/CURRENT-STATUS.md)。
> **依据**：`BLUE.MD` 要求“沿着 Admin.NET 已有的 Furion + ASP.NET Core DI + Filter/Middleware/Attribute 体系使用 IoC 与 AOP，IoC 管依赖，AOP 管横切，业务规则必须显式可读”。  
> **目标**：将 `XyAccessGuard` 从“每个方法手写调用”改为“Attribute 自动拦截”，保留角色策略集中管理，数据范围校验继续显式。

---

## 1. 具体需求

### 1.1 核心需求
1. **RBAC 横切化**：将心忆轻训所有角色准入判断（学生/教师/管理员/科研等）从 `AppService` 方法体中移除，改为通过 AOP Attribute 自动执行。
2. **IoC 不变**：`XyAccessGuard` 仍作为依赖注入服务存在，负责实际的角色查询与权限异常抛出，但不再被业务方法直接调用。
3. **策略集中**：角色编码与角色集合继续集中在 `XyResearchAccessPolicy`，不分散到 Attribute 或 Startup 中。
4. **数据范围保留**：班级/项目级数据范围校验（ABAC）继续保留在业务方法中，保持业务规则显式可读。
5. **前后端契约不变**：API 路由、HTTP 方法、请求参数、响应结构均不改变，前端现有调用逻辑无需修改。

### 1.2 范围
- **涉及后端文件**：`Admin.NET.Application/XinYi/Shared/XyAccessGuard.cs` 及各 `Contexts/*/Services/*AppService.cs`
- **新增后端文件**：`Admin.NET.Application/XinYi/Shared/Attribute/XyAuthorizeAttribute.cs`（推荐）或 `Admin.NET.Core/Attribute/XyAuthorizeAttribute.cs`
- **新增后端文件**：`Admin.NET.Application/XinYi/Shared/Enums/XyRole.cs`（推荐单独枚举文件）
- **备份策略**：改造前将原 `XyAccessGuard.cs` 复制或重命名为 `XyAccessGuard.legacy.cs` 作为备份；此后 `AppService` 不再直接调用原文件中的 `RequireXxxAccess()`，所有角色准入统一使用 `[XyAuthorize]` 特性。特性底层角色查询由新增/重构后的 `XyAccessGuard` 服务承担。
- **不涉及后端文件**：`JwtHandler`、`Startup.cs` 核心注册无需修改（除非要清理 `XyAccessGuard` 的注入点，可在应用层自然完成）。
- **涉及前端文件**：无强制修改。若需要统一 403 提示，可在前端拦截器增强，但属于可选。

---

## 2. 需求分析

### 2.1 当前问题

当前代码在每个 `AppService` 方法开头重复写权限守卫：

```csharp
// 教师端方法示例：业务逻辑开头必须先手写权限校验，侵入性强
public async Task<XyTeacherDashboardOutput> Dashboard()
{
    await _accessGuard.RequireTeacherAccess(); // 重复、分散、噪声大
    var participantQuery = await BuildTeacherParticipantQuery();
    ...
}
```

问题：
- **重复**：学生端、教师端、管理端、科研端累计几十处 `await _accessGuard.RequireXxxAccess()`。
- **遗漏风险**：新增接口时容易忘记加守卫。
- **职责混合**：业务编排方法里混入了横切的权限校验。

### 2.2 为什么适合 AOP

角色准入是**与业务无关的横切关注点**：
- 不需要读取业务参数。
- 不需要访问业务状态。
- 只依赖当前用户身份和角色配置。

因此完全可以用 Attribute 在 MVC 授权阶段统一拦截。

### 2.3 为什么数据范围不适合 AOP（保留显式）

数据范围校验需要读取具体业务参数，例如 `classId`、`projectId`、`participantId`：

```csharp
public async Task<object> ClassSummary(long id)
{
    await _accessGuard.RequireTeacherAccess();   // 可 AOP 化
    await EnsureTeacherClassAccess(id);           // 必须读取 id，保留显式更清楚
    ...
}
```

如果强行做成 Attribute，需要写 `[XyDataScope(DataScope = XyDataScope.TeacherClass, ParameterName = "id")]`，调试和阅读体验反而下降。根据 `BLUE.MD`“业务规则必须显式可读”，保留显式调用。

---

## 3. 需求应用场景

### 3.1 学生端（`ClientAppService`）
- `api/xinyi/client/*` 下所有接口仅允许 `xinyi_student` 访问。
- 在类级别应用 `[XyAuthorize(XyRole.Student)]`，方法级无需重复标记。

### 3.2 教师端（`TeacherAppService`）
- `api/xinyi/teacher/*` 下所有接口允许 `xinyi_teacher`、`xinyi_class_advisor`、`xinyi_psychological_commissioner`、`xinyi_school_admin`、`xinyi_system_admin` 访问。
- 在类级别应用 `[XyAuthorize(XyRole.Teacher)]`。

### 3.3 管理端（`SchoolAppService` / 账号管理）
- 学校管理、班级管理、学生账号分配等接口允许 `xinyi_school_admin`、`xinyi_system_admin` 访问。
- 在类级别应用 `[XyAuthorize(XyRole.Admin)]`。

### 3.4 科研端（`ResearchAppService`）
- 项目列表、被试管理、数据导出等接口允许 `xinyi_project_owner`、`xinyi_pi`、`xinyi_data_analyst`、`xinyi_demo_viewer`、`xinyi_system_admin` 访问。
- 在类级别应用 `[XyAuthorize(XyRole.Research)]`。
- 新增/修改项目等管理操作需要 `xinyi_project_owner`、`xinyi_pi`、`xinyi_system_admin`。注意：由于 `IAsyncAuthorizationFilter` 会累积执行，方法级 Attribute 不能“覆盖”类级 Attribute，而是与类级做 AND 组合。因此科研端这种混合角色的服务，不建议类级与方法级同时使用，改为每个方法显式标记。

### 3.5 合规/运营端（`ComplianceAppService` / `OperationAppService`）
- 合规审计接口允许 `xinyi_compliance_officer`、`xinyi_pi`、`xinyi_system_admin`。
- 运营分析接口允许 `xinyi_operation_manager`、`xinyi_data_analyst`、`xinyi_project_owner`、`xinyi_pi`、`xinyi_school_admin`、`xinyi_system_admin`。

---

## 4. 注意点

### 4.1 与 `JwtHandler` 的层级关系
- `JwtHandler` 是 Furion 的 `AppAuthorizeHandler`，负责 Token 校验、刷新、黑名单、路由级按钮权限。
- `XyAuthorizeAttribute` 作为 `IAsyncAuthorizationFilter`，运行在 JWT 认证之后、动作执行器之前，**不会替代** `JwtHandler`，而是补充心忆轻训角色准入层。
- 不要改 `JwtHandler` 去处理心忆角色，避免污染框架核心授权逻辑。

### 4.2 动态 API 控制器兼容性
Furion 的 `IDynamicApiController` 会把 public 方法暴露为 HTTP 接口。自定义 Attribute 与标准 `[Authorize]` 一样，会被 MVC 在构建动作描述时识别，所以类级/方法级标记均可生效。

### 4.3 超级管理员跳过
`XyAccessGuard` 现有逻辑：`if (_userManager.SuperAdmin) return true;`。改造后必须保留，确保系统超级管理员可以进入任何心忆轻训接口。

### 4.4 避免重复鉴权
改造后删除 `AppService` 中所有 `await _accessGuard.RequireXxxAccess()` 调用。保留 `XyAccessGuard` 作为服务，但只供 `XyAuthorizeAttribute` 和内部条件判断（如 `HasAnyRole`）使用。

> **迁移策略**：当前活跃代码中仍有大量 `RequireXxxAccess()` 调用。若一次性替换风险高，可先将 `RequireXxxAccess` 系列方法标记 `[Obsolete]`，分批为 `AppService` 添加 Attribute 并删除对应调用，确认无编译错误后再移除这些方法。
> 
> 建议先使用 `[Obsolete("请改用 [XyAuthorize(XyRole.Xxx)]", error: false)]` 产生警告跑完一个迭代，再改为 `error: true` 强制阻断。
> 
> 改造前保留原 `XyAccessGuard.cs` 的备份副本（如 `XyAccessGuard.legacy.cs`）供回滚查阅；所有入口方法替换为 `[XyAuthorize]` 并通过回归验证后，原备份副本可删除。

### 4.5 内部方法调用不会触发 Filter
如果 `AppService` 内部方法被同项目其他代码直接调用（不走 HTTP），Filter 不会生效。因此：
- 公有的 HTTP 入口方法由 Attribute 保护。
- 私有/内部方法如果存在被外部代码直接调用的路径，应确保调用方已经过授权，或者保留显式守卫。

### 4.6 测试验证
- 编译：`dotnet build Admin.NET/Admin.NET.sln -f net10.0`
- 运行：学生/教师/管理员分别登录，确认无权限时返回 `无心忆轻训接口访问权限`。
- 回归：确认数据范围校验（如 `EnsureTeacherClassAccess`）仍然生效。

### 4.7 不要照搬 `IdempotentAttribute` 的 catch-all 异常处理
`IdempotentAttribute` 中把所有异常 catch 后统一再抛出：

```csharp
catch (Exception ex)
{
    throw Oops.Oh($"{Message}-{ex}");
}
```

这种写法会吞掉原始异常类型、可能泄露内部细节，也违反“业务层 Fail Fast，顶层统一处理”的原则。  
`XyAuthorizeAttribute` 只做角色查询和失败抛出，不要加 catch-all。如果必须处理特定异常，只捕获明确类型。

### 4.8 方法级 Attribute 不能“覆盖”类级 Attribute
`XyAuthorizeAttribute` 实现 `IAsyncAuthorizationFilter`，ASP.NET Core 会同时执行类级和方法级实例。最终效果是 **“类级角色 AND 方法级角色”** 都要满足，而不是“方法级替代类级”。

- 如果方法级角色是类级角色的子集（如 `ResearchManager ⊂ Research`），结果碰巧正确，但逻辑上仍是 AND。
- 如果两者不是子集关系（如类级 `Admin`、方法级 `Teacher`），会导致预期外失败。

**推荐做法**：
- 服务内角色统一：用类级 Attribute。
- 服务内角色混合：不要加类级 Attribute，每个方法单独标记。
- 不要同时写类级 + 方法级，除非明确想让两者做 AND。

---

## 5. 后端具体修改代码（示例，含简体中文行间注释）

### 5.1 新增 `XyRole` 枚举

**推荐路径**：`Admin.NET/Admin.NET.Application/XinYi/Shared/Enums/XyRole.cs`

```csharp
using System;

namespace Admin.NET.Application;

/// <summary>
/// 心忆轻训角色准入策略标记。
/// 用于 AOP Attribute 快速表达“该接口属于哪类角色域”。
/// 与 XyResearchAccessPolicy 中的角色编码集合保持一一对应。
/// 注意：本枚举不使用 Flags 组合；每个接口只对应一个角色域，避免多域组合导致歧义。
/// </summary>
public enum XyRole
{
    /// <summary>学生/被试</summary>
    Student = 1,

    /// <summary>教师域（心理老师、班主任、心理委员、学校管理员、系统管理员）</summary>
    Teacher = 2,

    /// <summary>学校/系统管理员</summary>
    Admin = 3,

    /// <summary>科研域（项目负责人、PI、数据分析师、演示 viewer、系统管理员）</summary>
    Research = 4,

    /// <summary>科研管理域（项目负责人、PI、系统管理员）</summary>
    ResearchManager = 5,

    /// <summary>合规域（合规官、PI、系统管理员）</summary>
    Compliance = 6,

    /// <summary>运营域（运营经理、数据分析师、项目负责人、PI、学校管理员、系统管理员）</summary>
    Operation = 7
}
```

### 5.2 改造 `XyAccessGuard`

**路径**：`Admin.NET/Admin.NET.Application/XinYi/Shared/XyAccessGuard.cs`

改造后只保留底层角色查询能力，不再提供 `RequireXxxAccess()` 这类供手写调用的方法；由 `XyAuthorizeAttribute` 统一调用 `EnsureAnyRole()`。

```csharp
using Admin.NET.Core;
using Furion.DependencyInjection;
using Furion.FriendlyException;
using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 心忆轻训角色访问策略。
/// 这里保持纯函数与常量集合，避免权限红线散落在各个 AppService 私有方法中。
/// </summary>
public static class XyResearchAccessPolicy
{
    public const string StudentRoleCode = "xinyi_student";
    public const string TeacherRoleCode = "xinyi_teacher";
    public const string ClassAdvisorRoleCode = "xinyi_class_advisor";
    public const string PsychologicalCommissionerRoleCode = "xinyi_psychological_commissioner";
    public const string ProjectOwnerRoleCode = "xinyi_project_owner";
    public const string PiRoleCode = "xinyi_pi";
    public const string DataAnalystRoleCode = "xinyi_data_analyst";
    public const string SchoolAdminRoleCode = "xinyi_school_admin";
    public const string SystemAdminRoleCode = "xinyi_system_admin";
    public const string DemoViewerRoleCode = "xinyi_demo_viewer";
    public const string ComplianceOfficerRoleCode = "xinyi_compliance_officer";
    public const string OperationManagerRoleCode = "xinyi_operation_manager";

    public static readonly string[] AdminRoleCodes = { SchoolAdminRoleCode, SystemAdminRoleCode };

    public static readonly string[] TeacherRoleCodes =
    {
        TeacherRoleCode,
        ClassAdvisorRoleCode,
        PsychologicalCommissionerRoleCode,
        SchoolAdminRoleCode,
        SystemAdminRoleCode
    };

    public static readonly string[] ResearchRoleCodes =
    {
        ProjectOwnerRoleCode,
        PiRoleCode,
        DataAnalystRoleCode,
        DemoViewerRoleCode,
        SystemAdminRoleCode
    };

    public static readonly string[] ResearchManagerRoleCodes =
    {
        ProjectOwnerRoleCode,
        PiRoleCode,
        SystemAdminRoleCode
    };

    public static readonly string[] RawResearchDataRoleCodes =
    {
        ProjectOwnerRoleCode,
        PiRoleCode,
        SystemAdminRoleCode
    };

    public static readonly string[] ComplianceRoleCodes = { ComplianceOfficerRoleCode, PiRoleCode, SystemAdminRoleCode };

    public static readonly string[] OperationRoleCodes =
    {
        OperationManagerRoleCode,
        DataAnalystRoleCode,
        ProjectOwnerRoleCode,
        PiRoleCode,
        SchoolAdminRoleCode,
        SystemAdminRoleCode
    };

    public static readonly string[] ProjectMemberRoleCodes =
    {
        ProjectOwnerRoleCode,
        PiRoleCode,
        DataAnalystRoleCode,
        DemoViewerRoleCode
    };

    public static bool HasAnyAllowedRole(IEnumerable<string> userRoleCodes, IReadOnlyCollection<string> allowedRoleCodes, bool isSuperAdmin = false)
    {
        if (isSuperAdmin) return true;
        if (userRoleCodes == null || allowedRoleCodes == null || allowedRoleCodes.Count == 0) return false;

        var allowed = allowedRoleCodes.ToHashSet(StringComparer.OrdinalIgnoreCase);
        return userRoleCodes
            .Where(u => !string.IsNullOrWhiteSpace(u))
            .Select(u => u.Trim())
            .Any(allowed.Contains);
    }

    public static bool CanViewRawResearchData(IEnumerable<string> userRoleCodes, bool isSuperAdmin = false)
    {
        return HasAnyAllowedRole(userRoleCodes, RawResearchDataRoleCodes, isSuperAdmin);
    }

    public static bool CanAccessResearch(IEnumerable<string> userRoleCodes, bool isSuperAdmin = false)
    {
        return HasAnyAllowedRole(userRoleCodes, ResearchRoleCodes, isSuperAdmin);
    }

    public static bool CanManageResearch(IEnumerable<string> userRoleCodes, bool isSuperAdmin = false)
    {
        return HasAnyAllowedRole(userRoleCodes, ResearchManagerRoleCodes, isSuperAdmin);
    }

    public static bool IsValidProjectMemberRole(string roleCode)
    {
        return HasAnyAllowedRole(new[] { roleCode }, ProjectMemberRoleCodes);
    }

    /// <summary>
    /// 将 XyRole 枚举映射为实际角色编码数组。
    /// 集中策略，避免分散到 Attribute 中。
    /// </summary>
    public static string[] GetRoleCodes(XyRole role) => role switch
    {
        XyRole.Student => new[] { StudentRoleCode },
        XyRole.Teacher => TeacherRoleCodes,
        XyRole.Admin => AdminRoleCodes,
        XyRole.Research => ResearchRoleCodes,
        XyRole.ResearchManager => ResearchManagerRoleCodes,
        XyRole.Compliance => ComplianceRoleCodes,
        XyRole.Operation => OperationRoleCodes,
        _ => throw new InvalidOperationException($"不支持的 XyRole: {role}")
    };
}

/// <summary>
/// 心忆轻训 RBAC 角色准入守卫。
/// 改造后不再被业务方法直接调用，只作为 IoC 服务供 XyAuthorizeAttribute 使用。
/// 仍然提供 HasAnyRole 给需要条件判断的数据范围/业务逻辑使用。
/// 数据范围/ABAC 校验（如班级、项目级越权拦截）由业务方法显式负责，不在本类中。
/// </summary>
public class XyAccessGuard : ITransient
{
    /// <summary>系统受试者学生角色的固定系统主键 Id</summary>
    public const long StudentRoleId = 1320101000101;

    private readonly UserManager _userManager;
    private readonly SqlSugarRepository<SysUserRole> _userRoleRep;

    public long UserId => _userManager.UserId;

    public XyAccessGuard(UserManager userManager, SqlSugarRepository<SysUserRole> userRoleRep)
    {
        _userManager = userManager;
        _userRoleRep = userRoleRep;
    }

    /// <summary>
    /// 判断当前用户是否拥有指定角色中的任意一个。
    /// 系统超级管理员直接放行；其他用户通过 SysUserRole + SysRole 表查询。
    /// </summary>
    public async Task<bool> HasAnyRole(params string[] roleCodes)
    {
        if (_userManager.SuperAdmin) return true;
        return await _userRoleRep.AsQueryable()
            .InnerJoin<SysRole>((userRole, role) => userRole.RoleId == role.Id)
            .Where((userRole, role) => userRole.UserId == _userManager.UserId && roleCodes.Contains(role.Code))
            .AnyAsync();
    }

    /// <summary>
    /// 要求当前用户拥有指定角色中的任意一个，否则抛出统一异常。
    /// 这是 XyAuthorizeAttribute 真正调用的入口。
    /// </summary>
    public async Task EnsureAnyRole(params string[] roleCodes)
    {
        if (!await HasAnyRole(roleCodes)) throw Oops.Oh("无心忆轻训接口访问权限");
    }
}
```

### 5.3 新增 `XyAuthorizeAttribute`

**推荐路径**：`Admin.NET/Admin.NET.Application/XinYi/Shared/Attribute/XyAuthorizeAttribute.cs`

参考 `Admin.NET.Core/Attribute/IdempotentAttribute.cs` 的 `IAsyncActionFilter` 模式，这里用 `IAsyncAuthorizationFilter` 以在更早期拦截。

```csharp
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Threading.Tasks;

namespace Admin.NET.Application;

/// <summary>
/// 心忆轻训角色准入 AOP 特性。
/// 在 MVC 授权阶段执行，先于模型绑定和动作过滤器。
/// 通过 IoC 解析 XyAccessGuard 完成实际角色校验。
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, Inherited = true, AllowMultiple = false)]
public class XyAuthorizeAttribute : Attribute, IAsyncAuthorizationFilter
{
    /// <summary>
    /// 目标角色域。一个动作只能指定一个域，避免多域组合导致歧义。
    /// </summary>
    public XyRole Role { get; }

    public XyAuthorizeAttribute(XyRole role)
    {
        Role = role;
    }

    /// <summary>
    /// 授权阶段入口：根据 Role 映射到 XyResearchAccessPolicy 中的角色编码集合，
    /// 然后委托 XyAccessGuard 执行校验。
    /// </summary>
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        // 未认证请求由全局 JWT/Authorize 体系处理，本 Filter 不重复判断
        if (context.HttpContext.User?.Identity?.IsAuthenticated != true) return;

        // 从 IoC 容器中获取权限守卫实例（依赖注入核心）
        var guard = context.HttpContext.RequestServices.GetRequiredService<XyAccessGuard>();

        // 将枚举映射为实际角色编码数组，集中策略避免分散到 Attribute 中
        var roleCodes = XyResearchAccessPolicy.GetRoleCodes(Role);

        // 委托守卫执行实际校验；失败时抛出统一异常
        await guard.EnsureAnyRole(roleCodes);
    }
}
```

### 5.4 各 `AppService` 应用示例

#### 5.4.1 学生端 `ClientAppService`

**路径**：`Admin.NET/Admin.NET.Application/XinYi/Contexts/Training/Services/ClientAppService.cs`

```csharp
using Admin.NET.Core;
using Furion.DatabaseAccessor;
using Furion.DependencyInjection;
using Furion.DynamicApiController;
using Furion.FriendlyException;
using Mapster;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SqlSugar;
using System.ComponentModel;
using System.Text.Json;
using Yitter.IdGenerator;

namespace Admin.NET.Application;

/// <summary>
/// 心忆轻训学生端服务。
/// 类级标记：整个服务只允许学生角色访问，方法内无需再写 RequireStudentAccess。
/// </summary>
[ApiDescriptionSettings("心忆轻训学生端", Name = "XyClient", Order = 101)]
[Route("api/xinyi/client")]
[Authorize] // 保持原有 JWT 认证要求
[XyAuthorize(XyRole.Student)] // AOP 层角色准入：学生域
public class ClientAppService : IDynamicApiController, ITransient
{
    private readonly UserManager _userManager;
    // 其他仓储注入保持不变...

    // 改造后可删除 XyAccessGuard 字段（如果本类不再需要数据范围条件判断）
    // private readonly XyAccessGuard _accessGuard;

    public ClientAppService(
        UserManager userManager,
        SqlSugarRepository<XyParticipant> participantRep,
        // ... 其他仓储
        )
    {
        _userManager = userManager;
        // _accessGuard = accessGuard; // 删除
    }

    /// <summary>
    /// 获取当前登录学生的基本账户和被试档案详情。
    /// 类级 XyAuthorize 已保证只有学生能调用，方法内无需再写权限校验。
    /// </summary>
    [HttpGet("me"), DisplayName("心忆轻训当前学生信息")]
    public async Task<XyClientMeOutput> Me()
    {
        var participant = await GetCurrentParticipant();
        return new XyClientMeOutput
        {
            UserId = _userManager.UserId,
            Account = _userManager.Account,
            RealName = _userManager.RealName,
            Participant = participant.Adapt<XyParticipantOutput>()
        };
    }

    /// <summary>
    /// 获取今日任务待办状态。
    /// 业务逻辑专注编排，不再被权限守卫打断。
    /// </summary>
    [HttpGet("today"), DisplayName("心忆轻训今日任务")]
    public async Task<XyTodayOutput> Today()
    {
        var participant = await GetCurrentParticipant();
        // ... 原有业务逻辑
    }

    /// <summary>
    /// 获取当前知情同意模板。
    /// 删除 await _accessGuard.RequireStudentAccess();
    /// </summary>
    [HttpGet("consent/current"), DisplayName("心忆轻训当前知情同意")]
    public async Task<XyClientConsentOutput> CurrentConsent()
    {
        var template = await _consentTemplateRep.AsQueryable()
            .Where(u => u.IsEnabled)
            .OrderByDescending(u => u.CreateTime)
            .FirstAsync()
            ?? throw Oops.Oh("当前没有启用的知情同意模板");

        return new XyClientConsentOutput
        {
            TemplateId = template.Id,
            Title = template.Title,
            Content = template.Content,
            Version = template.Version
        };
    }

    /// <summary>
    /// 获取当前在线被试实体。
    /// 注意：这是一个内部辅助方法，Filter 不会在此方法级别生效；
    /// 但它只在已被类级 Attribute 保护的 HTTP 入口方法中被调用，所以安全。
    /// 改造时应删除此类内部方法中的 RequireStudentAccess() 调用，避免重复噪声。
    /// </summary>
    private async Task<XyParticipant> GetCurrentParticipant()
    {
        return await _participantRep.AsQueryable()
            .FirstAsync(u => u.UserId == _userManager.UserId)
            ?? throw Oops.Oh("当前账号未关联心忆轻训被试档案，请联系管理员分配账号");
    }
}
```

#### 5.4.2 教师端 `TeacherAppService`

**路径**：`Admin.NET/Admin.NET.Application/XinYi/Contexts/Training/Services/TeacherAppService.cs`

```csharp
/// <summary>
/// 心忆轻训教师端服务。
/// 类级标记：教师域角色可访问；方法内保留数据范围校验（ABAC）显式可读。
/// </summary>
[ApiDescriptionSettings("心忆轻训教师端", Name = "XyTeacher", Order = 102)]
[Route("api/xinyi/teacher")]
[Authorize]
[XyAuthorize(XyRole.Teacher)] // AOP 层：教师域准入
public class TeacherAppService : IDynamicApiController, ITransient
{
    // 保留 XyAccessGuard 用于数据范围/条件判断中的 HasAnyRole
    private readonly XyAccessGuard _accessGuard;

    public TeacherAppService(
        // ... 其他仓储
        XyAccessGuard accessGuard)
    {
        // _accessGuard = accessGuard; // 保留
    }

    /// <summary>
    /// 教师首页统计。
    /// 删除 await _accessGuard.RequireTeacherAccess(); 类级 Attribute 已处理。
    /// </summary>
    [HttpGet("dashboard"), DisplayName("心忆轻训教师首页")]
    public async Task<XyTeacherDashboardOutput> Dashboard()
    {
        var participantQuery = await BuildTeacherParticipantQuery();
        // ... 原有业务逻辑
    }

    /// <summary>
    /// 班级概览。
    /// RBAC 由类级 Attribute 处理；数据范围（id 是否属于该教师）保留显式。
    /// </summary>
    [HttpGet("class/{id:long}/summary"), DisplayName("心忆轻训班级概览")]
    public async Task<object> ClassSummary(long id)
    {
        // 行级数据权限防越权校验：必须为该老师被授权管理的班级
        await EnsureTeacherClassAccess(id);

        var count = await _participantRep.AsQueryable().Where(u => u.ClassId == id).CountAsync();
        // ... 原有逻辑
    }

    /// <summary>
    /// 获取教师可管理班级主键列表。
    /// 内部逻辑仍需使用 XyAccessGuard.HasAnyRole 做条件判断：管理员返回 null（全部）。
    /// </summary>
    private async Task<List<long>?> GetTeacherClassIds()
    {
        if (await _accessGuard.HasAnyRole("xinyi_school_admin", "xinyi_system_admin")) return null;

        return await _classRep.AsQueryable()
            .Where(u => u.TeacherUserId == _userManager.UserId || u.AdvisorUserId == _userManager.UserId)
            .Select(u => u.Id)
            .ToListAsync();
    }
}
```

#### 5.4.3 科研端 `ResearchAppService`（混合角色：全部方法级显式标记）

```csharp
[ApiDescriptionSettings("心忆轻训科研端", Name = "XyResearch", Order = 103)]
[Route("api/xinyi/research")]
[Authorize]
// 注意：本服务内角色不统一，不应用类级 [XyAuthorize]，避免方法级与类级形成 AND 语义。
public class ResearchAppService : IDynamicApiController, ITransient
{
    /// <summary>
    /// 项目列表：科研域角色可访问。
    /// </summary>
    [HttpPost("project/page"), DisplayName("心忆轻训研究项目分页")]
    [XyAuthorize(XyRole.Research)]
    public async Task<SqlSugarPagedList<XyProjectOutput>> ProjectPage(XyPageInput input)
    {
        // 删除 await _accessGuard.RequireResearchAccess();
        var projectIds = await GetAuthorizedProjectIds();
        // ... 原有逻辑
    }

    /// <summary>
    /// 新增项目：仅科研管理角色可访问。
    /// </summary>
    [HttpPost("project"), DisplayName("心忆轻训新增研究项目")]
    [XyAuthorize(XyRole.ResearchManager)]
    public async Task<long> AddProject(AddXyProjectInput input)
    {
        // 删除 await _accessGuard.RequireResearchManagerAccess();
        NormalizeProjectInput(input);
        // ... 原有逻辑
    }
}
```

### 5.5 是否需要 `Startup.cs` 注册

不需要。`XyAccessGuard` 已实现 `ITransient`，Furion 的 DI 会自动扫描注入；`XyAuthorizeAttribute` 在 `OnAuthorizationAsync` 中通过 `RequestServices.GetRequiredService<XyAccessGuard>()` 解析，无需额外注册。

```csharp
// Startup.cs 保持现有注册不变，无需添加如下代码：
// services.AddScoped<XyAccessGuard>(); // 不需要，因为已实现 ITransient
// services.AddScoped<XyAuthorizeAttribute>(); // 不需要，Attribute 由 MVC 实例化并通过 DI 解析服务
```

---

## 6. 前端具体修改代码（无需修改，可选增强）

### 6.1 核心结论：前端无需修改

`XyAccessGuard` AOP 化是后端横切关注点重构：
- HTTP 路由不变。
- 请求参数不变。
- 成功响应不变。
- 无权限时仍然返回 `无心忆轻训接口访问权限` 的业务异常（会被 Admin.NET 全局异常处理包装为统一响应）。

因此前端 `Web/src/api/xinyi/modules/*.ts` 中的调用代码不需要任何改动。

### 6.2 可选：统一 403/权限不足提示（示例）

如果团队希望前端在无权限时给出更友好的提示，可以在 Axios 响应拦截器里增加判断。Admin.NET 前端通常已经有统一响应处理，下面仅给出示例，实际是否修改由团队决定。

**路径**：`Web/src/utils/request.ts`（或项目现有 Axios 封装位置）

```typescript
// 响应拦截器示例：对心忆轻训无权限异常做统一提示
service.interceptors.response.use(
  (response) => {
    // 保持原有成功处理逻辑不变
    return response.data;
  },
  (error) => {
    const message = error?.response?.data?.message || error?.message || '';

    // 识别心忆轻训权限不足异常，统一提示并跳转
    if (message.includes('无心忆轻训接口访问权限')) {
      ElMessage.error('您没有该功能的访问权限，请联系管理员');

      // 可选：根据当前所在端做不同处理
      const route = router.currentRoute.value;
      if (route.path.startsWith('/xinyi-client')) {
        // 学生端无权限：回到首页或退出
        router.push('/xinyi-client/today');
      } else if (route.path.startsWith('/xinyi-teacher')) {
        // 教师端无权限：回到教师首页
        router.push('/xinyi-teacher/dashboard');
      } else {
        // 其他端：回到登录或首页
        router.push('/login');
      }
      return Promise.reject(new Error('XinyiPermissionDenied'));
    }

    return Promise.reject(error);
  }
);
```

> **注意**：此代码为可选增强。示例中直接使用 `ElMessage` 和 `router`，需确保项目现有 `request.ts` 中已引入这些依赖；若团队已有统一错误处理工具，应复用现有封装，避免重复引入。
> 
> 如果当前前端拦截器已经能处理 `Oops.Oh` 抛出的统一错误消息，则无需修改。

---

## 7. 改造验证清单

### 7.1 编译验证

```powershell
cd C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Admin.NET
& 'C:\Program Files\dotnet\dotnet.exe' build .\Admin.NET.sln -f net10.0
```

### 7.2 运行期验证点

| 场景 | 操作 | 期望结果 |
|------|------|----------|
| 学生端 | 用学生账号调用 `GET /api/xinyi/client/me` | 正常返回 |
| 学生端 | 用教师账号调用 `GET /api/xinyi/client/me` | 返回 `无心忆轻训接口访问权限` |
| 教师端 | 用教师账号调用 `GET /api/xinyi/teacher/dashboard` | 正常返回 |
| 教师端 | 用学生账号调用 `GET /api/xinyi/teacher/dashboard` | 返回 `无心忆轻训接口访问权限` |
| 数据范围 | 用教师 A 调用 `GET /api/xinyi/teacher/class/{B的班级}/summary` | 返回越权提示（EnsureTeacherClassAccess 仍然生效） |
| 超级管理员 | 用 superadmin 调用任意心忆接口 | 正常返回（HasAnyRole 中 SuperAdmin 放行） |
| 科研管理 | 用 PI 调用 `POST /api/xinyi/research/project` | 正常返回 |
| 科研管理 | 用数据分析师调用 `POST /api/xinyi/research/project` | 返回 `无心忆轻训接口访问权限` |

### 7.3 代码审查点

- [ ] 所有 `Contexts/*/Services/*AppService.cs` 中已删除 `await _accessGuard.RequireXxxAccess()`（包括内部辅助方法）。
- [ ] 每个 `AppService` 类上已添加正确的 `[XyAuthorize(XyRole.Xxx)]`。
- [ ] 需要方法级覆盖的策略已正确覆盖。
- [ ] `XyAccessGuard` 仍保留 `HasAnyRole` 供内部数据范围条件判断使用。
- [ ] `XyAccessGuard.StudentRoleId` 常量已保留，创建学生账号逻辑未编译失败。
- [ ] `XyResearchAccessPolicy` 角色编码和集合未改动，保持集中；新增/调整 `GetRoleCodes` 映射。
- [ ] `EnsureTeacherClassAccess`、`EnsureResearchProjectAccess` 等数据范围校验未删除。
- [ ] `XyAuthorizeAttribute` 没有 catch-all 异常处理，异常由全局异常处理器脱敏。

---

## 8. 总结

- **改造方向**：将 `XyAccessGuard` 的 RBAC 调用从“手写”改为“AOP Attribute”。
- **技术栈**：复用 Admin.NET 已有的 `Attribute + IAsyncAuthorizationFilter + IoC` 模式，与 `IdempotentAttribute` 风格一致。
- **IoC**：`XyAccessGuard` 继续作为 DI 服务，负责实际数据库查询和异常抛出。
- **AOP**：新增 `XyAuthorizeAttribute`，在类级/方法级声明角色域。
- **数据范围**：保留显式 `EnsureXxxAccess` 校验，确保业务规则可读。
- **前端**：无强制修改，仅可选增强无权限提示。
- **风险可控**：不改动 `JwtHandler`、`Startup.cs` 框架核心授权流程，只增加心忆轻训专属角色层。
