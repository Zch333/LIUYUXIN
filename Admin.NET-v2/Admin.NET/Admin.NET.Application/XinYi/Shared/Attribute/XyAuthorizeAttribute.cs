using Furion.FriendlyException;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Admin.NET.Application;

/// <summary>
/// 心忆轻训角色准入 AOP（面向切面编程）特性。
///
/// 设计意图：
/// 使用 ASP.NET Core 的 IAsyncAuthorizationFilter 接口实现声明式角色准入控制。
/// 开发者只需在 Controller 或 AppService 上标注 [XyAuthorize(XyRole.Teacher)]，
/// 框架就会在授权阶段自动拦截未授权请求，无需在方法内部手写权限检查代码。
///
/// ⚠ 混合角色服务（如某方法同时允许教师和管理员访问）只使用方法级标注，
/// 禁止类级 + 方法级叠加（Filter 累积为 AND 语义，叠加会导致需要同时满足两个角色）。
///
/// 底层委托 XyAccessGuard 完成实际的角色编码校验。
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, Inherited = true, AllowMultiple = false)]
public sealed class XyAuthorizeAttribute : Attribute, IAsyncAuthorizationFilter
{
    /// <summary>目标角色域（从 XyRole 枚举中指定）。</summary>
    public XyRole Role { get; }

    /// <summary>
    /// 构造函数注入角色域。
    /// 主构造函数（Primary Constructor）替代方案：使用构造函数体接收 Role 参数。
    /// </summary>
    /// <param name="role">需要准入的角色域</param>
    public XyAuthorizeAttribute(XyRole role)
    {
        Role = role;
    }

    /// <summary>
    /// ASP.NET Core 授权管道调用的异步授权方法。
    /// 流程：从 DI 容器获取 XyAccessGuard → 将 XyRole 映射为实际角色编码 → 校验当前用户是否拥有。
    /// 如果用户不具有对应角色，XyAccessGuard.EnsureAnyRole 会抛出异常，
    /// 由全局异常处理中间件转换为 403 Forbidden 响应。
    /// </summary>
    /// <param name="context">MVC 授权过滤器上下文，包含当前请求的 HttpContext</param>
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        // 从依赖注入容器解析 XyAccessGuard（Furion/SqlSugar 的 ITransient 生命周期）
        var guard = context.HttpContext.RequestServices.GetRequiredService<XyAccessGuard>();
        // 将角色域映射到实际的系统角色编码列表（纯函数，无副作用）
        var roleCodes = XyResearchAccessPolicy.GetRoleCodes(Role);
        // 委托 XyAccessGuard 校验当前用户是否拥有任一目标角色编码
        // 授权过滤器阶段抛出的 AppFriendlyException 不会被 Action 异常过滤器捕获，必须显式短路返回 403
        try
        {
            await guard.EnsureAnyRole(roleCodes);
        }
        catch (AppFriendlyException ex)
        {
            context.Result = new ObjectResult(new AdminResult<object>
            {
                Code = StatusCodes.Status403Forbidden,
                Type = "error",
                Message = ex.ErrorMessage?.ToString() ?? "无心忆轻训接口访问权限",
                Time = DateTime.Now
            })
            {
                StatusCode = StatusCodes.Status403Forbidden
            };
        }
    }
}
