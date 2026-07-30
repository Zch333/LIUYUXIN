# Admin.NET 后端手册：从零理解 .NET、C# 与权限框架

## 本文依据

### 已读取的本地文件

- `C:\D\WORK\NewP\LIUYUXIN\AGENTS.md`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\CLAUDE.md`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\README.md`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Admin.NET\Admin.NET.sln`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Admin.NET\Admin.NET.Web.Entry\Admin.NET.Web.Entry.csproj`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Admin.NET\Admin.NET.Web.Core\Admin.NET.Web.Core.csproj`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Admin.NET\Admin.NET.Core\Admin.NET.Core.csproj`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Admin.NET\Admin.NET.Application\Admin.NET.Application.csproj`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Admin.NET\Admin.NET.Test\Admin.NET.Test.csproj`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Admin.NET\Plugins\*\*.csproj`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Admin.NET\Admin.NET.Web.Entry\Program.cs`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Admin.NET\Admin.NET.Web.Core\Startup.cs`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Admin.NET\Admin.NET.Web.Entry\appsettings.json`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Admin.NET\Admin.NET.Web.Entry\appsettings.Development.json`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Admin.NET\Admin.NET.Web.Entry\Properties\launchSettings.json`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Admin.NET\Admin.NET.Core\Entity\EntityBase.cs`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Admin.NET\Admin.NET.Core\Entity\SysUser.cs`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Admin.NET\Admin.NET.Core\Entity\SysMenu.cs`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Admin.NET\Admin.NET.Core\Entity\SysRole.cs`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Admin.NET\Admin.NET.Core\Service\Auth\SysAuthService.cs`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Admin.NET\Admin.NET.Core\Service\User\SysUserService.cs`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Admin.NET\Admin.NET.Core\Service\Menu\SysMenuService.cs`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Admin.NET\Admin.NET.Core\Service\Role\SysRoleService.cs`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Admin.NET\Admin.NET.Core\SqlSugar`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Admin.NET\Admin.NET.Core\Cache`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Admin.NET\Admin.NET.Core\Job`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Admin.NET\Admin.NET.Core\Hub`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Admin.NET\Admin.NET.Core\Logging`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Admin.NET\Admin.NET.Test\BaseTest.cs`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Admin.NET\Admin.NET.Test\User\UserTest.cs`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\docker\docker-compose.yml`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\docker\app\Configuration\*.json`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\docker\nginx\conf\nginx.conf`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Admin.NET\Admin.NET.Web.Entry\Dockerfile`

### 已通过源码确认

- 后端解决方案是 `Admin.NET\Admin.NET.sln`，包含 `Admin.NET.Web.Entry`、`Admin.NET.Web.Core`、`Admin.NET.Core`、`Admin.NET.Application`、`Admin.NET.Test` 和多个插件项目。
- 所有后端项目目标框架声明为 `net8.0;net10.0`。
- 入口项目 `Admin.NET.Web.Entry.csproj` 使用 `Microsoft.NET.Sdk.Web`。
- 后端入口 `Program.cs` 使用 `Serve.Run(RunOptions.Default.AddWebComponent<WebComponent>())`。
- `Startup.cs` 使用 Furion `[AppStartup(int.MaxValue)]`，注册 SqlSugar、JWT、签名认证、缓存、CORS、远程请求、任务队列、Sundial 调度、事件总线、OAuth、ElasticSearch、OSS、SignalR、日志、验证码、响应压缩、虚拟文件系统、OpenAPI/Scalar 等。
- `launchSettings.json` 中应用地址为 `http://localhost:5005`。
- 入口项目 `appsettings.json` 与 `appsettings.Development.json` 只配置了 `ConfigurationScanDirectories: [ "Configuration", "" ]`。
- 当前源码入口目录未确认到完整 `Configuration/*.json`；Docker 目录存在完整示例配置：`App.json`、`Cache.json`、`Database.json`、`EventBus.json`、`Logging.json`、`OAuth.json`、`Upload.json`。
- Docker `Database.json` 默认配置 SQLite `DataSource=./Admin.NET.db`，并启用初始化库、初始化表、初始化种子。
- `EntityBase.cs` 定义 `EntityBaseId`、`EntityBase`、`EntityBaseDel`、`EntityBaseOrg`、`EntityBaseOrgDel`、`EntityBaseTenant`、`EntityBaseTenantDel`、`EntityBaseTenantId`、`EntityBaseTenantOrg`、`EntityBaseTenantOrgDel`。
- `SysUser` 继承 `EntityBaseTenantOrg`，`SysMenu` 继承 `EntityBase`，`SysRole` 继承 `EntityBaseTenant`。
- `SysMenu` 菜单类型含目录、菜单、按钮，字段包含 `Pid`、`Type`、`Name`、`Path`、`Component`、`Permission`、`Title`、`Icon`、`IsIframe`、`OutLink`、`IsHide`、`IsKeepAlive`、`IsAffix`。
- 测试项目包含 Selenium EdgeDriver；`BaseTest` 默认访问 `http://localhost:8888`，`UserTest` 包含 `Console.ReadLine()` 阻塞，不适合直接无人值守运行。
- `Admin.NET.Application.csproj` 直接引用 `Admin.NET.Core`、`ApprovalFlow`、`DingTalk`、`GoView` 三个插件。
- 解决方案中还存在 `K3Cloud`、`ReZero`、`WorkWeixin` 插件，但未在 `Admin.NET.Application.csproj` 直接引用，启用方式待确认。

### 待确认

- 当前环境是否安装 .NET SDK 8 或 10 未在本次写文档中验证；若只有 Runtime，无法 build/test。
- 本地运行是否需要把 Docker 的 `Configuration` 配置复制/挂载到入口项目输出目录，待确认。
- 团队主目标框架是 `net8.0` 还是 `net10.0`，待确认。
- Docker 配置中存在 `aspnet:9.0`、挂载 `net9.0`、入口 Dockerfile 使用 `aspnet:6.0`、端口 `5050/5005` 不一致，待确认。
- 部分高级能力如国密信创、图片压缩、模板打印、消息队列是否在当前业务中完整启用，需结合配置和运行验证。
- 官方在线文档中需要解锁的内容本文没有访问、绕过、抓取或复刻。

## 0. 给编程新手的阅读说明

### 1. 新手先懂这一句话

后端就是运行在服务器上的程序，它接收前端请求，校验身份和权限，执行业务逻辑，读写数据库，再返回 JSON 给前端。

### 2. 这个东西是什么

API 是前后端约定好的接口，例如“登录”“查询用户”“新增菜单”。数据库是保存业务数据的地方。Controller 或动态 API 是 HTTP 入口，Service 写业务逻辑，Entity 对应数据库表，DTO/Input/Output 是前后端传输模型。

.NET 是运行平台，C# 是主要编程语言，ASP.NET Core 是 Web 框架，Furion 是本项目使用的快速开发框架，SqlSugar 是 ORM，也就是用 C# 操作数据库的工具。

```mermaid
flowchart LR
    F["Vue 前端"] --> C["Controller / 动态 API"]
    C --> S["Service 业务逻辑"]
    S --> R["SqlSugar Repository"]
    R --> D["数据库"]
    S --> Cache["缓存/Redis"]
    S --> File["文件/OSS"]
```

### 3. 它在 Admin.NET 项目里的位置

- 后端根目录：`C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Admin.NET`
- 解决方案：`Admin.NET.sln`
- Web 入口：`Admin.NET.Web.Entry`
- Web 注册层：`Admin.NET.Web.Core`
- 核心层：`Admin.NET.Core`
- 应用扩展层：`Admin.NET.Application`
- 插件：`Plugins`

### 4. 源码导读

`Program.cs` 只有非常短的一句：

```csharp
Serve.Run(RunOptions.Default.AddWebComponent<WebComponent>());
```

新手可以理解为：交给 Furion 启动 ASP.NET Core 程序，并加载 `WebComponent` 中的 Web 配置。

### 5. 实操步骤

1. 先读 `Program.cs`。
2. 再读 `Startup.cs` 的 `ConfigureServices` 和 `Configure`。
3. 找一个简单服务，如 `SysUserService`。
4. 找它对应的前端页面 `Web\src\views\system\user\index.vue`。

### 6. 如何验证

运行目录：`C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Admin.NET`

```powershell
dotnet --info
dotnet build .\Admin.NET.sln -f net8.0
```

若提示找不到 SDK 或目标框架不支持，先安装/配置 .NET SDK。

### 7. 常见错误

- 只有 Runtime 没有 SDK：能运行已发布程序，但不能编译源码。
- 改 Entity 后数据库不一致：涉及表结构要先确认初始化/迁移策略。
- Service 吞异常：本项目原则是业务层 Fail Fast，顶层统一异常处理脱敏。

### 8. 延伸学习

学习关键词：.NET SDK、C#、ASP.NET Core Web API、Furion、SqlSugar、JWT、REST。

## 1. .NET 与 C# 入门必备概念

### 1. 新手先懂这一句话

后端工程就是一组 C# 项目，SDK 负责编译，NuGet 提供依赖，ASP.NET Core 负责处理 HTTP 请求。

### 2. 这个东西是什么

- .NET SDK：开发包，包含编译器和命令行工具。
- Runtime：运行时，只能运行已编译程序。
- C#：本项目后端语言。
- `.sln`：解决方案，把多个项目组织在一起。
- `.csproj`：项目文件，声明目标框架、依赖包、项目引用。
- NuGet：.NET 包管理系统。
- namespace：命名空间，组织类。
- class：类，对象模板。
- method：方法，行为。
- property：属性，数据。
- interface：接口，约定能力。
- async/await：异步编程，避免线程被 IO 阻塞。
- LINQ：用 C# 写查询。
- Attribute：特性，比如 `[SugarColumn]` 给属性附加数据库映射信息。
- 泛型：让类/方法支持不同类型，比如 `List<SysUser>`。
- DI：依赖注入，把服务交给容器创建和管理。
- appsettings.json：配置文件。
- HTTP/REST/JSON：前后端通信协议和数据格式。

### 3. 它在 Admin.NET 项目里的位置

- `.sln`：`Admin.NET\Admin.NET.sln`
- `.csproj`：各项目根目录。
- NuGet 包：`Admin.NET.Core.csproj` 的 `PackageReference`。
- Attribute 示例：`Entity\SysUser.cs` 的 `[SugarColumn]`、`[Required]`。
- 异步方法示例：服务层大量 `async Task` 方法，具体以 `SysUserService.cs` 为准。

### 4. 源码导读

`Admin.NET.Core.csproj`：

```xml
<TargetFrameworks>net8.0;net10.0</TargetFrameworks>
<PackageReference Include="Furion.Pure" Version="4.9.8.98" />
<PackageReference Include="SqlSugarCore" Version="5.1.4.214" />
```

`SysUser.cs`：

```csharp
[SugarColumn(ColumnDescription = "账号", Length = 32)]
[Required, MaxLength(32)]
public virtual string Account { get; set; }
```

含义：`Account` 是用户账号字段，数据库长度 32，接口校验要求必填且最大长度 32。

### 5. 实操步骤

1. 打开 `Admin.NET.Core.csproj` 看 NuGet 包。
2. 打开 `SysUser.cs` 看 C# 类和属性。
3. 打开 `EntityBase.cs` 看继承。
4. 打开 `Startup.cs` 看 DI 注册。

### 6. 如何验证

能解释 `SysUser : EntityBaseTenantOrg` 的含义：用户表拥有基础审计字段、租户字段、机构字段。

### 7. 常见错误

- 把 Runtime 当 SDK：`dotnet --info` 要看 SDKs 列表。
- 不理解 csproj：依赖包和项目引用都在里面。
- 把 Entity 直接当返回模型：可能暴露密码、内部字段或导航属性。

### 8. 延伸学习

学习关键词：C# class、属性、async/await、LINQ、ASP.NET Core DI、NuGet。

## 2. 后端项目结构总览

### 1. 新手先懂这一句话

Admin.NET 后端不是一个项目，而是一个解决方案，入口、核心能力、应用层、插件、测试被拆成多个项目。

### 2. 这个东西是什么

项目拆分是为了职责分离。入口项目负责启动，Web.Core 注册中间件和服务，Core 提供系统核心能力，Application 承载二开业务和插件引用。

### 3. 它在 Admin.NET 项目里的位置

```text
Admin.NET/
  Admin.NET.sln
  Admin.NET.Web.Entry/
  Admin.NET.Web.Core/
  Admin.NET.Core/
  Admin.NET.Application/
  Admin.NET.Test/
  Plugins/
```

### 4. 源码导读

依赖方向：

```mermaid
flowchart TD
    Entry["Admin.NET.Web.Entry"] --> WebCore["Admin.NET.Web.Core"]
    WebCore --> App["Admin.NET.Application"]
    App --> Core["Admin.NET.Core"]
    App --> Approval["Plugin.ApprovalFlow"]
    App --> Ding["Plugin.DingTalk"]
    App --> GoView["Plugin.GoView"]
    Approval --> Core
    Ding --> Core
    GoView --> Core
    Test["Admin.NET.Test"] --> Core
```

注意：`K3Cloud`、`ReZero`、`WorkWeixin` 在解决方案中存在，但当前 `Admin.NET.Application.csproj` 未直接引用。

### 5. 实操步骤

新增普通业务模块优先放在 `Admin.NET.Application` 或团队指定的新应用层中，不建议直接改框架核心表和核心服务。复杂制造业领域流程，应先做领域建模再落代码。

### 6. 如何验证

看 `.csproj` 的 `ProjectReference`：

- `Web.Entry` 引用 `Web.Core`。
- `Web.Core` 引用 `Application`。
- `Application` 引用 `Core` 和部分插件。

### 7. 常见错误

- 在 Web.Entry 里堆业务逻辑：入口层会越来越乱。
- 为简单 CRUD 过度 DDD：Admin.NET 原有分层已足够。
- 复杂状态流转直接写 if-else：后期规则变化会很难维护。

### 8. 延伸学习

学习关键词：分层架构、项目引用、DDD 边界、插件化。

## 3. 后端启动流程源码导读

### 1. 新手先懂这一句话

程序启动后先注册服务，再组装中间件管道，请求进入后按管道顺序经过跨域、认证、授权、限流、路由等环节。

### 2. 这个东西是什么

中间件是 ASP.NET Core 请求管道中的处理节点。比如 `UseAuthentication` 负责认证，`UseAuthorization` 负责授权。

### 3. 它在 Admin.NET 项目里的位置

- `Admin.NET.Web.Entry\Program.cs`
- `Admin.NET.Web.Core\Startup.cs`
- `Admin.NET.Web.Entry\Properties\launchSettings.json`

### 4. 源码导读

`Program.cs` 配置日志过滤和 Kestrel 上传大小：

```csharp
builder.WebHost.ConfigureKestrel(u =>
{
    u.Limits.KeepAliveTimeout = TimeSpan.FromMinutes(30);
    u.Limits.RequestHeadersTimeout = TimeSpan.FromMinutes(30);
    u.Limits.MaxRequestBodySize = null;
});
```

`Startup.ConfigureServices` 注册：

```csharp
services.AddCache();
services.AddSqlSugar();
services.AddJwt<JwtHandler>(enableGlobalAuthorize: true);
services.AddCorsAccessor();
services.AddHttpRemote();
services.AddSchedule(...);
services.AddSignalR(...);
```

`Startup.Configure` 管道：

```csharp
app.UseRouting();
app.UseCorsAccessor();
app.UseAuthentication();
app.UseAuthorization();
app.UseIpRateLimiting();
app.UseEndpoints(endpoints => { endpoints.MapHubs(); endpoints.MapControllerRoute(...); });
```

### 5. 实操步骤

1. 改启动相关配置前，先判断是服务注册还是中间件顺序。
2. CORS、认证、授权顺序不要随意调整。
3. 新增普通业务 Service 通常不需要改 `Startup.cs`，Furion 动态 API/依赖注入会按框架约定处理，具体需结合服务写法确认。

### 6. 如何验证

运行目录：`C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Admin.NET`

```powershell
dotnet run --project .\Admin.NET.Web.Entry\Admin.NET.Web.Entry.csproj -f net8.0
```

成功后应监听 `launchSettings.json` 或配置中的 `http://localhost:5005`。

### 7. 常见错误

- `UseCorsAccessor` 顺序错：跨域异常。
- `UseAuthentication` 和 `UseAuthorization` 漏掉或顺序错：权限异常。
- 生产环境打开详细异常：会泄露内部信息。

### 8. 延伸学习

学习关键词：ASP.NET Core middleware、Kestrel、routing、authentication、authorization。

## 4. 配置系统

### 1. 新手先懂这一句话

配置决定程序连哪个数据库、用什么缓存、端口是多少、是否启用 Swagger，不要把生产密码和密钥写死在代码里。

### 2. 这个东西是什么

Furion 支持扫描多个 JSON 配置文件。当前入口 `appsettings.json` 只声明扫描 `Configuration` 目录和当前目录。

### 3. 它在 Admin.NET 项目里的位置

- 入口配置：`Admin.NET.Web.Entry\appsettings.json`
- 开发配置：`Admin.NET.Web.Entry\appsettings.Development.json`
- 启动地址：`Admin.NET.Web.Entry\Properties\launchSettings.json`
- Docker 配置：`docker\app\Configuration`
- 配置 Options：`Admin.NET.Core\Option`

### 4. 源码导读

入口配置：

```json
"ConfigurationScanDirectories": [ "Configuration", "" ]
```

Docker `App.json`：

```json
"Urls": "http://*:5005",
"AppSettings": { "InjectSpecificationDocument": true }
```

Docker `Database.json`：

```json
"DbType": "Sqlite",
"ConnectionString": "DataSource=./Admin.NET.db",
"EnableInitDb": true,
"EnableInitTable": true,
"EnableInitSeed": true
```

### 5. 实操步骤

本地启动前要确认：

1. `Configuration` 配置来源在哪里。
2. 数据库连接是否可用。
3. Redis 是否启用，如果启用则 Redis 地址是否可访问。
4. 敏感配置不要提交到仓库。

### 6. 如何验证

启动后观察控制台：数据库初始化、缓存连接、监听端口是否正常。打开 Scalar/OpenAPI 地址验证接口文档是否可用。

### 7. 常见错误

- 配置文件没被复制到输出目录：运行时读取不到。
- Docker 配置和本地配置混用：连接地址可能写成容器服务名。
- 把示例密钥当生产密钥：严重安全风险。

### 8. 延伸学习

学习关键词：ASP.NET Core configuration、Options pattern、环境变量、Secret 管理。

## 5. 数据库与 SqlSugar

### 1. 新手先懂这一句话

SqlSugar 让你用 C# 类和 LINQ 风格代码操作数据库，Entity 类通过特性映射成表和字段。

### 2. 这个东西是什么

ORM 是 Object Relational Mapping，对象关系映射。它把 C# 的 `SysUser` 类和数据库里的用户表关联起来。

### 3. 它在 Admin.NET 项目里的位置

- 注册：`Admin.NET.Core\SqlSugar\SqlSugarSetup.cs`
- 仓储接口：`Admin.NET.Core\SqlSugar\ISqlSugarRepository.cs`
- 仓储实现：`Admin.NET.Core\SqlSugar\SqlSugarRepository.cs`
- 分页：`Admin.NET.Core\SqlSugar\SqlSugarPagedList.cs`
- 实体目录：`Admin.NET.Core\Entity`
- 数据库配置：`docker\app\Configuration\Database.json`

### 4. 源码导读

`SysUser`：

```csharp
[SugarTable(null, "系统用户表")]
[SugarIndex("index_{table}_A", nameof(Account), OrderByType.Asc)]
public partial class SysUser : EntityBaseTenantOrg
```

含义：这是系统用户表，有账号索引，并继承租户和机构字段。

### 5. 实操步骤

新增实体时：

1. 选择合适基类。
2. 给类加 `[SugarTable(null, "表说明")]`。
3. 给字段加 `[SugarColumn(ColumnDescription = "...")]`。
4. 对输入 DTO 加校验特性。
5. 不要直接拼接 SQL 字符串；优先使用 SqlSugar 查询 API 和参数化能力。

### 6. 如何验证

- 启动时表初始化成功。
- OpenAPI 查询接口能分页返回。
- 控制台 SQL 无异常。
- 数据库表字段与 Entity 字段一致。

### 7. 常见错误

- 连接失败：连接串、数据库服务、网络、账号密码。
- 表不存在：初始化配置未启用或实体未被扫描。
- 字段不匹配：改了 Entity 没同步数据库。
- 时间类型异常：注意时区和 JSON 格式。
- SQL 注入：禁止拼接用户输入到 SQL 字符串。

### 8. 延伸学习

学习关键词：ORM、SqlSugar、Repository、分页、实体映射、多数据库。

## 6. 实体基类

### 1. 新手先懂这一句话

实体基类是所有业务表的公共字段模板，选错基类会导致审计、软删除、租户、数据权限能力缺失。

### 2. 这个东西是什么

基类把通用字段抽出来，比如主键、创建时间、更新时间、创建人、租户、机构、软删除。

### 3. 它在 Admin.NET 项目里的位置

`Admin.NET.Core\Entity\EntityBase.cs`

### 4. 源码导读

核心基类：

```csharp
public abstract class EntityBaseId
{
    [SugarColumn(ColumnName = "Id", ColumnDescription = "主键Id", IsPrimaryKey = true)]
    public virtual long Id { get; set; }
}

public abstract class EntityBase : EntityBaseId
{
    public virtual DateTime CreateTime { get; set; }
    public virtual DateTime? UpdateTime { get; set; }
    public virtual long? CreateUserId { get; set; }
}

public abstract class EntityBaseTenantOrg : EntityBaseOrg, ITenantIdFilter
{
    public virtual long? TenantId { get; set; }
}
```

### 5. 实操步骤

选择基类：

- 只有 Id：`EntityBaseId`。
- 需要审计：`EntityBase`。
- 需要软删除：`EntityBaseDel`。
- 需要机构数据权限：`EntityBaseOrg` 或 `EntityBaseOrgDel`。
- 需要租户隔离：`EntityBaseTenant` 或 `EntityBaseTenantDel`。
- 既要租户又要机构：`EntityBaseTenantOrg` 或 `EntityBaseTenantOrgDel`。

### 6. 如何验证

新增表后看数据库字段是否包含预期的 `Id`、`CreateTime`、`TenantId`、`OrgId`、`IsDelete`。

### 7. 常见错误

- 多租户业务没继承租户基类：可能串租户数据。
- 需要软删除却硬删除：审计和恢复困难。
- 随意修改系统基类字段：影响全系统。

### 8. 延伸学习

学习关键词：实体继承、审计字段、软删除、多租户字段、数据权限字段。

## 7. Controller、Service、DTO、接口设计

### 1. 新手先懂这一句话

Controller/动态 API 负责接 HTTP，Service 负责业务，DTO/Input/Output 负责传输，Entity 负责持久化。

### 2. 这个东西是什么

不要把 Entity 原样暴露给前端，因为 Entity 可能有密码、内部字段、导航属性，也可能让前端绑定数据库结构。

### 3. 它在 Admin.NET 项目里的位置

- 系统服务：`Admin.NET.Core\Service`
- 认证服务：`Service\Auth\SysAuthService.cs`
- 用户服务：`Service\User\SysUserService.cs`
- 菜单服务：`Service\Menu\SysMenuService.cs`
- 角色服务：`Service\Role\SysRoleService.cs`
- 输入输出模型通常在对应 Service 子目录或生成模型中，具体以源码为准。

### 4. 源码导读

前端调用 `SysUserApi.apiSysUserPagePost(params)`，后端对应用户服务中的分页能力。统一返回被 `Startup.cs` 注册：

```csharp
.AddInjectWithUnifyResult<AdminResultProvider>()
```

这意味着接口通常返回统一包装结构，前端从 `res.data.result` 取业务数据。

### 5. 实操步骤

设计接口：

1. 查询用分页输入，如 `BookInput`。
2. 新增用 `AddBookInput`。
3. 编辑用 `UpdateBookInput`。
4. 删除用 `BaseIdInput` 或类似输入。
5. 输出用 `BookOutput`，不要直接返回敏感 Entity。
6. 校验用 `[Required]`、`[MaxLength]` 等。
7. 权限码与菜单按钮保持一致，如 `book:page`、`book:add`。

### 6. 如何验证

在 OpenAPI/Scalar 中调用接口：

- 参数校验失败应返回明确业务错误。
- 成功响应中 `code` 应为 200。
- 前端能从 `result` 读取数据。

### 7. 常见错误

- GET 传复杂对象：分页查询建议 POST。
- Entity 直接返回：泄露字段或循环引用。
- 异常被 catch 吞掉：前端以为成功但数据错误。
- 权限码前后端不一致：按钮显示但接口 403。

### 8. 延伸学习

学习关键词：REST、DTO、Input、Output、统一返回、参数校验。

## 8. 从零开发一个后端 CRUD 模块

### 1. 新手先懂这一句话

后端 CRUD 的最小闭环是：实体、输入输出 DTO、Service 方法、权限标识、OpenAPI 验证、前端 API 生成。

### 2. 这个东西是什么

下面以“图书管理”为教学示例。注意：这些类当前源码中不存在，需要你按团队命名空间和目录规范创建；不要直接覆盖系统代码。

### 3. 它在 Admin.NET 项目里的位置

建议目录：

- 实体：`Admin.NET.Application\Entity\Book.cs`
- 服务：`Admin.NET.Application\Service\Book\BookService.cs`
- 输入输出：可放在 `BookService.cs` 同目录下，或团队约定的 DTO 目录。

### 4. 源码导读

参考 `SysUser : EntityBaseTenantOrg` 和 `SysMenu : EntityBase`。如果图书数据需要租户隔离，优先继承 `EntityBaseTenantDel`。

### 5. 实操步骤

实体示例：

```csharp
namespace Admin.NET.Application;

/// <summary>
/// 图书表
/// </summary>
[SugarTable(null, "图书表")]
public class Book : EntityBaseTenantDel
{
    /// <summary>
    /// 书名
    /// </summary>
    [SugarColumn(ColumnDescription = "书名", Length = 128)]
    [Required, MaxLength(128)]
    public string Name { get; set; }

    /// <summary>
    /// 作者
    /// </summary>
    [SugarColumn(ColumnDescription = "作者", Length = 64)]
    [MaxLength(64)]
    public string? Author { get; set; }

    /// <summary>
    /// 出版日期
    /// </summary>
    [SugarColumn(ColumnDescription = "出版日期", IsNullable = true)]
    public DateTime? PublishDate { get; set; }
}
```

输入输出示例：

```csharp
public class BookInput : BasePageInput
{
    public string? Name { get; set; }
}

public class AddBookInput
{
    [Required, MaxLength(128)]
    public string Name { get; set; }

    [MaxLength(64)]
    public string? Author { get; set; }

    public DateTime? PublishDate { get; set; }
}

public class UpdateBookInput : AddBookInput
{
    [Required]
    public long Id { get; set; }
}
```

Service 示例：

```csharp
namespace Admin.NET.Application;

/// <summary>
/// 图书管理服务
/// </summary>
[ApiDescriptionSettings("业务模块", Name = "Book", Order = 100)]
public class BookService : IDynamicApiController, ITransient
{
    private readonly SqlSugarRepository<Book> _bookRep;

    public BookService(SqlSugarRepository<Book> bookRep)
    {
        _bookRep = bookRep;
    }

    /// <summary>
    /// 分页查询图书
    /// </summary>
    [DisplayName("分页查询图书")]
    public async Task<SqlSugarPagedList<Book>> Page(BookInput input)
    {
        return await _bookRep.AsQueryable()
            .WhereIF(!string.IsNullOrWhiteSpace(input.Name), u => u.Name.Contains(input.Name))
            .OrderBy(u => u.CreateTime, OrderByType.Desc)
            .ToPagedListAsync(input.Page, input.PageSize);
    }

    /// <summary>
    /// 新增图书
    /// </summary>
    [DisplayName("新增图书")]
    public async Task Add(AddBookInput input)
    {
        var entity = input.Adapt<Book>();
        await _bookRep.InsertAsync(entity);
    }

    /// <summary>
    /// 编辑图书
    /// </summary>
    [DisplayName("编辑图书")]
    public async Task Update(UpdateBookInput input)
    {
        var entity = await _bookRep.GetFirstAsync(u => u.Id == input.Id);
        if (entity == null) throw Oops.Oh("图书不存在");

        entity.Name = input.Name;
        entity.Author = input.Author;
        entity.PublishDate = input.PublishDate;
        await _bookRep.UpdateAsync(entity);
    }

    /// <summary>
    /// 删除图书
    /// </summary>
    [DisplayName("删除图书")]
    public async Task Delete(BaseIdInput input)
    {
        await _bookRep.DeleteAsync(u => u.Id == input.Id);
    }
}
```

说明：

- `BookService` 是教学示例，命名空间、基类、输入基类需按项目真实可用类型调整。
- 若需要软删除，请确认仓储删除是否触发软删除过滤；不要直接物理删重要业务数据。
- 权限菜单建议配置：`book:page`、`book:add`、`book:update`、`book:delete`。

### 6. 如何验证

1. 构建后端。
2. 启动后端。
3. 打开 Scalar/OpenAPI，找到 `Book` 分组。
4. 调用 `Page`、`Add`、`Update`、`Delete`。
5. 前端运行 `build-api-ps` 生成 `BookApi`。
6. 前端 CRUD 页面调用接口。

### 7. 常见错误

- 命名空间不对：Furion 扫描不到服务。
- DTO 缺校验：脏数据入库。
- 多租户表没租户字段：数据隔离风险。
- 生成前端 API 后手改生成文件：下次生成被覆盖。

### 8. 延伸学习

学习关键词：动态 API、Mapster、SqlSugarRepository、BasePageInput、权限编码。

## 9. 鉴权、Token 与统一认证

### 1. 新手先懂这一句话

用户登录拿到 JWT Token，后续请求带 Token，后端认证用户身份并按权限决定是否放行。

### 2. 这个东西是什么

JWT 是一种自包含 Token。401 表示没有有效身份，403 表示身份有效但权限不足。

### 3. 它在 Admin.NET 项目里的位置

- 认证注册：`Startup.cs` 的 `services.AddJwt<JwtHandler>(enableGlobalAuthorize: true)`
- 登录服务：`Admin.NET.Core\Service\Auth\SysAuthService.cs`
- 前端登录：`Web\src\views\login\component\account.vue`
- 前端 Token 处理：`Web\src\utils\axios-utils.ts`

### 4. 源码导读

`Startup.cs` 支持 URL query token：

```csharp
if (httpContext.Request.Query.ContainsKey("token"))
    context.Token = httpContext.Request.Query["token"];
```

这和前端登录组件中处理 `route.query.token` 的第三方登录场景相呼应。

### 5. 实操步骤

1. 登录接口校验账号、密码、验证码、租户。
2. 成功后后端返回 accessToken。
3. 前端保存 Token。
4. 请求拦截器加 `Authorization: Bearer ...`。
5. 后端 JWT 中间件认证。
6. 授权中间件判断权限。

```mermaid
sequenceDiagram
    participant U as 用户
    participant F as 前端
    participant A as SysAuthService
    participant J as JWT
    U->>F: 输入账号密码
    F->>A: 登录请求
    A->>A: 校验用户/租户/验证码
    A->>J: 生成 Token
    J-->>F: accessToken
    F->>F: 保存 Token
    F->>A: 后续请求携带 Authorization
```

### 6. 如何验证

Network 中登录响应包含 Token，后续请求头包含 `Authorization`。删除 Token 后访问受保护接口应返回 401。

### 7. 常见错误

- 登录失败：密码加密、公钥、验证码、租户、账号状态都要查。
- Token 无效：过期、签名不匹配、服务端密钥变化。
- 401/403 混淆：401 先看登录态，403 先看权限。

### 8. 延伸学习

学习关键词：JWT Bearer、Refresh Token、Authorize、Claim。

## 10. 权限系统

### 1. 新手先懂这一句话

权限系统控制“谁能看见什么菜单、点什么按钮、查到哪些数据”。

### 2. 这个东西是什么

功能权限控制菜单和按钮，数据权限控制查询范围。用户通过角色获得菜单和按钮权限，角色也可配置数据范围。

### 3. 它在 Admin.NET 项目里的位置

- 用户实体：`Entity\SysUser.cs`
- 角色实体：`Entity\SysRole.cs`
- 菜单实体：`Entity\SysMenu.cs`
- 用户服务：`Service\User\SysUserService.cs`
- 角色服务：`Service\Role\SysRoleService.cs`
- 菜单服务：`Service\Menu\SysMenuService.cs`
- 数据权限枚举：`Admin.NET.Core\Enum\DataScopeEnum.cs`

### 4. 源码导读

`SysMenu`：

```csharp
public MenuTypeEnum Type { get; set; } // 1目录 2菜单 3按钮
public string? Permission { get; set; } // 权限标识
```

`SysRole`：

```csharp
public DataScopeEnum DataScope { get; set; } = DataScopeEnum.Self;
```

### 5. 实操步骤

新增业务模块权限：

1. 菜单：`图书管理`，类型菜单。
2. 按钮：`查询` `新增` `编辑` `删除`，类型按钮。
3. 权限码：`book:page`、`book:add`、`book:update`、`book:delete`。
4. 前端按钮使用相同 `v-auth`。
5. 角色授权菜单和按钮。
6. 重新登录验证。

### 6. 如何验证

不同角色登录：

- 未授权角色看不到菜单。
- 只授权查询的角色看不到新增/编辑/删除按钮。
- 数据权限受限角色只能查到允许范围内的数据。

### 7. 常见错误

- 菜单有但按钮没有：只授权了菜单，没授权按钮。
- 按钮显示但接口 403：前端权限和后端权限不同步。
- 角色配置后不生效：缓存或登录态未刷新。

### 8. 延伸学习

学习关键词：RBAC、菜单权限、按钮权限、数据权限、组织机构。

## 11. 多租户 SAAS

### 1. 新手先懂这一句话

多租户就是一套系统服务多个客户，`TenantId` 用来隔离不同客户的数据。

### 2. 这个东西是什么

同一张表里保存多个租户的数据时，必须在查询和写入时带租户隔离，否则 A 租户可能看到 B 租户数据。

### 3. 它在 Admin.NET 项目里的位置

- 租户基类：`EntityBaseTenant`、`EntityBaseTenantDel`、`EntityBaseTenantOrg`
- 租户实体：`Entity\SysTenant*.cs`
- 租户服务：`Service\Tenant\SysTenantService.cs`
- 租户配置：`Service\Config\SysTenantConfigService.cs`

### 4. 源码导读

```csharp
public abstract class EntityBaseTenant : EntityBase, ITenantIdFilter
{
    public virtual long? TenantId { get; set; }
}
```

### 5. 实操步骤

新增业务表时先问：

1. 这张表是否各租户独立？
2. 是否需要机构数据权限？
3. 超级管理员是否能看全部？
4. 租户管理员是否只能看本租户？

### 6. 如何验证

创建两个租户，各新增一条业务数据，用不同租户用户登录，互相看不到对方数据。

### 7. 常见错误

- 忘记继承租户基类：串数据。
- 初始化种子没有租户：租户环境数据异常。
- 超级管理员逻辑写死：影响租户隔离。

### 8. 延伸学习

学习关键词：SaaS、多租户、TenantId、数据隔离。

## 12. 缓存管理

### 1. 新手先懂这一句话

缓存把常用数据放到内存或 Redis，提升速度，但也可能导致“数据库改了页面还没变”。

### 2. 这个东西是什么

内存缓存只在当前进程有效，Redis 适合集群共享。项目通过 `services.AddCache()` 注册缓存。

### 3. 它在 Admin.NET 项目里的位置

- 注册：`Startup.cs` 的 `services.AddCache()`
- 实现：`Admin.NET.Core\Cache\CacheSetup.cs`
- Docker 配置：`docker\app\Configuration\Cache.json`
- Redis 服务：`docker\docker-compose.yml`

### 4. 源码导读

Docker `Cache.json`：

```json
"CacheType": "Redis",
"Redis": {
  "Configuration": "server=redis:6379;password=123456;db=5;"
}
```

### 5. 实操步骤

适合缓存：

- 字典。
- 配置。
- 权限。
- 验证码。
- 多语言文本。

更新数据后要确认是否需要清缓存或刷新登录态。

### 6. 如何验证

修改字典后刷新页面，如果旧值仍显示，检查缓存和前端 Session/Pinia。

### 7. 常见错误

- Redis 连接失败：容器名、端口、密码、db。
- key 冲突：缓存前缀不统一。
- 缓存穿透：高频查不存在数据。

### 8. 延伸学习

学习关键词：MemoryCache、Redis、缓存失效、缓存一致性。

## 13. 日志记录

### 1. 新手先懂这一句话

日志是后端排错的第一证据，500 错误不能靠猜，要看异常日志和请求日志。

### 2. 这个东西是什么

日志记录登录、操作、异常、SQL、系统运行状态。生产日志要脱敏，不能泄露密码、Token、密钥。

### 3. 它在 Admin.NET 项目里的位置

- 注册：`Startup.cs` 的 `services.AddLoggingSetup()`
- 日志目录：`Admin.NET.Core\Logging`
- 日志实体：`Entity\SysLog*.cs`
- 前端页面：`Web\src\views\system\log`
- Docker 配置：`docker\app\Configuration\Logging.json`

### 4. 源码导读

`Startup.cs`：

```csharp
services.AddSensitiveDetection();
services.AddLoggingSetup();
```

同时统一结果和异常处理由 Furion/项目配置参与。

### 5. 实操步骤

定位 500：

1. 看前端 Network Response。
2. 看后端控制台。
3. 看日志文件或日志表。
4. 找到异常堆栈第一处业务代码。

### 6. 如何验证

故意传非法参数，应返回业务错误且日志不泄露敏感信息。

### 7. 常见错误

- 只看前端弹窗：信息不完整。
- 日志记录明文密码：严重安全问题。
- 生产打开开发异常页：泄露内部路径和堆栈。

### 8. 延伸学习

学习关键词：structured logging、log4net、异常脱敏、操作日志。

## 14. 文件上传下载

### 1. 新手先懂这一句话

上传下载不是普通 JSON，请求格式、文件大小、后缀、存储位置和权限都要校验。

### 2. 这个东西是什么

上传常用 `multipart/form-data`。项目支持本地存储和 OSS/MinIO 等对象存储，具体是否启用看配置。

### 3. 它在 Admin.NET 项目里的位置

- 文件服务：`Service\File\SysFileService.cs`
- 文件提供者：`Service\File\SysFileProviderService.cs`
- 注册：`Startup.cs` 的 `services.AddOSSService(...)`
- 上传配置：`docker\app\Configuration\Upload.json`
- 前端页面：`Web\src\views\system\file`

### 4. 源码导读

`Upload.json`：

```json
"Upload": {
  "Path": "upload/{yyyy}/{MM}/{dd}",
  "MaxSize": 51200,
  "ContentType": [ "image/jpg", "image/png", "application/pdf", "application/vnd.ms-excel" ]
}
```

### 5. 实操步骤

1. 前端用 `ElUpload` 或生成 API 上传。
2. 不要手动把上传请求头固定成 `application/json`。
3. 后端校验大小、类型、权限。
4. 返回文件 URL 或文件 Id。

### 6. 如何验证

上传图片、小 PDF、超大文件、非法后缀各测一次。非法文件应被拒绝。

### 7. 常见错误

- 文件为空：Content-Type 错。
- 文件太大：超过 `MaxSize`。
- 中文名乱码：响应头编码问题。
- OSS 配置未启用：仍走本地存储或失败。

### 8. 延伸学习

学习关键词：multipart/form-data、OSS、MinIO、MIME、文件安全。

## 15. 导入导出

### 1. 新手先懂这一句话

导入导出本质是把 Excel 与业务数据互相转换，重点是模板、校验、错误行和大数据量风险。

### 2. 这个东西是什么

项目依赖 `Magicodes.IE.Excel`、`Magicodes.IE.Pdf`、`Magicodes.IE.Word`、`MiniExcel`、`MiniWord`。

### 3. 它在 Admin.NET 项目里的位置

- 依赖：`Admin.NET.Core.csproj`
- 系统代码生成和文件服务中可能使用导入导出能力，具体业务入口需按页面/服务追踪。
- 前端 Excel 工具：`Web\src\utils\exportExcel.ts`

### 4. 源码导读

`Admin.NET.Core.csproj`：

```xml
<PackageReference Include="Magicodes.IE.Excel" Version="2.8.4" />
<PackageReference Include="MiniExcel" Version="1.44.1" />
```

### 5. 实操步骤

1. 先定义导入模板字段。
2. 上传 Excel。
3. 后端逐行校验。
4. 错误行返回给前端。
5. 导出大数据时分页/异步，避免一次性加载全部。

### 6. 如何验证

准备正确模板、缺必填字段、重复数据、超大文件四类样本。

### 7. 常见错误

- 模板列名变动：导入失败。
- 错误行无反馈：用户无法修复。
- 大数据导出占满内存：需要分页或后台任务。

### 8. 延伸学习

学习关键词：Excel import/export、模板校验、流式导出。

## 16. 模板打印

### 1. 新手先懂这一句话

模板打印是把业务数据填进预设模板，生成可打印页面、PDF 或打印任务。

### 2. 这个东西是什么

前端依赖 `vue-plugin-hiprint` 和 `print-js`，并存在打印页面。

### 3. 它在 Admin.NET 项目里的位置

- 前端打印页面：`Web\src\views\system\print`
- 前端 hiprint 组件：`Web\src\views\system\print\component\hiprint`
- 后端打印实体：`Entity\SysPrint.cs`
- 后端打印 API：`Web\src\api-services\apis\sys-print-api.ts` 对应后端服务待进一步追踪

### 4. 源码导读

前端 `main.ts`：

```ts
import { disAutoConnect } from 'vue-plugin-hiprint';
disAutoConnect();
```

### 5. 实操步骤

1. 在打印模板页面设计模板。
2. 后端提供业务数据接口。
3. 前端把数据绑定到模板。
4. 打印或导出 PDF。

### 6. 如何验证

打印预览字段正确、分页正确、纸张尺寸正确、浏览器打印无错位。

### 7. 常见错误

- 模板字段和后端数据字段不一致。
- 浏览器缩放导致错位。
- 源码中完整后端打印流程需按具体服务继续确认。

### 8. 延伸学习

学习关键词：hiprint、print-js、PDF、打印模板。

## 17. 即时通讯 SignalR

### 1. 新手先懂这一句话

SignalR 用来让服务器主动推送消息给浏览器，比如在线用户、公告通知、强制下线。

### 2. 这个东西是什么

普通 HTTP 是前端问一次后端答一次，SignalR 可以保持连接，后端有消息时主动推送。

### 3. 它在 Admin.NET 项目里的位置

- 注册：`Startup.cs` 的 `services.AddSignalR(...)`
- Hub：`Admin.NET.Core\Hub\OnlineUserHub.cs`
- Hub 接口：`Admin.NET.Core\Hub\IOnlineUserHub.cs`
- 前端连接：`Web\src\views\system\onlineUser\signalR.ts`
- Docker Nginx WebSocket 代理：`docker\nginx\conf\nginx.conf`

### 4. 源码导读

`Startup.cs`：

```csharp
services.AddSignalR(options =>
{
    options.EnableDetailedErrors = true;
    options.KeepAliveInterval = TimeSpan.FromSeconds(15);
    options.ClientTimeoutInterval = TimeSpan.FromSeconds(30);
});
```

Nginx：

```nginx
location /prod-api/hubs {
  proxy_pass http://adminNet:5005/hubs;
  proxy_set_header Upgrade $http_upgrade;
  proxy_set_header Connection "upgrade";
}
```

### 5. 实操步骤

1. 后端启动。
2. 前端登录。
3. 打开在线用户页面。
4. Network 看 WebSocket/SignalR 连接。

### 6. 如何验证

多个浏览器登录，在线用户列表或通知推送符合预期。

### 7. 常见错误

- WebSocket 被 Nginx 阻断：缺少 Upgrade 头。
- Token 过期：连接失败或被断开。
- 跨域：SignalR 需要 CORS 支持，源码配置 `SignalRSupport: true`。

### 8. 延伸学习

学习关键词：SignalR、Hub、WebSocket、长连接。

## 18. 定时任务

### 1. 新手先懂这一句话

定时任务是在指定时间自动执行的后端逻辑，比如清理日志、同步状态、生成报表。

### 2. 这个东西是什么

项目使用 Sundial 调度。Cron 表达式描述执行时间。

### 3. 它在 Admin.NET 项目里的位置

- 注册：`Startup.cs` 的 `services.AddSchedule(...)`
- Job 目录：`Admin.NET.Core\Job`
- 任务服务：`Service\Job\SysJobService.cs`
- 前端页面：`Web\src\views\system\job`
- 看板路径：`/schedule`

### 4. 源码导读

```csharp
services.AddSchedule(options =>
{
    options.AddPersistence<DbJobPersistence>();
    options.AddMonitor<JobMonitor>();
});
```

### 5. 实操步骤

1. 写 Job 类。
2. 在系统任务页面配置 Job。
3. 设置 Cron。
4. 开启任务。
5. 查看执行日志。

### 6. 如何验证

任务到点执行一次，日志记录成功；失败时能看到错误原因。

### 7. 常见错误

- Cron 写错：任务不执行或执行太频繁。
- 集群重复执行：需要分布式锁或调度框架配置。
- Job 中吞异常：调度系统无法感知失败。

### 8. 延伸学习

学习关键词：Sundial、Cron、后台任务、幂等。

## 19. 消息队列

### 1. 新手先懂这一句话

消息队列用于把耗时或跨系统任务异步化，但不能拿它替代所有函数调用。

### 2. 这个东西是什么

生产者发送消息，消费者处理消息。适合削峰、异步通知、跨系统集成。

### 3. 它在 Admin.NET 项目里的位置

- 依赖：`RabbitMQ.Client` 在 `Admin.NET.Core.csproj`
- 事件总线：`Startup.cs` 的 `services.AddEventBus(...)`
- Redis 事件存储：`Admin.NET.Core\EventBus\RedisEventSourceStorer.cs`
- RabbitMQ 示例配置在 `Startup.cs` 注释块中

### 4. 源码导读

`Startup.cs` 当前按缓存类型可能替换为 Redis 事件源存储；RabbitMQ 代码是注释状态。

### 5. 实操步骤

适合用 MQ：

- ERP/MES/WMS 异步同步。
- 短信邮件发送。
- 大批量导入后后台处理。

不适合用 MQ：

- 必须立即返回强一致结果的核心事务。
- 简单本地方法调用。

### 6. 如何验证

发送消息后，消费者处理成功；重复消息不会造成重复扣库存、重复审批等问题。

### 7. 常见错误

- 消息丢失：缺少持久化和确认。
- 重复消费：业务没有幂等。
- 顺序依赖强：队列并发可能打乱处理顺序。

### 8. 延伸学习

学习关键词：RabbitMQ、事件总线、幂等、最终一致性。

## 20. 远程请求

### 1. 新手先懂这一句话

后端调用第三方接口时，要统一处理超时、重试、鉴权和日志，不能把密钥写死。

### 2. 这个东西是什么

远程请求是服务端作为客户端去调用别的系统，例如 ERP、微信、短信平台。

### 3. 它在 Admin.NET 项目里的位置

- 注册：`Startup.cs` 的 `services.AddHttpRemote()`
- 微信依赖：`SKIT.FlurlHttpClient.Wechat.*`
- 短信依赖：`AlibabaCloud.SDK.Dysmsapi20170525`、`TencentCloudSDK.Sms`
- 邮件依赖：`MailKit`

### 4. 源码导读

`Startup.cs`：

```csharp
services.AddHttpRemote();
```

### 5. 实操步骤

1. 第三方地址、Key、Secret 放配置。
2. 设置超时。
3. 记录请求摘要和响应状态。
4. 对可重试错误重试，对业务错误 Fail Fast。

### 6. 如何验证

用测试环境 Key 调用，模拟超时、401、签名错误、业务失败。

### 7. 常见错误

- 密钥硬编码。
- 没有超时导致线程长期占用。
- 重试非幂等接口导致重复扣款/重复下单。

### 8. 延伸学习

学习关键词：HttpClient、Furion remote request、timeout、retry、circuit breaker。

## 21. 接口限流

### 1. 新手先懂这一句话

限流是保护系统不被高频请求打垮，特别适合登录、验证码、开放 API。

### 2. 这个东西是什么

IP 限流按客户端 IP，用户限流按用户身份，接口限流按具体 API。

### 3. 它在 Admin.NET 项目里的位置

- 依赖：`AspNetCoreRateLimit`
- 注册：`Startup.cs` 的 `services.AddInMemoryRateLimiting()`
- 管道：`UseIpRateLimiting()`、`UseClientRateLimiting()`、`UsePolicyRateLimit()`
- 配置模型：`Admin.NET.Core\Option\RateLimitOptions.cs`

### 4. 源码导读

```csharp
services.AddInMemoryRateLimiting();
services.AddSingleton<IRateLimitConfiguration, RateLimitConfiguration>();
app.UseIpRateLimiting();
app.UseClientRateLimiting();
app.UsePolicyRateLimit();
```

### 5. 实操步骤

1. 确定保护接口。
2. 确定按 IP、用户还是接口限流。
3. 配置阈值。
4. 压测验证误伤率。

### 6. 如何验证

短时间重复请求登录/验证码，超过阈值应被拒绝。

### 7. 常见错误

- 反向代理后 IP 都一样：需要 ForwardedHeaders 配置。
- 阈值太低：误伤正常用户。
- 只限流前端按钮：绕过前端仍可刷接口。

### 8. 延伸学习

学习关键词：rate limit、IP whitelist、reverse proxy。

## 22. 国密信创

### 1. 新手先懂这一句话

国密是中国商用密码算法体系，常见 SM2、SM3、SM4；信创关注国产软硬件环境适配。

### 2. 这个东西是什么

SM2 常用于非对称加密/签名，SM3 类似哈希摘要，SM4 是对称加密。

### 3. 它在 Admin.NET 项目里的位置

- 前端登录加密：`Web\src\views\login\component\account.vue` 使用 `sm-crypto-v2`
- 前端公钥：`Web\.env` 的 `VITE_SM_PUBLIC_KEY`
- 后端配置：`docker\app\Configuration\App.json` 的 `Cryptogram`
- 后端依赖：`BouncyCastle.Cryptography`

### 4. 源码导读

Docker `App.json`：

```json
"Cryptogram": {
  "CryptoType": "SM2",
  "PublicKey": "...",
  "PrivateKey": "..."
}
```

### 5. 实操步骤

1. 登录密码前端用公钥加密。
2. 后端用私钥解密或校验。
3. 生产密钥必须重新生成并妥善保管。

### 6. 如何验证

改错公钥后登录应失败；使用匹配密钥登录应成功。

### 7. 常见错误

- 示例私钥进入生产：严重风险。
- 前后端公私钥不匹配：登录失败。
- 误把加密当哈希：加密可解密，哈希不可逆。

### 8. 延伸学习

学习关键词：SM2、SM3、SM4、BouncyCastle、国产化适配。

## 23. 邮件、短信、微信对接

### 1. 新手先懂这一句话

第三方通知能力都靠配置和外部平台凭证，代码里不能写死密钥。

### 2. 这个东西是什么

邮件用于通知，短信用于验证码/告警，微信用于登录、支付、小程序或公众号场景。

### 3. 它在 Admin.NET 项目里的位置

- 配置模型：`Option\EmailOptions.cs`、`SMSOptions.cs`、`WechatOptions.cs`、`WechatPayOptions.cs`
- 依赖：`MailKit`、阿里云短信、腾讯云短信、SKIT 微信 SDK
- 前端页面：`Web\src\views\system\weChatPay`、`weChatUser`

### 4. 源码导读

`Admin.NET.Core.csproj` 中包含相关依赖，说明框架支持这些集成，但具体启用需看配置。

### 5. 实操步骤

1. 到第三方平台申请 Key。
2. 写入安全配置。
3. 本地用测试模板验证。
4. 生产限制频率并记录日志。

### 6. 如何验证

发送测试邮件/短信/微信请求，检查平台回执和系统日志。

### 7. 常见错误

- 签名错误。
- 模板未审核。
- 回调地址外网不可达。
- 频率限制触发。

### 8. 延伸学习

学习关键词：MailKit、SMS provider、Wechat SDK、callback。

## 24. 图片压缩

### 1. 新手先懂这一句话

图片压缩能减少存储和网络传输，但要控制质量、尺寸、格式，不能破坏业务原图要求。

### 2. 这个东西是什么

项目注册了 ImageSharp Web，可处理图片相关能力。

### 3. 它在 Admin.NET 项目里的位置

- 依赖：`SixLabors.ImageSharp.Web`
- 注册：`Startup.cs` 的 `services.AddImageSharp()`
- 管道：`app.UseImageSharp()`

### 4. 源码导读

```csharp
services.AddImageSharp();
app.UseImageSharp();
```

### 5. 实操步骤

上传图片时若要压缩：

1. 明确最大宽高。
2. 明确输出格式。
3. 明确压缩质量。
4. 保存原图还是只保存压缩图需业务确认。

### 6. 如何验证

上传大图后，检查文件大小、显示质量、EXIF 信息是否符合预期。

### 7. 常见错误

- 质量过低：图片不可用。
- 误压缩证件照或质检图片：业务证据失真。
- 当前源码中完整业务压缩入口需按具体上传服务继续确认。

### 8. 延伸学习

学习关键词：ImageSharp、resize、thumbnail、image metadata。

## 25. 代码生成

### 1. 新手先懂这一句话

代码生成能快速生成 CRUD，但生成后必须审查，不能不看就上生产。

### 2. 这个东西是什么

代码生成通常根据数据库表生成 Entity、Service、Controller/动态 API、前端页面和 API 客户端。

### 3. 它在 Admin.NET 项目里的位置

- 后端服务：`Service\CodeGen\SysCodeGenService.cs`
- 后端配置：`Option\CodeGenOptions.cs`
- 前端页面：`Web\src\views\system\codeGen`
- 前端生成 API 脚本：`Web\api_build`
- 前端命令：`pnpm run build-api-ps`

### 4. 源码导读

前端 `package.json`：

```json
"build-api-ps": "cd api_build/ && pwsh -ExecutionPolicy Bypass -File build.ps1"
```

### 5. 实操步骤

1. 先设计表。
2. 使用代码生成生成初稿。
3. 检查 Entity 基类、字段类型、权限码、查询条件。
4. 检查前端页面权限、表单校验、字典。
5. 后端接口变更后重新生成 `api-services`。

### 6. 如何验证

生成后运行后端 build、前端 build，手工测试增删改查和权限。

### 7. 常见错误

- 生成代码不审查。
- 手改生成文件后再次生成被覆盖。
- 表设计不合理导致生成页面也不合理。

### 8. 延伸学习

学习关键词：scaffold、code generator、OpenAPI client generation。

## 26. OpenAPI / Swagger / Scalar

### 1. 新手先懂这一句话

OpenAPI 是接口说明书，Swagger/Scalar 是把说明书展示成可测试网页。

### 2. 这个东西是什么

后端提供 OpenAPI 文档后，前端可以根据它生成 TypeScript API 客户端。

### 3. 它在 Admin.NET 项目里的位置

- 注册：`Startup.cs` 的 `app.UseInject(...)`
- Scalar：`endpoints.MapScalarApiReference("sapi", ...)`
- 配置：`AppSettings:InjectSpecificationDocument`
- 前端生成脚本：`Web\api_build`

### 4. 源码导读

```csharp
endpoints.MapScalarApiReference("sapi", options =>
{
    options.WithTitle("Admin.NET");
});
```

### 5. 实操步骤

1. 启动后端。
2. 访问 Scalar 路径，通常包含 `/sapi`，具体以运行输出和路由为准。
3. 找到接口。
4. 填参数测试。
5. 后端接口变更后运行前端 API 生成。

### 6. 如何验证

接口文档能打开，登录/业务接口能测试，生成的 `src/api-services` 出现对应 API 和模型。

### 7. 常见错误

- 生产关闭文档：`InjectSpecificationDocument` 配置影响。
- 接口分组找不到：检查 `ApiDescriptionSettings`。
- 生成客户端失败：后端未启动或文档地址不对。

### 8. 延伸学习

学习关键词：OpenAPI、Swagger、Scalar、typescript-axios。

## 27. 插件体系

### 1. 新手先懂这一句话

插件把可选能力拆出去，主系统按需要引用，减少核心代码膨胀。

### 2. 这个东西是什么

当前解决方案有多个插件项目，部分被应用层引用，部分存在但启用方式待确认。

### 3. 它在 Admin.NET 项目里的位置

- `Plugins\Admin.NET.Plugin.ApprovalFlow`
- `Plugins\Admin.NET.Plugin.DingTalk`
- `Plugins\Admin.NET.Plugin.GoView`
- `Plugins\Admin.NET.Plugin.K3Cloud`
- `Plugins\Admin.NET.Plugin.ReZero`
- `Plugins\Admin.NET.Plugin.WorkWeixin`

### 4. 源码导读

`Admin.NET.Application.csproj` 当前直接引用：

```xml
<ProjectReference Include="..\Plugins\Admin.NET.Plugin.ApprovalFlow\Admin.NET.Plugin.ApprovalFlow.csproj" />
<ProjectReference Include="..\Plugins\Admin.NET.Plugin.DingTalk\Admin.NET.Plugin.DingTalk.csproj" />
<ProjectReference Include="..\Plugins\Admin.NET.Plugin.GoView\Admin.NET.Plugin.GoView.csproj" />
```

### 5. 实操步骤

新增插件思路：

1. 创建独立插件项目。
2. 引用 `Admin.NET.Core`。
3. 放实体、服务、配置、种子数据。
4. 应用层按需引用。
5. 前端放 `api-plugins` 和插件页面。

### 6. 如何验证

构建解决方案，启动后插件接口出现在 OpenAPI，前端插件页面能请求接口。

### 7. 常见错误

- 插件项目在解决方案中但未被引用：运行时不一定生效。
- 插件配置未复制：启动读取不到。
- 插件权限菜单未初始化：前端看不到入口。

### 8. 延伸学习

学习关键词：modular monolith、plugin architecture、project reference。

## 28. 测试与调试

### 1. 新手先懂这一句话

构建验证代码能编译，单元测试验证函数逻辑，UI 自动化测试验证浏览器操作，但当前测试项目不能盲目跑。

### 2. 这个东西是什么

`dotnet build` 编译，`dotnet run` 启动，`dotnet test` 运行测试。断点调试用于逐行看变量。

### 3. 它在 Admin.NET 项目里的位置

- 测试项目：`Admin.NET.Test`
- 测试基类：`Admin.NET.Test\BaseTest.cs`
- UI 测试：`Admin.NET.Test\User\UserTest.cs`
- 工具测试：`Admin.NET.Test\Utils`

### 4. 源码导读

`BaseTest.cs`：

```csharp
private readonly string _baseUrl = "http://localhost:8888";
protected readonly EdgeDriver Driver = new();
```

`UserTest.cs` 包含：

```csharp
WaitEnter();
```

这会阻塞等待用户回车，不适合无人值守 CI。

### 5. 实操步骤

运行目录：`C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Admin.NET`

```powershell
dotnet build .\Admin.NET.sln -f net8.0
dotnet run --project .\Admin.NET.Web.Entry\Admin.NET.Web.Entry.csproj -f net8.0
dotnet test .\Admin.NET.Test\Admin.NET.Test.csproj -f net8.0
```

注意：执行 `dotnet test` 前要确认 EdgeDriver、前端 `http://localhost:8888` 和阻塞输入问题。

### 6. 如何验证

构建 0 error。单元测试通过。UI 测试如果要跑，应能打开浏览器并完成脚本。

### 7. 常见错误

- SDK 缺失。
- net8/net10 目标不匹配。
- Selenium 驱动版本与浏览器不匹配。
- 前端没启动导致 UI 测试失败。

### 8. 延伸学习

学习关键词：xUnit、Selenium、breakpoint、Watch、Call Stack、SQL log。

## 29. Docker 与部署

### 1. 新手先懂这一句话

Docker 把前端、后端、数据库、Redis、MinIO、Nginx 等服务编排起来，但当前配置存在版本和端口不一致，使用前必须复核。

### 2. 这个东西是什么

Docker 是容器运行环境，docker-compose 用一个 YAML 文件启动多个容器。

### 3. 它在 Admin.NET 项目里的位置

- Compose：`docker\docker-compose.yml`
- Nginx：`docker\nginx\conf\nginx.conf`
- 后端 Dockerfile：`Admin.NET.Web.Entry\Dockerfile`
- Docker 配置：`docker\app\Configuration`

### 4. 源码导读

Compose 服务：

- Nginx：`9100:80`、`9103:443`
- MySQL：`9101:3306`
- Redis：`6379:6379`
- MinIO：`9104:9000`、`9105:9001`
- TDengine：`6030`、`6041`、`6044-6049`、`6060`
- adminNet：镜像 `mcr.microsoft.com/dotnet/aspnet:9.0`，映射 `9102:5050`

冲突点：

- 项目 csproj 是 `net8.0;net10.0`，Compose 挂载 `bin/Release/net9.0`。
- `Admin.NET.Web.Entry\Dockerfile` 使用 `mcr.microsoft.com/dotnet/aspnet:6.0`。
- Nginx 代理 `adminNet:5005`，Compose 端口映射写 `9102:5050`。

### 5. 实操步骤

使用前先确认：

1. 后端实际发布目标框架。
2. 后端容器监听端口。
3. Nginx 代理端口。
4. 前端 `VITE_API_URL` 是否应为 `/prod-api`。
5. 数据库、Redis、MinIO 密码是否为生产安全配置。

### 6. 如何验证

容器启动后：

- Nginx 页面可访问。
- `/prod-api/` 能代理到后端。
- SignalR `/prod-api/hubs` 能升级 WebSocket。
- 后端能连数据库和 Redis。

### 7. 常见错误

- 端口冲突。
- 容器内地址写 localhost。
- 目标框架目录不存在。
- 示例密码进入生产。

### 8. 延伸学习

学习关键词：Dockerfile、docker-compose、Nginx、reverse proxy、container network。

## 30. 后端常见问题 FAQ

1. `dotnet` 命令找不到？安装 .NET SDK 并配置 PATH。
2. 只有 Runtime 没有 SDK？安装 SDK，Runtime 不能编译。
3. 构建失败怎么办？先看第一条 error。
4. 目标框架不匹配？确认 SDK 支持 `net8.0` 或 `net10.0`。
5. NuGet 还原失败？检查网络、源、包版本。
6. 数据库连接失败？检查连接串、服务、账号密码、容器网络。
7. Redis 连接失败？检查 `Cache.json`、密码、db、端口。
8. 登录失败？检查账号、密码加密、验证码、租户、用户状态。
9. Token 无效？检查 JWT 配置、过期时间、签名。
10. 401？未登录或 Token 无效。
11. 403？没有权限。
12. 500？看后端日志和异常堆栈。
13. Swagger/Scalar 打不开？检查 `InjectSpecificationDocument` 和启动路由。
14. 接口跨域？检查 CORS 和请求地址。
15. 菜单没权限？角色未授权菜单。
16. 按钮没权限？按钮菜单权限码未授权。
17. 数据权限不生效？检查角色 `DataScope` 和实体是否有机构字段。
18. 多租户串数据？检查实体基类和租户过滤。
19. 上传失败？检查大小、MIME、存储配置。
20. 下载乱码？检查响应头文件名编码。
21. 导入 Excel 失败？检查模板列、字段类型、必填校验。
22. 定时任务不执行？检查 Cron、任务状态、调度服务。
23. SignalR 连不上？检查 Token、CORS、Nginx WebSocket。
24. Docker 端口冲突？换宿主机端口或停掉占用服务。
25. 配置文件没加载？检查 `ConfigurationScanDirectories` 和输出目录。
26. 数据库表不存在？检查初始化表配置和实体扫描。
27. 字段不存在？Entity 与数据库未同步。
28. SQL 很慢？看索引、分页、查询条件。
29. 日志太多？调整日志级别和输出。
30. 生产泄露异常？关闭开发异常页，统一异常脱敏。
31. OSS 上传失败？检查 Provider、Endpoint、Bucket、Key。
32. 邮件发送失败？检查 SMTP、端口、SSL、账号。
33. 短信发送失败？检查签名、模板、频率限制。
34. 微信回调失败？检查公网地址和签名。
35. 代码生成后编译失败？检查命名空间、字段类型、依赖。
36. 前端 API 没更新？运行 `pnpm run build-api-ps`。
37. UI 测试卡住？`Console.ReadLine()` 阻塞。
38. EdgeDriver 报错？浏览器版本和驱动版本不匹配。
39. Docker 后端起不来？检查 net9/net8/net10 目录冲突。
40. Nginx 代理 502？后端容器未启动或端口不一致。
41. 限流误伤？检查真实客户端 IP 和阈值。
42. 缓存不更新？清理 Redis 或刷新登录态。
43. 数据库初始化重复？检查种子增量配置。
44. 示例账号密码安全吗？只能本地演示，生产必须改。

## 31. 后端学习路线

### 第 1 周：C# 基础语法

- Day 1：变量、类型、字符串。验收：写用户信息类。
- Day 2：if、switch、循环。验收：写状态判断。
- Day 3：方法、参数、返回值。验收：写密码强度检查方法。
- Day 4：class、property。验收：仿写 `Book` 实体。
- Day 5：namespace、using。验收：能解释文件顶部引用。
- Day 6：读 `SysUser.cs` 前 80 行。验收：解释 5 个属性。
- Day 7：复盘笔记。

### 第 2 周：面向对象、泛型、LINQ、异步

- Day 8：继承。验收：解释 `SysUser : EntityBaseTenantOrg`。
- Day 9：接口。验收：解释 `ITenantIdFilter` 作用。
- Day 10：泛型。验收：理解 `List<SysMenu>`。
- Day 11：LINQ。验收：能写简单 Where 查询。
- Day 12：async/await。验收：能解释异步查询。
- Day 13：Attribute。验收：解释 `[SugarColumn]`。
- Day 14：复盘。

### 第 3 周：ASP.NET Core Web API

- Day 15：HTTP、JSON、REST。验收：用浏览器理解请求响应。
- Day 16：中间件。验收：画出 `Startup.Configure` 管道。
- Day 17：DI。验收：理解构造函数注入仓储。
- Day 18：认证授权。验收：解释 401/403。
- Day 19：统一返回。验收：知道前端为什么取 `res.data.result`。
- Day 20：OpenAPI。验收：能打开接口文档。
- Day 21：复盘。

### 第 4 周：数据库、SqlSugar、CRUD

- Day 22：实体映射。验收：写 `Book` 实体。
- Day 23：分页查询。验收：写 `BookInput`。
- Day 24：新增接口。验收：OpenAPI 调通。
- Day 25：编辑接口。验收：不存在时报业务错误。
- Day 26：删除接口。验收：确认软删除策略。
- Day 27：表结构和种子。验收：理解初始化配置。
- Day 28：复盘。

### 第 5 周：登录、权限、缓存、日志

- Day 29：JWT。验收：能看懂 Authorization 头。
- Day 30：菜单权限。验收：配置一个菜单。
- Day 31：按钮权限。验收：配置一个按钮码。
- Day 32：数据权限。验收：解释 DataScope。
- Day 33：缓存。验收：解释 Redis 配置。
- Day 34：日志。验收：定位一次 500。
- Day 35：复盘。

### 第 6 周：完成一个 Admin.NET 业务模块

- Day 36：设计图书管理字段和权限。
- Day 37：写实体和输入输出。
- Day 38：写 Service 分页和新增。
- Day 39：写编辑和删除。
- Day 40：OpenAPI 自测。
- Day 41：生成前端 API 并联调。
- Day 42：完整复盘，记录待确认点。

## 下一步建议

1. 先读 `Admin.NET.Web.Entry\Program.cs` 和 `Admin.NET.Web.Core\Startup.cs`，理解启动和中间件。
2. 再读 `Admin.NET.Core\Entity\EntityBase.cs`，理解实体基类。
3. 然后读 `SysUser.cs`、`SysMenu.cs`、`SysRole.cs`，理解权限核心模型。
4. 接着打开前端用户管理页面和后端 `SysUserService.cs` 对照看一次完整 CRUD。
5. 最后按第 8 章做“图书管理”最小模块，先跑通一条主线，再补权限、字典、导入导出等能力。
