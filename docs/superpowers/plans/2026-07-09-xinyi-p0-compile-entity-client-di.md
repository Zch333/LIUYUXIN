# 心忆轻训 P0：编译恢复 + 实体一人一文件 + Client DI 瘦身 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 使 `Admin.NET.Application` 在 `net10.0` 下 0 error；XinYi 每个业务实体独占一个 `.cs` 文件；`ClientAppService` 改为门面 + 协作服务，对外路由与方法签名不变。

**Architecture:** Consumer-Driven 合并冲突实体字段；删除 `*Entities.cs` / `CrossCuttingEntities.cs` 聚合壳；命名空间一律保持 `Admin.NET.Application`。`ClientAppService` 保留唯一 `IDynamicApiController`，业务迁入 `ClientGateService` 与 `Client*Service`（`ITransient`，非动态 API）。

**Tech Stack:** .NET SDK 10.0.301、C# / Furion 动态 API、SqlSugar、PowerShell 7。

**Spec:** `docs/superpowers/specs/2026-07-09-xinyi-p0-compile-entity-client-di-design.md`

**基路径:** `Admin.NET-v2/Admin.NET/Admin.NET.Application/XinYi/`

**构建命令（每步验证复用）:**

```powershell
cd C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2
& 'C:\Program Files\dotnet\dotnet.exe' --version
# 期望: 10.0.301

& 'C:\Program Files\dotnet\dotnet.exe' build Admin.NET\Admin.NET.Application\Admin.NET.Application.csproj -f net10.0 --no-restore 2>&1
# 若 restore 缺失则去掉 --no-restore
# 任务阶段性期望: error 数量单调下降；最终期望: 0 Error(s)
```

**说明:** 本计划以 **编译门禁** 为主要验证（spec 明确不做 Domain 单测补齐 / E2E）。TDD 体现在：先固定目标形状与失败编译，再做最小改动至绿。

---

## File map（创建 / 修改 / 删除）

### 删除（聚合壳，任务完成后必须不存在）

- `Contexts/Compliance/Entities/ComplianceEntities.cs`
- `Contexts/Operation/Entities/OperationEntities.cs`
- `Contexts/SchoolManagement/Entities/SchoolEntities.cs`
- `Contexts/ParticipantManagement/Entities/ParticipantEntities.cs`
- `Contexts/Training/Entities/TrainingEntities.cs`
- `Contexts/RiskManagement/Entities/RiskEntities.cs`
- `Contexts/ScaleAssessment/Entities/ScaleEntities.cs`
- `Shared/CrossCuttingEntities.cs`

### 修改（合并双定义 / 补 DTO）

- `Contexts/Compliance/Entities/XyAuditEvent.cs`
- `Contexts/Compliance/Entities/XyDataLock.cs`
- `Contexts/Compliance/Entities/XyNotification.cs`
- `Contexts/Operation/Entities/XyPointLedger.cs`
- `Contexts/Training/Dtos/XyTodayOutput.cs`
- `Contexts/Training/Dtos/XyStartSessionOutput.cs`
- `Contexts/Training/Services/ClientAppService.cs`（及 Account/Session/Consent/Device/Scale partial → 薄委托）

### 创建（一人一文件 + 协作服务）

- `Contexts/Compliance/Entities/XyExportDownloadLog.cs`
- `Contexts/Operation/Entities/XyPointRule.cs`
- `Contexts/Operation/Entities/XyBadge.cs`
- `Contexts/Operation/Entities/XyUserBadge.cs`
- `Contexts/SchoolManagement/Entities/XySchool.cs`
- `Contexts/ParticipantManagement/Entities/XyProject.cs`
- `Contexts/Training/Entities/XyTrainingTask.cs`
- `Contexts/RiskManagement/Entities/XyRiskRule.cs`
- `Contexts/ScaleAssessment/Entities/XyScale.cs`
- `Shared/Entities/XyConsentTemplate.cs`
- `Shared/Entities/XyConsentRecord.cs`
- `Shared/Entities/XyGuardianConsent.cs`
- `Shared/Entities/XyReport.cs`
- `Contexts/Training/Services/Internal/ClientGateService.cs`
- `Contexts/Training/Services/Internal/ClientAccountService.cs`
- `Contexts/Training/Services/Internal/ClientSessionService.cs`
- `Contexts/Training/Services/Internal/ClientConsentService.cs`
- `Contexts/Training/Services/Internal/ClientDeviceService.cs`
- `Contexts/Training/Services/Internal/ClientScaleService.cs`

### 不改

- `Entity/*.legacy.cs`、`Dto/*.legacy.cs`、`Service/*.legacy.cs`（`#if false`）
- 前端、Domain 算法、其它 AppService DI（Research/School）

---

### Task 1: 基线构建快照

**Files:** 无代码改动

- [ ] **Step 1: 记录 SDK 与当前 error 数**

```powershell
cd C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2
& 'C:\Program Files\dotnet\dotnet.exe' --version
& 'C:\Program Files\dotnet\dotnet.exe' build Admin.NET\Admin.NET.Application\Admin.NET.Application.csproj -f net10.0 2>&1 | Select-String -Pattern "error CS|个错误|Error\(s\)"
```

Expected: SDK `10.0.301`；存在多条 `error CS0101` / `CS0246` 等（基线约 25 errors，以本机输出为准）。

- [ ] **Step 2: 提交说明用笔记（可选本地）** — 将 error 列表保存到 agent 笔记，不入库。

- [ ] **Step 3: 无代码则跳过 commit**

---

### Task 2: 合并 `XyAuditEvent` 单一定义

**Files:**
- Modify: `Contexts/Compliance/Entities/XyAuditEvent.cs`

- [ ] **Step 1: 将文件替换为以下唯一类型（删除第二个 class）**

```csharp
using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 审计事件日志。活跃服务写入 UserId / PayloadJson / Action 等字段。
/// </summary>
[SugarTable("xy_audit_event", "心忆轻训审计事件表")]
public class XyAuditEvent : EntityBaseId
{
    public long? UserId { get; set; }
    public long? ProjectId { get; set; }
    public long? ParticipantId { get; set; }

    [SugarColumn(ColumnDescription = "操作", Length = 128)]
    public string Action { get; set; }

    [SugarColumn(ColumnDescription = "摘要", Length = 512)]
    public string Summary { get; set; }

    [SugarColumn(ColumnDescription = "审计载荷JSON", ColumnDataType = "text", IsNullable = true)]
    public string PayloadJson { get; set; }

    public DateTime EventTime { get; set; } = DateTime.Now;
}
```

- [ ] **Step 2: 构建，确认不再出现 `XyAuditEvent` 的 CS0101/CS0579**

```powershell
& 'C:\Program Files\dotnet\dotnet.exe' build Admin.NET\Admin.NET.Application\Admin.NET.Application.csproj -f net10.0 2>&1 | Select-String "XyAuditEvent"
```

Expected: 无 `XyAuditEvent` 相关 error。

- [ ] **Step 3: Commit**

```powershell
cd C:\D\WORK\NewP\LIUYUXIN
git add Admin.NET-v2/Admin.NET/Admin.NET.Application/XinYi/Contexts/Compliance/Entities/XyAuditEvent.cs
git commit -m "fix: 合并 XyAuditEvent 重复定义为单一实体文件"
```

---

### Task 3: 合并 `XyDataLock` 单一定义

**Files:**
- Modify: `Contexts/Compliance/Entities/XyDataLock.cs`

- [ ] **Step 1: 保留含 `SugarIndex` 的一份，删除第二个 class**

最终文件应仅含：

```csharp
using SqlSugar;

namespace Admin.NET.Application;

[SugarTable("xy_data_lock", "心忆轻训数据锁库表")]
[SugarIndex("idx_xy_data_lock_project_version", nameof(ProjectId), OrderByType.Asc, nameof(LockVersion), OrderByType.Asc, true)]
public class XyDataLock : EntityBaseTenantOrgDel
{
    public long ProjectId { get; set; }

    [SugarColumn(ColumnDescription = "锁库版本", Length = 64)]
    public string LockVersion { get; set; }

    [SugarColumn(ColumnDescription = "SHA256摘要", Length = 128)]
    public string HashSha256 { get; set; }

    [SugarColumn(ColumnDescription = "锁库原因", Length = 512)]
    public string LockReason { get; set; }

    public bool IsLocked { get; set; } = true;
}
```

- [ ] **Step 2: 构建，确认无 `XyDataLock` CS0101/CS0229/CS0579**

- [ ] **Step 3: Commit**

```powershell
git add Admin.NET-v2/Admin.NET/Admin.NET.Application/XinYi/Contexts/Compliance/Entities/XyDataLock.cs
git commit -m "fix: 合并 XyDataLock 重复定义并保留复合唯一索引"
```

---

### Task 4: 合并 `XyNotification`（用户消息模型）

**Files:**
- Modify: `Contexts/Compliance/Entities/XyNotification.cs`

- [ ] **Step 1: 仅保留活跃代码使用的形状（UserId + IsRead）**

```csharp
using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 站内消息。Client 端按 UserId 列表/已读；Session 风险通知写入 UserId/Title/Content/IsRead。
/// </summary>
[SugarTable("xy_notification", "心忆轻训通知表")]
public class XyNotification : EntityBaseTenantOrgDel
{
    public long UserId { get; set; }

    [SugarColumn(ColumnDescription = "标题", Length = 256)]
    public string Title { get; set; }

    [SugarColumn(ColumnDescription = "内容", ColumnDataType = "text")]
    public string Content { get; set; }

    public bool IsRead { get; set; }
}
```

- [ ] **Step 2: 构建，确认无 `XyNotification` 重复定义 error；`IsRead`/`UserId` 可被 Account/Session 访问**

- [ ] **Step 3: Commit**

```powershell
git add Admin.NET-v2/Admin.NET/Admin.NET.Application/XinYi/Contexts/Compliance/Entities/XyNotification.cs
git commit -m "fix: 合并 XyNotification 为用户消息模型（UserId/IsRead）"
```

---

### Task 5: 合并 `XyPointLedger`（SourceId + 租户基类）

**Files:**
- Modify: `Contexts/Operation/Entities/XyPointLedger.cs`

- [ ] **Step 1: 写成与 Session/Job 一致的单一形状**

```csharp
using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 积分流水。Session 入账使用 SourceId；Job 导出 Points/SourceType/SourceId。
/// </summary>
[SugarTable("xy_point_ledger", "心忆轻训积分流水表")]
[SugarIndex("idx_xy_point_ledger_participant", nameof(ParticipantId), OrderByType.Asc)]
public class XyPointLedger : EntityBaseTenantOrgDel
{
    public long ParticipantId { get; set; }
    public int Points { get; set; }

    [SugarColumn(ColumnDescription = "来源类型", Length = 64)]
    public string SourceType { get; set; }

    /// <summary>业务源主键（如 SessionId）</summary>
    public long? SourceId { get; set; }
}
```

- [ ] **Step 2: 构建，确认无 `XyPointLedger` CS0101/CS0263；Session 中 `SourceId = session.Id` 可编译**

- [ ] **Step 3: Commit**

```powershell
git add Admin.NET-v2/Admin.NET/Admin.NET.Application/XinYi/Contexts/Operation/Entities/XyPointLedger.cs
git commit -m "fix: 合并 XyPointLedger 为 EntityBaseTenantOrgDel + SourceId"
```

---

### Task 6: 拆出 Compliance 剩余实体并删除 `ComplianceEntities.cs`

**Files:**
- Create: `Contexts/Compliance/Entities/XyExportDownloadLog.cs`
- Modify: 确认 `XyDataRequest.cs` / `XyExportJob.cs` 已是单文件且无与聚合重复（若聚合内仍有同名 class，删除聚合即可）
- Delete: `Contexts/Compliance/Entities/ComplianceEntities.cs`

- [ ] **Step 1: 创建 `XyExportDownloadLog.cs`**

```csharp
using SqlSugar;

namespace Admin.NET.Application;

[SugarTable("xy_export_download_log", "心忆轻训导出下载日志表")]
public class XyExportDownloadLog : EntityBaseId
{
    public long ExportJobId { get; set; }
    public long DownloadUserId { get; set; }
    public DateTime DownloadTime { get; set; } = DateTime.Now;

    [SugarColumn(ColumnDescription = "下载IP", Length = 64)]
    public string IpAddress { get; set; }
}
```

- [ ] **Step 2: 删除 `ComplianceEntities.cs`**

- [ ] **Step 3: 构建，确认无 `XyExportDownloadLog`/`XyDataRequest`/`XyExportJob` 重复定义**

- [ ] **Step 4: Commit**

```powershell
git add Admin.NET-v2/Admin.NET/Admin.NET.Application/XinYi/Contexts/Compliance/Entities/
git commit -m "refactor: Compliance 实体一人一文件并移除 ComplianceEntities 聚合"
```

---

### Task 7: 拆出 `XyPointRule` + 新建 Badge 实体；删除 `OperationEntities.cs`

**Files:**
- Create: `Contexts/Operation/Entities/XyPointRule.cs`
- Create: `Contexts/Operation/Entities/XyBadge.cs`
- Create: `Contexts/Operation/Entities/XyUserBadge.cs`
- Delete: `Contexts/Operation/Entities/OperationEntities.cs`

- [ ] **Step 1: 创建 `XyPointRule.cs`（属性名必须是 `Points`，不是 `BasePoints`）**

```csharp
using SqlSugar;

namespace Admin.NET.Application;

[SugarTable("xy_point_rule", "心忆轻训积分规则表")]
public class XyPointRule : EntityBaseTenantOrgDel
{
    [SugarColumn(ColumnDescription = "规则编码", Length = 64)]
    public string Code { get; set; }

    [SugarColumn(ColumnDescription = "规则名称", Length = 128)]
    public string Name { get; set; }

    public int Points { get; set; }
    public int DailyLimit { get; set; }
    public bool IsEnabled { get; set; } = true;
}
```

- [ ] **Step 2: 创建 `XyBadge.cs` / `XyUserBadge.cs`**

```csharp
// XyBadge.cs
using SqlSugar;

namespace Admin.NET.Application;

[SugarTable("xy_badge", "心忆轻训勋章表")]
public class XyBadge : EntityBaseTenantOrgDel
{
    [SugarColumn(ColumnDescription = "勋章名称", Length = 128)]
    public string Name { get; set; }

    [SugarColumn(ColumnDescription = "条件JSON", ColumnDataType = "text", IsNullable = true)]
    public string RuleJson { get; set; }

    public bool IsEnabled { get; set; } = true;
}
```

```csharp
// XyUserBadge.cs
using SqlSugar;

namespace Admin.NET.Application;

[SugarTable("xy_user_badge", "心忆轻训用户勋章表")]
public class XyUserBadge : EntityBaseTenantOrgDel
{
    public long ParticipantId { get; set; }
    public long BadgeId { get; set; }
    public DateTime EarnedTime { get; set; } = DateTime.Now;
}
```

- [ ] **Step 3: 删除 `OperationEntities.cs`**

- [ ] **Step 4: 构建，确认 `OperationAppService` 中 `XyBadge`/`XyUserBadge`/`XyPointRule.Points` 无 CS0246**

- [ ] **Step 5: Commit**

```powershell
git add Admin.NET-v2/Admin.NET/Admin.NET.Application/XinYi/Contexts/Operation/Entities/
git commit -m "fix: 补齐积分规则与徽章实体并移除 OperationEntities 聚合"
```

---

### Task 8: 补齐 Training 空壳 DTO

**Files:**
- Modify: `Contexts/Training/Dtos/XyTodayOutput.cs`
- Modify: `Contexts/Training/Dtos/XyStartSessionOutput.cs`

- [ ] **Step 1: 写入 `XyTodayOutput`（对齐 Account.Today 赋值）**

```csharp
namespace Admin.NET.Application;

public class XyTodayOutput
{
    public DateTime TodayDate { get; set; } = DateTime.Today;
    public XyConsentStatusEnum ConsentStatus { get; set; }
    public bool DeviceChecked { get; set; }
    public bool HasT0ScaleTodo { get; set; }
    public bool TodayTrainingFinished { get; set; }
    public string CurrentStage { get; set; }
    public string GatingStep { get; set; }
    public XyTrainingTaskOutput TrainingTask { get; set; }
    public string GentleReminder { get; set; }
    public bool HrvRecorded { get; set; }
}
```

- [ ] **Step 2: 写入 `XyStartSessionOutput`（对齐 Session.StartSession 赋值）**

```csharp
namespace Admin.NET.Application;

public class XyStartSessionOutput
{
    public long SessionId { get; set; }
    public long ParticipantId { get; set; }
    public long TaskId { get; set; }
    public XyTaskTypeEnum TaskType { get; set; }
    public string TaskName { get; set; }
    public string ParamsJson { get; set; }
    public string DifficultyRuleJson { get; set; }
    public string RecommendedDifficultyJson { get; set; }
    public string SessionToken { get; set; }
    public DateTime StartTime { get; set; }
}
```

- [ ] **Step 3: 构建，确认无 `XyTodayOutput`/`XyStartSessionOutput` CS0246**

- [ ] **Step 4: Commit**

```powershell
git add Admin.NET-v2/Admin.NET/Admin.NET.Application/XinYi/Contexts/Training/Dtos/XyTodayOutput.cs `
  Admin.NET-v2/Admin.NET/Admin.NET.Application/XinYi/Contexts/Training/Dtos/XyStartSessionOutput.cs
git commit -m "fix: 补齐 XyTodayOutput 与 XyStartSessionOutput 空壳 DTO"
```

---

### Task 9: 拆剩余 Context 聚合实体（School / Participant / Training / Risk / Scale）

**Files:**
- Create: `XySchool.cs`, `XyProject.cs`, `XyTrainingTask.cs`, `XyRiskRule.cs`, `XyScale.cs`（各自 Context 的 `Entities/` 下）
- Delete: 对应 5 个 `*Entities.cs`

- [ ] **Step 1: 将各聚合文件中的 class 原样剪切到同名独立文件**  
  - 源 → 目标：  
    - `SchoolEntities.cs` → `SchoolManagement/Entities/XySchool.cs`  
    - `ParticipantEntities.cs` → `ParticipantManagement/Entities/XyProject.cs`  
    - `TrainingEntities.cs` → `Training/Entities/XyTrainingTask.cs`  
    - `RiskEntities.cs` → `RiskManagement/Entities/XyRiskRule.cs`  
    - `ScaleEntities.cs` → `ScaleAssessment/Entities/XyScale.cs`  
  - 每个新文件顶部保留：`using` + `namespace Admin.NET.Application;` + 原 class 全文（不要改字段）。

- [ ] **Step 2: 删除 5 个聚合文件**

- [ ] **Step 3: 构建，确认无重复类型；error 应仅剩（若有）与 Client DI 无关的问题**

- [ ] **Step 4: Commit**

```powershell
git add Admin.NET-v2/Admin.NET/Admin.NET.Application/XinYi/Contexts/
git commit -m "refactor: 拆分 School/Project/Task/RiskRule/Scale 为独立实体文件"
```

---

### Task 10: 拆 `CrossCuttingEntities` 为 Shared/Entities

**Files:**
- Create: `Shared/Entities/XyConsentTemplate.cs`
- Create: `Shared/Entities/XyConsentRecord.cs`
- Create: `Shared/Entities/XyGuardianConsent.cs`
- Create: `Shared/Entities/XyReport.cs`
- Delete: `Shared/CrossCuttingEntities.cs`

- [ ] **Step 1: 按 `CrossCuttingEntities.cs` 现有内容原样拆成 4 个文件**（namespace 仍为 `Admin.NET.Application`；`using System.ComponentModel.DataAnnotations;` + `using SqlSugar;`）

- [ ] **Step 2: 删除 `CrossCuttingEntities.cs`**

- [ ] **Step 3: 构建**

Expected: 实体相关 CS0101/CS0246 清零。若 Application **已 0 error**，记录并进入 Task 11；若仍有 error，先修复再进 DI。

- [ ] **Step 4: 一人一文件验收检索**

```powershell
# 不应再存在聚合壳
Get-ChildItem -Recurse "C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Admin.NET\Admin.NET.Application\XinYi" -Filter "*Entities.cs"
# 期望: 无输出（或仅 legacy 路径以外无匹配）

# 任一实体文件不得出现两个 public class
Get-ChildItem -Recurse "...\XinYi\Contexts","...\XinYi\Shared\Entities" -Filter "Xy*.cs" |
  ForEach-Object {
    $n = (Select-String -Path $_.FullName -Pattern 'public class Xy\w+' ).Count
    if ($n -ne 1) { "FAIL $($_.FullName) count=$n" }
  }
# 期望: 无 FAIL 行
```

- [ ] **Step 5: Commit**

```powershell
git add Admin.NET-v2/Admin.NET/Admin.NET.Application/XinYi/Shared/
git commit -m "refactor: CrossCutting 实体拆入 Shared/Entities 并删除聚合文件"
```

**检查点 A — 编译绿（实体阶段）:**  
`dotnet build ... -f net10.0` → **0 Error(s)**。若未绿，禁止开始 Task 11。

---

### Task 11: 抽取 `ClientGateService`

**Files:**
- Create: `Contexts/Training/Services/Internal/ClientGateService.cs`
- Modify: `Contexts/Training/Services/ClientAppService.cs`（及所有调用守卫的 partial）

- [ ] **Step 1: 创建目录 `Services/Internal/`**

- [ ] **Step 2: 实现 `ClientGateService`（从 `ClientAppService.cs` 搬迁四方法，改为 public）**

```csharp
using Furion.FriendlyException;
using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 学生端跨能力守卫。无 HTTP 路由；由 Client*Service 注入。
/// </summary>
public sealed class ClientGateService : ITransient
{
    private readonly UserManager _userManager;
    private readonly SqlSugarRepository<XyParticipant> _participantRep;
    private readonly SqlSugarRepository<XyTrainingSession> _sessionRep;
    private readonly SqlSugarRepository<XyAuditEvent> _auditRep;
    private readonly SqlSugarRepository<XyScaleResponse> _scaleResponseRep;
    private readonly SqlSugarRepository<XyDataLock> _dataLockRep;

    public ClientGateService(
        UserManager userManager,
        SqlSugarRepository<XyParticipant> participantRep,
        SqlSugarRepository<XyTrainingSession> sessionRep,
        SqlSugarRepository<XyAuditEvent> auditRep,
        SqlSugarRepository<XyScaleResponse> scaleResponseRep,
        SqlSugarRepository<XyDataLock> dataLockRep)
    {
        _userManager = userManager;
        _participantRep = participantRep;
        _sessionRep = sessionRep;
        _auditRep = auditRep;
        _scaleResponseRep = scaleResponseRep;
        _dataLockRep = dataLockRep;
    }

    public async Task EnsureProjectWritable(long projectId)
    {
        var hasActiveLock = await _dataLockRep.IsAnyAsync(u => u.ProjectId == projectId && u.IsLocked);
        var decision = XyDataLockGuard.DecideWriteAccess(
            hasActiveLock,
            "学生端训练 Session / Trial / 测评原始数据不可修改",
            "项目已锁库，原始训练和测评数据不可修改");

        if (!decision.IsWriteForbidden) return;

        await _auditRep.InsertAsync(new XyAuditEvent
        {
            UserId = _userManager.UserId,
            ProjectId = projectId,
            Action = decision.AuditAction,
            Summary = decision.AuditSummary,
            EventTime = DateTime.Now
        });

        throw Oops.Oh(decision.ErrorMessage);
    }

    public async Task RequireTrainingGating(XyParticipant participant, long? taskId = null)
    {
        var today = DateTime.Today;
        var deviceChecked = await _auditRep.IsAnyAsync(u =>
            u.UserId == _userManager.UserId && u.Action == "DeviceCheck" && u.EventTime >= today);
        var hasT0ScaleTodo = !await _scaleResponseRep.IsAnyAsync(u =>
            u.ParticipantId == participant.Id && u.TimePoint == XyScaleTimePointEnum.T0);
        var finishedQuery = _sessionRep.AsQueryable()
            .Where(u => u.ParticipantId == participant.Id && u.StartTime >= today && u.Status == XySessionStatusEnum.Finished);
        if (taskId.HasValue) finishedQuery = finishedQuery.Where(u => u.TaskId == taskId.Value);
        var finished = await finishedQuery.CountAsync() > 0;

        var gatingStep = XyConsentGating.ResolveGatingStep(
            participant.Status,
            participant.ConsentStatus,
            participant.GuardianConsentStatus,
            participant.IsMinor,
            participant.RiskLevel,
            deviceChecked,
            hasT0ScaleTodo,
            finished);

        if (gatingStep == "training") return;

        var message = gatingStep switch
        {
            "risk_rest" => "当前风险等级建议暂停训练，请先休息或联系学校心理中心",
            "device_check" => "请先完成设备检测后再开始训练",
            "baseline" => "请先完成 T0 基线测评后再开始训练",
            "completed" => "今日训练已完成，请勿重复开始训练",
            "finished" => "当前项目流程已结束或账号已退出研究",
            "consent" => "请先完成知情同意流程",
            "guardian" => "未成年人请先完成监护人授权",
            _ => "当前状态暂不能开始训练"
        };
        throw Oops.Oh(message);
    }

    public async Task<XyParticipant> RequireSignedParticipant()
    {
        var participant = await GetCurrentParticipant();
        if (participant.Status is XyParticipantStatusEnum.Frozen or XyParticipantStatusEnum.Withdrawn
            or XyParticipantStatusEnum.Lost or XyParticipantStatusEnum.Completed)
            throw Oops.Oh("当前账号已退出、冻结、失访或完成项目，无法继续训练或测评");
        if (participant.ConsentStatus != XyConsentStatusEnum.Signed
            && participant.ConsentStatus != XyConsentStatusEnum.OfflineGuardianConfirmed)
            throw Oops.Oh("请先完成知情同意流程");
        if (participant.IsMinor
            && participant.GuardianConsentStatus != XyConsentStatusEnum.Signed
            && participant.GuardianConsentStatus != XyConsentStatusEnum.OfflineGuardianConfirmed)
            throw Oops.Oh("未成年人请先完成监护人授权");
        return participant;
    }

    public async Task<XyParticipant> GetCurrentParticipant()
    {
        return await _participantRep.AsQueryable().FirstAsync(u => u.UserId == _userManager.UserId)
            ?? throw Oops.Oh("当前账号未关联心忆轻训被试档案，请联系管理员分配账号");
    }
}
```

> 若 `UserManager` 命名空间需 `using Admin.NET.Core;` / `Admin.NET.Core.Service;`，与现有 `ClientAppService.cs` 顶部 using 保持一致。

- [ ] **Step 3: 临时方案（过渡编译绿）**  
  在 `ClientAppService` 构造函数增加 `ClientGateService gate` 字段 `_gate`，将原 private 四方法改为：

```csharp
private Task EnsureProjectWritable(long projectId) => _gate.EnsureProjectWritable(projectId);
private Task RequireTrainingGating(XyParticipant participant, long? taskId = null) => _gate.RequireTrainingGating(participant, taskId);
private Task<XyParticipant> RequireSignedParticipant() => _gate.RequireSignedParticipant();
private Task<XyParticipant> GetCurrentParticipant() => _gate.GetCurrentParticipant();
```

  **暂时保留**全部仓储注入（后续 Task 再删）。

- [ ] **Step 4: 构建 → 0 error**

- [ ] **Step 5: Commit**

```powershell
git add Admin.NET-v2/Admin.NET/Admin.NET.Application/XinYi/Contexts/Training/Services/
git commit -m "refactor: 抽取 ClientGateService 并委托学生端守卫"
```

---

### Task 12: 抽取 `ClientConsentService` + `ClientDeviceService`

**Files:**
- Create: `Internal/ClientConsentService.cs`
- Create: `Internal/ClientDeviceService.cs`
- Modify: `ClientAppService.Consent.cs`, `ClientAppService.Device.cs`, `ClientAppService.cs`

- [ ] **Step 1: 将 `ClientAppService.Consent.cs` 中所有业务方法体迁入 `ClientConsentService`**  
  - 公开方法名与参数保持一致（便于门面委托）。  
  - 原 `GetCurrentParticipant` / `RequireSignedParticipant` 等改为 `_gate.xxx`。  
  - 注入：`ClientGateService` + Consent 相关仓储 + `UserManager`（若需要）。

- [ ] **Step 2: 门面 `ClientAppService.Consent.cs` 仅保留 HTTP 特性 + 一行委托**

```csharp
// 示例形态（方法名以现文件为准）
[HttpGet("...")]
public Task<...> Xxx(...) => _consentService.Xxx(...);
```

- [ ] **Step 3: 对 Device  partial 重复 Step 1–2 → `ClientDeviceService`**

- [ ] **Step 4: 从 `ClientAppService` 构造函数移除已无 partial 直接使用的仓储**（Consent/Device 专用仓储改由协作服务持有）

- [ ] **Step 5: 构建 → 0 error**

- [ ] **Step 6: Commit**

```powershell
git commit -am "refactor: Consent/Device 业务下沉为协作服务，门面仅委托"
```

---

### Task 13: 抽取 `ClientScaleService`

**Files:**
- Create: `Internal/ClientScaleService.cs`
- Modify: `ClientAppService.Scale.cs`, `ClientAppService.cs`

- [ ] **Step 1: 将 `ClientAppService.Scale.cs`（约 320 行）方法体整文件迁入 `ClientScaleService`**  
  - 守卫调用改为 `_gate`。  
  - 依赖：Gate + Scale/Question/Option/Answer/Response + RiskRule/RiskAlert + Participant + Audit + UserManager。

- [ ] **Step 2: Scale partial 改为 HTTP 委托**

- [ ] **Step 3: 清理门面构造函数中仅 Scale 使用的仓储**

- [ ] **Step 4: 构建 → 0 error**

- [ ] **Step 5: Commit**

```powershell
git commit -am "refactor: Scale 业务下沉为 ClientScaleService"
```

---

### Task 14: 抽取 `ClientAccountService`

**Files:**
- Create: `Internal/ClientAccountService.cs`
- Modify: `ClientAppService.Account.cs`, `ClientAppService.cs`

- [ ] **Step 1: 迁移 Account partial（Today、成长、排行、通知等，约 349 行）到 `ClientAccountService`**

- [ ] **Step 2: 门面委托；清理仓储**

- [ ] **Step 3: 构建 → 0 error**

- [ ] **Step 4: Commit**

```powershell
git commit -am "refactor: Account 业务下沉为 ClientAccountService"
```

---

### Task 15: 抽取 `ClientSessionService`（最大块）

**Files:**
- Create: `Internal/ClientSessionService.cs`
- Modify: `ClientAppService.Session.cs`（约 728 行）, `ClientAppService.cs`

- [ ] **Step 1: 整文件迁移 Session 业务到 `ClientSessionService`**  
  - **禁止重写** 星尘结算、HMAC、难度推荐算法；仅改守卫为 `_gate`、字段归属。  
  - 依赖：Gate + Session/Trial/Quality/Task/Plan*/Point*/Risk*/Notification/Class/ControlContent + Cache + Message + UserManager 等（按原 Session 文件实际引用）。

- [ ] **Step 2: Session partial 仅 HTTP 委托**

- [ ] **Step 3: `ClientAppService.cs` 最终构造函数仅类似：**

```csharp
public ClientAppService(
    ClientGateService gate, // 若门面不再直接调用守卫，可不再注入 gate
    ClientAccountService accountService,
    ClientSessionService sessionService,
    ClientConsentService consentService,
    ClientDeviceService deviceService,
    ClientScaleService scaleService)
{
    _accountService = accountService;
    _sessionService = sessionService;
    _consentService = consentService;
    _deviceService = deviceService;
    _scaleService = scaleService;
}
```

  删除所有 `SqlSugarRepository<>` 字段（门面不再持有仓储）。

- [ ] **Step 4: 构建 → 0 error**

- [ ] **Step 5: 路由与签名验收**

```powershell
# 门面仍应带这些特性
Select-String -Path "...\ClientAppService.cs" -Pattern 'Route\("api/xinyi/client"\)|XyAuthorize|IDynamicApiController'
# 协作服务不得实现 IDynamicApiController
Select-String -Path "...\Services\Internal\*.cs" -Pattern 'IDynamicApiController'
# 期望: Internal 无匹配
```

- [ ] **Step 6: Commit**

```powershell
git commit -am "refactor: Session 下沉为 ClientSessionService；ClientAppService 门面仅委托"
```

---

### Task 16: 最终门禁与 DoD 清单

**Files:** 无新功能

- [ ] **Step 1: 全量构建**

```powershell
cd C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2
& 'C:\Program Files\dotnet\dotnet.exe' --version
& 'C:\Program Files\dotnet\dotnet.exe' build Admin.NET\Admin.NET.Application\Admin.NET.Application.csproj -f net10.0
```

Expected: `已成功生成` / `0 Error(s)`（允许既有 NuGet 漏洞 warning）。

- [ ] **Step 2: 可选 Web.Entry 构建**

```powershell
& 'C:\Program Files\dotnet\dotnet.exe' build Admin.NET\Admin.NET.Web.Entry\Admin.NET.Web.Entry.csproj -f net10.0
```

- [ ] **Step 3: DoD 勾选（写入交付回复）**

| ID | 检查 | 通过? |
|----|------|-------|
| D1 | SDK 10.0.301 | |
| D2 | Application 0 error | |
| D3 | 无 `*Entities.cs` / `CrossCuttingEntities.cs` | |
| D4 | 每实体文件 1 class | |
| D5 | `ClientAppService` 路由/鉴权仍在 | |
| D6 | 门面无 20+ 仓储注入 | |
| D7 | 公开方法签名未改（对照 git diff 方法签名） | |

- [ ] **Step 4: 声明未覆盖**  
  前端联调、真实 DB、E2E、Domain 单测补齐 — **本计划不做**。

- [ ] **Step 5: 若有遗漏文档/计划勾选更新，最终 commit**

```powershell
git add docs/superpowers/plans/2026-07-09-xinyi-p0-compile-entity-client-di.md
git commit -m "docs: 标记 P0 实现计划完成状态（若已勾选）"
```

---

## Spec coverage（自检）

| Spec 要求 | 对应 Task |
|-----------|-----------|
| 合并 XyAuditEvent / DataLock / Notification / PointLedger | 2–5 |
| XyExportDownloadLog + 删 ComplianceEntities | 6 |
| XyPointRule.Points + Badge/UserBadge + 删 OperationEntities | 7 |
| DTO 空壳 | 8 |
| 其余聚合 + CrossCutting 一人一文件 | 9–10 |
| ClientGateService | 11 |
| Consent/Device/Scale/Account/Session 协作服务 + 门面 | 12–15 |
| 构建 DoD / 未覆盖声明 | 1, 16 |
| namespace 不变 | 全文代码块均为 `Admin.NET.Application` |
| 不改 legacy / 前端 / Domain 算法 | 文件 map 与 Task 15 Step 1 |

## Placeholder scan

无 TBD/TODO；大文件迁移以「整文件方法体搬迁 + 守卫改 `_gate`」描述，避免错误粘贴 700 行过期快照。

## 依赖方向（实现时强制）

```
ClientAppService → Client*Service → ClientGateService → Repositories
```

禁止 `ClientSessionService` → `ClientAccountService` 等横向依赖。

---

## 执行交接

Plan 保存路径：`docs/superpowers/plans/2026-07-09-xinyi-p0-compile-entity-client-di.md`

**两种执行方式：**

1. **Subagent-Driven（推荐）** — 每 Task 新开子代理，Task 间人工/编排审阅  
2. **Inline Execution** — 本会话按 `executing-plans` 批量推进并设检查点  

请选择 **1** 或 **2** 后再开始写代码。
