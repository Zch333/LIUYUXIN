# 心忆轻训候选学生账号关联与开户就绪检查实施计划

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 让普通系统用户管理创建的学生账号成为可显式关联的候选账号，并通过事务化领域开户与就绪检查消除 `SysUser`/`XyParticipant` 不完整状态。

**Architecture:** `ParticipantManagement` 负责候选账号查询、领域关联和开户编排；候选资格与层级关系使用 `Domain/` 纯函数判定，数据库、事务和审计留在应用层。前端通过强类型 API、真实下拉选项和独立面板完成关联并展示配置阻塞与正常流程待办。

**Tech Stack:** .NET 10 / C# 14、Furion 4.9.8.98、SqlSugarCore 5.1.4.214、Vue 3.5、TypeScript 6、Element Plus 2、pnpm 11.5.0、xUnit。

## Global Constraints

- 后端构建必须使用 `C:\Program Files\dotnet\dotnet.exe`，SDK 必须为 `10.0.301`，目标框架必须为 `net10.0`。
- 不修改数据库结构、实体字段、种子数据、角色编码、菜单权限、依赖版本、Docker 或 `.legacy.cs` 文件。
- 当前工作区已有大量他人改动，只触达本计划列出的文件，不清理或回滚既有改动。
- `Domain/` 纯函数不得访问数据库、HTTP、Redis、文件或当前用户上下文。
- 项目、学校、班级必须由真实接口返回并使用选择器，不允许管理员手填数据库 ID。
- 未认证保持 `401`，角色不足保持 `403`，领域数据错误 Fail Fast 且对外脱敏。
- 所有查询显式限制当前租户；关联既有账号不得返回或重置密码。
- `BLUE.MD` 已明确账号双层结构，本轮不修改战略规范。

---

### Task 1: 候选账号与开户范围纯函数策略

**Files:**
- Create: `Admin.NET-v2/Admin.NET/Admin.NET.Application/XinYi/Domain/XyStudentAccountProvisionPolicy.cs`
- Create: `Admin.NET-v2/Admin.NET/Admin.NET.Test/XinYi/Domain/XyStudentAccountProvisionPolicyTests.cs`

**Interfaces:**
- Produces: `XyStudentAccountProvisionPolicy.AssessCandidate(XyCandidateAccountSnapshot)`、`AssessScope(XyProvisionScopeSnapshot)`、`XyProvisionDecision`。

- [ ] **Step 1: 写候选资格与层级关系失败测试**

```csharp
[Fact]
public void AssessCandidate_AlreadyLinked_IsRejected()
{
    var decision = XyStudentAccountProvisionPolicy.AssessCandidate(
        new(true, true, true, true, true));
    Assert.False(decision.CanProvision);
    Assert.Contains(decision.Issues, x => x.Code == "ACCOUNT_ALREADY_LINKED");
}

[Fact]
public void AssessScope_ClassOutsideSchool_IsRejected()
{
    var decision = XyStudentAccountProvisionPolicy.AssessScope(
        new(true, true, true, false, true, true));
    Assert.False(decision.CanProvision);
    Assert.Contains(decision.Issues, x => x.Code == "CLASS_SCHOOL_MISMATCH");
}
```

- [ ] **Step 2: 运行测试并确认因类型不存在而失败**

Run: `& 'C:\Program Files\dotnet\dotnet.exe' test .\Admin.NET.Test\Admin.NET.Test.csproj -f net10.0 --filter FullyQualifiedName~XyStudentAccountProvisionPolicyTests`

Expected: FAIL，提示 `XyStudentAccountProvisionPolicy` 不存在。

- [ ] **Step 3: 实现不可变快照与确定性判定**

```csharp
public sealed record XyCandidateAccountSnapshot(
    bool UserExists, bool UserEnabled, bool SameTenant,
    bool HasStudentRole, bool AlreadyLinked);

public sealed record XyProvisionScopeSnapshot(
    bool ProjectExists, bool ProjectAvailable,
    bool SchoolExists, bool ClassExists,
    bool ClassMatchesSchool, bool ProjectMatchesSchool,
    bool ParticipantNoAvailable);

public sealed record XyProvisionIssue(string Code, string Message);
public sealed record XyProvisionDecision(bool CanProvision, IReadOnlyList<XyProvisionIssue> Issues);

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
        XyProvisionIssue[] issues = [.. checks.Where(x => x.Failed).Select(x => x.Issue)];
        return new(issues.Length == 0, issues);
    }
}
```

- [ ] **Step 4: 运行定向测试并确认通过**

Expected: `Passed: 4, Failed: 0` 或更多新增用例全部通过。

---

### Task 2: 后端强类型契约

**Files:**
- Create: `Admin.NET-v2/Admin.NET/Admin.NET.Application/XinYi/Contexts/ParticipantManagement/Dtos/LinkXyStudentAccountInput.cs`
- Create: `Admin.NET-v2/Admin.NET/Admin.NET.Application/XinYi/Contexts/ParticipantManagement/Dtos/XyStudentAccountCandidateOutput.cs`
- Create: `Admin.NET-v2/Admin.NET/Admin.NET.Application/XinYi/Contexts/ParticipantManagement/Dtos/XyAccountOptionOutput.cs`
- Create: `Admin.NET-v2/Admin.NET/Admin.NET.Application/XinYi/Contexts/ParticipantManagement/Dtos/XyAccountFormInitOutput.cs`
- Create: `Admin.NET-v2/Admin.NET/Admin.NET.Application/XinYi/Contexts/ParticipantManagement/Dtos/XyAccountReadinessItemOutput.cs`
- Create: `Admin.NET-v2/Admin.NET/Admin.NET.Application/XinYi/Contexts/ParticipantManagement/Dtos/XyAccountReadinessOutput.cs`
- Create: `Admin.NET-v2/Admin.NET/Admin.NET.Application/XinYi/Contexts/ParticipantManagement/Dtos/XyLinkedAccountOutput.cs`

**Interfaces:**
- Produces: `LinkXyStudentAccountInput` 与前端 `XinyiLinkStudentAccountInput` 一一对应；就绪输出使用 `BlockingItems`/`WorkflowItems`。

- [ ] **Step 1: 创建带 DataAnnotations 的关联输入**

```csharp
public sealed class LinkXyStudentAccountInput
{
    [Required] public long UserId { get; set; }
    [Required] public long ProjectId { get; set; }
    [Required] public long SchoolId { get; set; }
    [Required] public long ClassId { get; set; }
    [MaxLength(64)] public string ParticipantNo { get; set; }
    [Required, MaxLength(32)] public string GradeName { get; set; }
    [Required, MaxLength(16)] public string Gender { get; set; }
    [Required, MaxLength(32)] public string AgeRange { get; set; }
    public bool IsMinor { get; set; }
}
```

- [ ] **Step 2: 创建候选、选项、就绪和组合输出 DTO**

```csharp
public sealed class XyAccountReadinessOutput
{
    public long? ParticipantId { get; set; }
    public bool IsReady { get; set; }
    public List<XyAccountReadinessItemOutput> BlockingItems { get; set; } = [];
    public List<XyAccountReadinessItemOutput> WorkflowItems { get; set; } = [];
}

public sealed class XyLinkedAccountOutput
{
    public XyAccountProvisionOutput Account { get; set; }
    public XyAccountReadinessOutput Readiness { get; set; }
}
```

- [ ] **Step 3: 构建 Application 项目验证契约无编译错误**

Run: `& 'C:\Program Files\dotnet\dotnet.exe' build .\Admin.NET.Application\Admin.NET.Application.csproj -f net10.0 --no-restore`

Expected: `0 Error(s)`。

---

### Task 3: 事务化开户、候选账号查询与就绪检查

**Files:**
- Create: `Admin.NET-v2/Admin.NET/Admin.NET.Application/XinYi/Contexts/ParticipantManagement/Services/Internal/StudentAccountReadinessService.cs`
- Create: `Admin.NET-v2/Admin.NET/Admin.NET.Application/XinYi/Contexts/ParticipantManagement/Services/Internal/StudentAccountProvisioningService.cs`
- Modify: `Admin.NET-v2/Admin.NET/Admin.NET.Application/XinYi/Contexts/ParticipantManagement/Services/ParticipantAppService.cs`

**Interfaces:**
- Produces: `GetFormInit()`、`CandidatePage(XyPageInput)`、`LinkExistingAccount(LinkXyStudentAccountInput)`、`GetReadiness(long?)`。
- Consumes: Task 1 policy与 Task 2 DTO。

- [ ] **Step 1: 实现就绪检查服务**

检查学生角色、已批准项目、启用知情同意、启用且有题目的量表、启用训练任务；传入被试时再检查账号、角色、层级和有效训练计划明细。正常流程待办单独输出，不计入系统阻塞。

```csharp
public async Task<XyAccountReadinessOutput> Check(long? participantId = null)
{
    var output = new XyAccountReadinessOutput { ParticipantId = participantId };
    await AppendSystemChecks(output);
    if (participantId.HasValue) await AppendParticipantChecks(output, participantId.Value);
    output.IsReady = output.BlockingItems.Count == 0;
    return output;
}
```

- [ ] **Step 2: 实现候选分页和表单初始化**

候选分页使用 `SysUser + SysUserRole` 内连接及 `XyParticipant` 不存在子查询，显式限制 `_userManager.TenantId`、启用状态和学生角色，最后 `ToPagedListAsync(input.Page, input.PageSize)`。

- [ ] **Step 3: 实现关联既有账号**

查询候选快照与领域范围，分别调用 Task 1 纯函数；任何 issue 直接抛第一条业务消息。使用 `_participantRep.AsTenant().UseTranAsync` 插入 `XyParticipant` 与 `XyAuditEvent`，成功后调用就绪服务。

- [ ] **Step 4: 让新建账号路径复用相同范围校验并进入事务**

`CreateStudentAccount` 和批量导入每一行调用 `StudentAccountProvisioningService.CreateNewAccount`；每行各自事务，保持现有批量局部失败语义。移除种子角色 ID fallback，学生角色缺失时 Fail Fast，避免把错误角色写进正式库。

- [ ] **Step 5: 在 ParticipantAppService 暴露四个薄端点**

```csharp
[HttpGet("account/form-init")]
public Task<XyAccountFormInitOutput> AccountFormInit() => _provisioning.GetFormInit();

[HttpPost("account/candidate/page")]
public Task<SqlSugarPagedList<XyStudentAccountCandidateOutput>> CandidateAccountPage(XyPageInput input) =>
    _provisioning.CandidatePage(input);

[HttpPost("account/link")]
public Task<XyLinkedAccountOutput> LinkStudentAccount(LinkXyStudentAccountInput input) =>
    _provisioning.LinkExistingAccount(input);

[HttpGet("account/readiness")]
public Task<XyAccountReadinessOutput> AccountReadiness(long? participantId = null) =>
    _readiness.Check(participantId);
```

- [ ] **Step 6: 构建后端并运行策略测试**

Expected: Application `0 Error(s)`；策略测试全部通过。

---

### Task 4: 前端 API 契约

**Files:**
- Modify: `Admin.NET-v2/Web/src/api/xinyi/types.ts`
- Modify: `Admin.NET-v2/Web/src/api/xinyi/modules/admin.ts`
- Modify: `Admin.NET-v2/Web/src/api/xinyi/index.ts`（仅在现有导出未自动覆盖新增类型时修改）

**Interfaces:**
- Produces: `adminApi.accountFormInit`、`candidateAccountPage`、`linkAccount`、`accountReadiness`。

- [ ] **Step 1: 添加 TypeScript 强类型**

```ts
export interface XinyiAccountReadiness {
  participantId?: number | null;
  isReady: boolean;
  blockingItems: XinyiAccountReadinessItem[];
  workflowItems: XinyiAccountReadinessItem[];
}

export interface XinyiLinkedAccountOutput {
  account: XinyiAccountProvisionOutput;
  readiness: XinyiAccountReadiness;
}
```

- [ ] **Step 2: 添加四个 API 方法**

```ts
accountFormInit: () => http.get<XinyiAccountFormInit>('/api/xinyi/admin/account/form-init'),
candidateAccountPage: (data: XinyiPageQuery) =>
  http.post<XinyiPageResult<XinyiStudentAccountCandidate>>('/api/xinyi/admin/account/candidate/page', data),
linkAccount: (data: XinyiLinkStudentAccountInput) =>
  http.post<XinyiLinkedAccountOutput>('/api/xinyi/admin/account/link', data),
accountReadiness: (participantId?: XinyiId) =>
  http.get<XinyiAccountReadiness>('/api/xinyi/admin/account/readiness', participantId ? { participantId } : undefined),
```

- [ ] **Step 3: 执行定向 ESLint/类型检查**

Expected: 新增 API 与类型无 TypeScript/ESLint 错误。

---

### Task 5: 管理端关联与就绪 UI

**Files:**
- Create: `Admin.NET-v2/Web/src/views/xinyi-admin/account/components/CandidateAccountLinkPanel.vue`
- Create: `Admin.NET-v2/Web/src/views/xinyi-admin/account/components/AccountReadinessPanel.vue`
- Create: `Admin.NET-v2/Web/src/composables/xinyi/useAccountProvisioningOptions.ts`
- Modify: `Admin.NET-v2/Web/src/views/xinyi-admin/account/index.vue`

**Interfaces:**
- Candidate panel emits `linked(readiness)`；readiness panel receives `XinyiAccountReadiness`；composable exposes projects/schools/classes and filtered classes。

- [ ] **Step 1: 实现表单选项 composable**

只在页面生命周期中保存精简选项；`load()` 调用单个 form-init 接口，`classesFor(schoolId)` 纯过滤，不缓存业务实体详情。

- [ ] **Step 2: 实现候选账号关联面板**

候选账号物理分页，项目/学校/班级均为选择器；使用 `el-form` rules 强校验，关联成功后刷新候选列表并 emit 就绪结果。

- [ ] **Step 3: 实现就绪检查面板**

将 `blockingItems` 显示为 error/warning，将 `workflowItems` 显示为 info；管理路由存在时提供“去配置”按钮，不自动启用模板或创建计划。

- [ ] **Step 4: 整合账号页并修复既有手填 ID**

单个创建和被试查询的项目字段改为真实项目选择器；新增“关联候选账号”和“开户就绪”标签页。页面移除捕获后重复提示的无意义 `catch`，继续由全局拦截器处理 API 错误。

- [ ] **Step 5: 运行前端构建、类型检查和定向 ESLint**

Run: `C:\D\WORK\environment\nvm\nvm\v24.14.1\pnpm.cmd run build`

Expected: Vite build 成功；相关 Vue/TS 文件无 lint/type error。

---

### Task 6: 计划同步与全链路验证

**Files:**
- Modify: `xinyi_implementation_plan.md`

**Interfaces:**
- Produces: 与真实实现、测试证据一致的正式运营记录。

- [ ] **Step 1: 更新开发计划**

增加 2026-07-10 开户完整性落地纪要；更新保留项 #13/#19/#20 的事实状态，并明确运行库仍需管理员启用知情同意模板、关联 `xuesheng`、配置有效训练计划。

- [ ] **Step 2: 验证 SDK 和后端构建**

Run: `& 'C:\Program Files\dotnet\dotnet.exe' --version`

Expected: `10.0.301`。

Run: `& 'C:\Program Files\dotnet\dotnet.exe' build Admin.NET\Admin.NET.sln -f net10.0 --no-restore`

Expected: `0 Error(s)`。

- [ ] **Step 3: 运行 XinYi 定向测试**

Run: `& 'C:\Program Files\dotnet\dotnet.exe' test .\Admin.NET.Test\Admin.NET.Test.csproj -f net10.0 --no-build --filter FullyQualifiedName~XinYi`

Expected: 所有 XinYi 测试通过；若被仓库既有 Selenium/测试宿主问题阻塞，记录精确错误并改用具体测试类过滤证明本次策略测试。

- [ ] **Step 4: 验证前端**

Run: `C:\D\WORK\environment\nvm\nvm\v24.14.1\pnpm.cmd exec eslint src/api/xinyi src/views/xinyi-admin/account src/composables/xinyi --ext .ts,.vue`

Run: `C:\D\WORK\environment\nvm\nvm\v24.14.1\pnpm.cmd exec vue-tsc --noEmit`

Run: `C:\D\WORK\environment\nvm\nvm\v24.14.1\pnpm.cmd run build`

Expected: 全部通过。

- [ ] **Step 5: 安全与差异检查**

Run: `git -C . diff --check`

确认无密码、连接串、JWT 或个人敏感数据写入新增代码；确认只修改本计划文件，且 `xuesheng` 不被硬编码。

- [ ] **Step 6: 汇报运行库未执行项**

明确声明本轮不直接修改测试数据库。代码上线后需管理员在 UI 中关联 `xuesheng`，启用已审核的知情同意模板，并为被试分配有效训练计划后再进行浏览器端完整业务闭环手测。
