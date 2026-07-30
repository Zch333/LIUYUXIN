# 心忆轻训 P0 设计：编译恢复 + 实体一人一文件 + Client DI 瘦身（方案 3A）

| 项 | 内容 |
|----|------|
| 状态 | 已批准（对话确认：第 1–5 节全部批准） |
| 日期 | 2026-07-09 |
| 范围代号 | P0 / 方案 **3A** |
| 依据 | `code-review-report-2026-07-09.md`、代码事实、`AGENTS.md` / `BLUE.MD` |
| 后续 | 批准本 spec 文件后 → `writing-plans` 产出实现计划 → 再编码 |

---

## 1. 背景与问题

### 1.1 原始问题

半完成的 DDD 实体/DTO 拆分导致后端 **不可编译**（验证时点约 25 errors：`CS0101` 重复类型、`CS0579` 特性重复、`CS0263` 基类冲突、`CS0246` 类型缺失）。  
同时用户要求 **每个实体类独占一个代码文件**，并在工程上缓解 `ClientAppService` 霰弹式注入，使系统具备可构建、可继续运营硬化的基线。

### 1.2 非本轮问题（显式排除）

- 前端 `any` / 统一错误层 / SignalR 基建（审阅 H1–H7）
- 全业务闭环联调（P1+）
- 命名空间按 Context 迁移（方案 3B）
- 限界上下文端口化与完整服务模块化（方案 3C）
- Docker / 部署路径 / 依赖升级

### 1.3 方案选型

| 方案 | 结论 |
|------|------|
| 仅消编译错误 | 否决：不满足一人一文件 |
| 编译 + 一人一文件（方案 2） | 底座必做 |
| **3A：方案 2 + Client 协作服务 DI 瘦身，namespace 不变** | **本轮采用** |
| 3B/3C | 后续专项 |

---

## 2. 目标 / 非目标 / 成功标准

### 2.1 目标

1. `Admin.NET.Application`（及依赖它的入口项目）在 **`net10.0` 下 0 error**。
2. XinYi 下 **每个 SqlSugar 业务实体类独占一个 `.cs` 文件**；删除所有 `*Entities.cs` 与 `CrossCuttingEntities.cs` 聚合壳。
3. 补齐缺失类型：`XyTodayOutput`、`XyStartSessionOutput`、`XyBadge`、`XyUserBadge`。
4. 缓解 `ClientAppService` 霰弹式注入：保留唯一动态 API 门面，业务下沉到 `ITransient` 协作服务；**对外路由 / 类名 / 权限特性不变**。

### 2.2 非目标

- 不改命名空间：一律保持 `namespace Admin.NET.Application;`。
- 不改前端；不改 API 前缀 `api/xinyi/client`。
- 不改 Domain 业务公式与状态机语义。
- 不为对齐而扩大表语义；字段以 **活跃 AppService / 种子 / Job** 为准（Consumer-Driven）。
- 不重构 `ResearchAppService` / `SchoolAppService` 的 DI（除非编译被迫触及）。
- 不修改 `#if false` 的 `*.legacy.cs`（只读参考）。

### 2.3 成功标准（DoD）

| ID | 标准 | 验证方式 |
|----|------|----------|
| D1 | SDK = 10.0.301 | `dotnet --version` |
| D2 | Application `net10.0` 构建 0 error | `dotnet build ... -f net10.0` |
| D3 | XinYi 下无 `*Entities.cs`、无 `CrossCuttingEntities.cs` | 路径检索 |
| D4 | 每个实体源文件内恰好 1 个 `public class Xy*` 实体定义 | 检索 / 审阅 |
| D5 | `ClientAppService` 仍为唯一学生端动态 API：`[Route("api/xinyi/client")]` + `[XyAuthorize(XyRole.Student)]` | 代码审阅 |
| D6 | 门面构造函数不再直接注入 20+ 仓储；改为少量协作服务 | 代码审阅 |
| D7 | 公开 HTTP 方法名与签名不变 | 对照搬迁前后方法列表 |

---

## 3. 架构决策

### 3.1 命名空间

**保持扁平** `Admin.NET.Application`。  
理由：Furion 动态 API 与历史实体发现均按程序集 + 现有 ns 工作；P0 不引入 3B 扫描与全局 using 风险。

### 3.2 实体合并：Consumer-Driven

字段优先级：

```
活跃 Contexts/* 服务赋值/查询
  > SeedData
  > Job（如 XyExportJobWorker）
  > 文件内更完整定义
  > legacy（#if false）仅参考
```

同名双定义 → 合成一份；基类冲突以活跃代码能编译、能赋值为准。

### 3.3 FUNAR 边界

- Domain 纯函数：无 DB / HTTP / Cache / IO。
- 副作用仅在协作服务 / AppService（命令式外壳）。
- 禁止向 UI 暴露原始 Entity（既有约束，本轮不扩大 DTO 泄漏）。

### 3.4 Client 门面 + 协作服务

```
[HTTP] ClientAppService (IDynamicApiController, partial)
          │ 薄委托
          ▼
   Client*Service (ITransient, 非动态 API)
          │
          ├── ClientGateService（跨能力守卫）
          └── SqlSugarRepository / UserManager / Cache / Message
```

协作服务 **不** 实现 `IDynamicApiController`，避免 Furion 生成新路由。

---

## 4. 实体一人一文件与冲突合并

### 4.1 冲突实体：合并后形状

| 实体 | 基类 | 必留字段（活跃用法） | 处理 |
|------|------|----------------------|------|
| **XyAuditEvent** | `EntityBaseId` | `UserId?`, `ProjectId?`, `ParticipantId?`, `Action`, `Summary`, `PayloadJson?`, `EventTime` | 合并并集；删除文件内重复类 |
| **XyDataLock** | `EntityBaseTenantOrgDel` | `ProjectId`, `LockVersion`, `HashSha256`, `LockReason`, `IsLocked` + 保留 `SugarIndex` | 保留含索引的定义；删重复 |
| **XyNotification** | `EntityBaseTenantOrgDel` | **`UserId`**, `Title`, `Content`, **`IsRead`** | 以用户消息模型为准；本轮不采用 `TargetRoleCode` 广播模型（活跃代码未用） |
| **XyPointLedger** | `EntityBaseTenantOrgDel` | `ParticipantId`, `Points`, `SourceType`, **`SourceId`** | 与 Session 入账 / Job 导出一致；不以无 `SourceId` 的定义为准 |
| **XyPointRule** | `EntityBaseTenantOrgDel` | `Code`, `Name`, **`Points`**, `DailyLimit`, `IsEnabled` | 抽出时用 `Points`；**禁止**聚合文件中的 `BasePoints` 命名 |
| **XyDataRequest** / **XyExportJob** | 以现有单文件 + 活跃服务为准 | 删除 `ComplianceEntities` 中的重复类定义 | |
| **XyExportDownloadLog** | `EntityBaseId` | `ExportJobId`, `DownloadUserId`, `DownloadTime`, `IpAddress` | 从聚合文件抽出为独立文件 |

### 4.2 新建实体（当前缺失）

路径：`Contexts/Operation/Entities/`

- **XyBadge** : `EntityBaseTenantOrgDel` — `Name`, `RuleJson?`, `IsEnabled`  
  （与 `OperationAppService` + legacy 形状对齐；表名 `xy_badge`）
- **XyUserBadge** : `EntityBaseTenantOrgDel` — `ParticipantId`, `BadgeId`, `EarnedTime`  
  （表名 `xy_user_badge`）

### 4.3 聚合文件拆除清单

| 聚合文件 | 抽出 | 处置 |
|----------|------|------|
| `Compliance/Entities/ComplianceEntities.cs` | `XyExportDownloadLog.cs`；删除与已有文件重复的类型 | 删除聚合文件 |
| `Operation/Entities/OperationEntities.cs` | `XyPointRule.cs` | 删除 |
| `SchoolManagement/Entities/SchoolEntities.cs` | `XySchool.cs` | 删除 |
| `ParticipantManagement/Entities/ParticipantEntities.cs` | `XyProject.cs` | 删除 |
| `Training/Entities/TrainingEntities.cs` | `XyTrainingTask.cs` | 删除 |
| `RiskManagement/Entities/RiskEntities.cs` | `XyRiskRule.cs` | 删除 |
| `ScaleAssessment/Entities/ScaleEntities.cs` | `XyScale.cs` | 删除 |
| `Shared/CrossCuttingEntities.cs` | `XyConsentTemplate.cs`, `XyConsentRecord.cs`, `XyGuardianConsent.cs`, `XyReport.cs`（建议 `Shared/Entities/` 或 `Shared/` 下单文件） | 删除 |

已单文件且无双定义的实体：不改业务逻辑，仅确认无重复类定义。

### 4.4 空壳 DTO 补齐

风格：与现有 `XyTrainingTaskOutput` 一致 → `public class` + `{ get; set; }`，`namespace Admin.NET.Application`。  
本轮 **不强制** 全面改为 `sealed record`。

#### XyTodayOutput（对齐 `ClientAppService.Account.Today`）

- `ConsentStatus`, `DeviceChecked`, `HasT0ScaleTodo`, `TodayTrainingFinished`
- `CurrentStage`, `GatingStep`, `TrainingTask` (`XyTrainingTaskOutput?`)
- `GentleReminder`, `HrvRecorded`
- 可选：`TodayDate`（默认 `DateTime.Today`，兼容旧契约）

#### XyStartSessionOutput（对齐 `ClientAppService.Session.StartSession`）

- `SessionId`, `ParticipantId`, `TaskId`, `TaskType`, `TaskName`
- `ParamsJson`, `DifficultyRuleJson`, `RecommendedDifficultyJson`
- `SessionToken`, `StartTime`

---

## 5. ClientAppService 依赖瘦身

### 5.1 约束

- 保留 `partial class ClientAppService` 作为唯一 `IDynamicApiController`。
- 保留 `[ApiDescriptionSettings]`, `[Route("api/xinyi/client")]`, `[Authorize]`, `[XyAuthorize(XyRole.Student)]`。
- 不改公开 HTTP 方法名与签名。
- 协作服务：`ITransient`，非动态 API。

### 5.2 目标文件结构

```
Contexts/Training/Services/
  ClientAppService.cs                 # 门面：特性 + 构造 + 薄委托入口
  ClientAppService.Account.cs
  ClientAppService.Session.cs
  ClientAppService.Consent.cs
  ClientAppService.Device.cs
  ClientAppService.Scale.cs
  Internal/                           # 或同目录；无 Route
    ClientGateService.cs
    ClientAccountService.cs
    ClientSessionService.cs
    ClientConsentService.cs
    ClientDeviceService.cs
    ClientScaleService.cs
```

### 5.3 职责切分

| 协作服务 | 迁入内容 | 依赖原则 |
|----------|----------|----------|
| **ClientGateService** | `GetCurrentParticipant`, `RequireSignedParticipant`, `RequireTrainingGating`, `EnsureProjectWritable` | Participant, Session, Audit, ScaleResponse, DataLock, UserManager |
| **ClientAccountService** | Today/TodayPlan、成长、排行、通知列表/已读 | Gate + 账户相关仓储 |
| **ClientSessionService** | Start/Upload/Finish、难度推荐、星尘入账、风险旁路通知 | Gate + Session/Trial/Point/Risk/Notification/Cache/ControlContent 等 |
| **ClientConsentService** | 同意书拉取/签署 | Gate + Consent* + Participant |
| **ClientDeviceService** | 设备检测审计写入 | Gate + Audit |
| **ClientScaleService** | 量表待办/详情/提交 + 风险触发 | Gate + Scale* + Risk* + Participant + Audit |

### 5.4 依赖方向（防循环）

```
ClientAppService (门面)
  → ClientAccountService / ClientSessionService / ClientConsentService
      / ClientDeviceService / ClientScaleService
        → ClientGateService
          → 仓储 / UserManager
```

- 协作服务之间：**只允许依赖 Gate**。
- Session **不**依赖 Account；Scale **不**依赖 Session。

### 5.5 门面形态（行为等价）

```csharp
[HttpPost("session/start")]
public Task<XyStartSessionOutput> StartSession(XyStartSessionInput input)
    => _sessionService.StartSession(input);
```

门面构造函数目标形态：约 6 个协作服务（+ 若门面仍需的极少共享依赖），不再 20+ 仓储。

### 5.6 副作用与 Domain

- `XyStardustPolicy` / `XyConsentGating` / `XyTrialIntegrity` / `XyFeedbackGenerator` 等仍在协作服务内调用。
- DB / Cache / Message 仅在协作服务。
- 搬迁策略：**整块移动方法体，不重写算法**。

---

## 6. 实施顺序

1. 实体冲突合并 + 删除聚合内重复类型 → 消 CS0101 / CS0579 / CS0263  
2. 补 `XyBadge` / `XyUserBadge` + DTO 空壳 → 消 CS0246  
3. 其余聚合文件全拆一人一文件 → build  
4. 抽取 `ClientGateService` → build  
5. 按 **Consent → Device → Scale → Account → Session** 迁协作服务 + 门面委托 → 每步 build  
6. `Admin.NET.Application`（必要时 Web.Entry）全量 `net10.0` build 作最终门禁  

工具链：`C:\Program Files\dotnet\dotnet.exe`，框架 `-f net10.0`。

---

## 7. 错误处理与回归

| 类别 | 策略 |
|------|------|
| 业务异常 | 保持既有 `Oops.Oh` Fail Fast；不吞异常 |
| 编译 | 每步 build；禁止无证据宣称成功 |
| API 回归 | 公开方法签名清单对照；路由特性不改 |
| 行为回归 | Session/Scale 逻辑整文件迁移，禁止「顺手优化」算法 |

---

## 8. 测试与未覆盖声明

| 项 | P0 |
|----|-----|
| `dotnet build -f net10.0` | **必须** |
| Domain 单元测试补齐 | 不做 |
| 前端联调 / E2E | 不做 |
| 真实 DB 写入 / 启动联调 | 不做（交付时声明未覆盖） |
| 契约 | 静态：路由 + 方法签名不变 |

---

## 9. 规范对齐

| 主题 | 说明 |
|------|------|
| BLUE.MD | 本轮以工程修复与结构落地为主；**不改**业务状态机/积分不变量/锁库规则条文。若实现中发现实体字段与 BLUE 表结构冲突，**先回写规范再改代码**（SDD）。 |
| AGENTS.md | 遵守 net10.0、Domain 无副作用、不改 legacy 冻结文件、DoD 要有构建证据。 |
| 一人一文件 | 用户硬约束；本 spec D3/D4 强制验收。 |

---

## 10. 风险登记

| 风险 | 等级 | 缓解 |
|------|------|------|
| 字段合并与真实库列不一致 | 中 | Consumer-Driven；不引入活跃代码未用的列；若生产库已有列差异，单列声明并 Ask First 迁移 |
| DI 搬迁漏依赖 | 中 | 分步迁移 + 每步 build |
| 协作服务循环依赖 | 中 | 仅允许依赖 Gate |
| 范围蔓延到 3B/3C | 高 | 本 spec 明确非目标；拒绝顺手改 ns |

---

## 11. 自检记录（Spec Self-Review）

| 检查项 | 结果 |
|--------|------|
| 无 TBD/TODO 占位 | 通过 |
| 与「namespace 不变」一致 | 通过（全文 3A） |
| 范围可单次实现计划覆盖 | 通过（P0 单计划；3B/3C 另立） |
| 实体字段歧义 | 已用活跃代码钉死（如 `Points` vs `BasePoints`、`SourceId`、`UserId`+`IsRead`） |
| DTO 形状 | 以 ClientAppService 赋值为准，非审阅报告臆造字段 |

---

## 12. 批准记录

| 项 | 内容 |
|----|------|
| 对话批准 | 用户选择：方案 3A；并回复「第 1–5 节全部批准」 |
| Spec 文件批准 | **待用户审阅本文件后确认** |
| 下一步 | 用户确认 spec 无修改 → 调用 writing-plans 编写实现计划 → 再编码 |
