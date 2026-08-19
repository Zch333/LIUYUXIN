# CLAUDE.md — 心忆轻训代码库级执行契约

> 本文件是 Claude Code 专属执行契约，自包含、不依赖外部级联。所有 AI 代理在本仓库工作前必须完整阅读。

> **当前工程状态**：以 [`docs/CURRENT-STATUS.md`](docs/CURRENT-STATUS.md) 为唯一账本；2026-08-19 为 **No-Go**。非安全本地门通过不代表可发布，NuGet/npm High/Critical 与真实运行证据是硬门。

---

## 1. Project Facts（项目事实）

- **项目定位**：心忆轻训——青少年亚临床焦虑工作记忆微训练 PC Web 平台。C 端训练 + B 端教师驾驶舱 + 科研 RCT 中台 + 合规审计四合一，非普通后台系统。
- **后端**：.NET 10（`net10.0`）、Furion `4.9.8.98`、SqlSugarCore `5.1.4.214`。SDK 由根目录与后端子目录 `global.json` 一致强制锁定 `10.0.303`，每次构建前必须 `--version` 校验。csproj 声明 `net10.0`（Application）和 `net8.0;net10.0`（Core），验证用 `net10.0`。
- **前端**：Vue `3.5.35` + Vite `8.0.16` + Element Plus `2.14.1` + TypeScript `6.0.3` + Pinia `3.0.4`。pnpm `11.5.0`、Node `>=22`。路径别名 `/@` → `Web/src/`。
- **业务模块**：`Admin.NET.Application/XinYi/`，DDD 限界上下文拆分为 `Contexts/{SchoolManagement, ParticipantManagement, Training, ScaleAssessment, RiskManagement, Compliance, Operation}` + `Domain/`（纯函数核心，当前 23 个活动 C# 文件）+ `Shared/`（共享内核）。
- **数据库**：DDL 默认 PostgreSQL（`docs/xinyi/sql/xinyi_postgresql_schema.sql`），41 张 `xy_` 前缀业务表。仓库连接串必须为空，`AllowDangerousInitialization=false`，建库/建表/视图/种子/增量更新默认全部关闭；数据库变更只走获批迁移或受控补种窗口。
- **共享测试环境**：PostgreSQL、Redis、Kafka、MinIO 的地址与凭据只允许由环境所有者通过安全配置源提供，不写入仓库或文档；连接、写入、压测和恢复演练均需独立授权。
- **测试项目陷阱**：`Admin.NET.Test` 含 Selenium UI 测试（`BaseTest.cs` 启动 EdgeDriver 访问 `localhost:8888`）和 `Console.ReadLine()` 阻塞，无人值守运行必须 `--filter` 排除。
- **Docker 历史不一致**：**忽略 Docker!**，compose 挂载 `net9.0`、Dockerfile 用 aspnet 6.0、端口 `5050/5005` 冲突，使用前必须复核，禁止擅自修复。
- **安全冻结文件**：重构前旧文件以 `.legacy.cs` + `#if false` 编译级隔离，不参与编译，可查阅不可改。
- **前端训练引擎**：`Web/src/training-engine/`，独立实验运行时（非普通 Vue 页面），Trial 级精度质控（`performance.now` + rAF + 切屏/失焦/长帧标记 + IndexedDB 断点补传）。
- **API 规模**：7 个 AppService、当前活动代码中 144 个 HTTP 方法特性，前缀 `/api/xinyi/`。该数字是静态特性计数，真实唯一 OpenAPI 路由仍以本次生成结果校验；前端 API 模块化为 `Web/src/api/xinyi/modules/*.ts`。
- **权限体系**：12 个角色种子（`XySysRoleSeedData`），AOP 特性 `[XyAuthorize(XyRole.Xxx)]` 拦截，角色域→编码映射集中于 `XyResearchAccessPolicy.GetRoleCodes` 纯函数。
- **SDD 工作流**：`BLUE.MD`（战略规范）→ `docs/plan/`（战术规范）→ `xinyi_implementation_plan.md`（技术计划）→ 代码。规范变更先于代码变更。

**架构约束**：沿着 Admin.NET 已有的 Furion + ASP.NET Core DI + Filter/Middleware/Attribute 体系使用 IoC 与 AOP；IoC 管依赖，AOP 管横切，业务规则必须显式可读。
**代码规范**：遵循 `Microsoft .NET Coding Conventions - C#`，遵循 DRY/KISS/SOLID/YAGNI，分层架构职责分离，遵循 `Domain-Driven Design（DDD）`和 `Functional & Immutable Architecture`。
**范式原则**：DDD + 状态机 + 纯函数核心 + Outbox/Saga + 可观测性 + 架构约束。

---

## 2. Commands（精准验证命令）

> 所有命令在 Windows 11 PowerShell 7 下执行。后端必须用 `C:\Program Files\dotnet\dotnet.exe`，前端必须用本地 pnpm 路径。

### 后端全量构建
```powershell
cd C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2
& 'C:\Program Files\dotnet\dotnet.exe' --version  # 必须 10.0.303
& 'C:\Program Files\dotnet\dotnet.exe' build Admin.NET\Admin.NET.sln -f net10.0
```

### 后端局部构建（仅改动某项目时）
```powershell
# 仅心忆轻训业务层
& 'C:\Program Files\dotnet\dotnet.exe' build Admin.NET\Admin.NET.Application\Admin.NET.Application.csproj -f net10.0
# 仅核心层
& 'C:\Program Files\dotnet\dotnet.exe' build Admin.NET\Admin.NET.Core\Admin.NET.Core.csproj -f net10.0
```

### 后端单元测试（跳过 Selenium UI 阻塞测试）
```powershell
cd C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Admin.NET
& 'C:\Program Files\dotnet\dotnet.exe' test .\Admin.NET.Test\Admin.NET.Test.csproj -f net10.0 --filter "FullyQualifiedName~DateTimeUtilTests|FullyQualifiedName~SafeMathTests"
```

### 后端启动
```powershell
& 'C:\Program Files\dotnet\dotnet.exe' run --framework net10.0 --project Admin.NET\Admin.NET.Web.Entry\Admin.NET.Web.Entry.csproj
```

### 前端
```powershell
cd C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Web
C:\D\WORK\environment\nvm\nvm\v24.14.1\pnpm.cmd install
C:\D\WORK\environment\nvm\nvm\v24.14.1\pnpm.cmd run dev     # port 8888
C:\D\WORK\environment\nvm\nvm\v24.14.1\pnpm.cmd run build
C:\D\WORK\environment\nvm\nvm\v24.14.1\pnpm.cmd run typecheck:xinyi
C:\D\WORK\environment\nvm\nvm\v24.14.1\pnpm.cmd run format:check:xinyi
C:\D\WORK\environment\nvm\nvm\v24.14.1\pnpm.cmd run audit:prod
C:\D\WORK\environment\nvm\nvm\v24.14.1\pnpm.cmd exec eslint src/ --ext .vue,.ts,.tsx
```

### API 客户端重新生成（后端 Controller/DTO 变更后）
```powershell
C:\D\WORK\environment\nvm\nvm\v24.14.1\pnpm.cmd run build-api-ps
```

> `lint-fix` 和 `format` 是写入型命令，不可作为只读检查替代。`vite.config.ts` 运行 dev/build 会写入 `Web/public/config.js`。

---

## 3. Architecture Rules（架构与设计约束）

- **决策优先级**：简单 CRUD / 字典 / 低变化配置页 → 沿用既有分层贫血模型，不引入 DDD 聚合。复杂状态流转 / 多规则组合 / 多角色协作 / 多系统一致性 / 批次追溯 → 先建模业务边界，再落代码。
- **函数式核心 / 命令式外壳**：`XinYi/Domain/` 纯函数禁止包含数据库读写、HTTP 调用、Redis 访问、文件 IO 等副作用。副作用仅出现在各 Context 的 `AppService`（应用层）。
- **禁止向 UI 暴露原始 Entity**：AppService 返回 DTO，Controller 不直接序列化 SqlSugar 实体。
- **AOP 角色准入**：`[XyAuthorize(XyRole.Xxx)]` 标注在 Controller/AppService 类级或方法级。混合角色服务只用方法级标注，禁止类级 + 方法级叠加（Filter 累积为 AND 语义）。
- **数据范围校验显式可读**：`EnsureTeacherClassAccess` / `EnsureResearchProjectAccess` / `EnsureProjectWritable` 保留在业务方法中，不藏进扩展方法。
- **非诊断化红线**：面向学生的任何文案禁止出现"焦虑症""心理疾病""诊断""你必须治疗"等临床判定语。
- **配置表驱动**：训练难度规则、积分规则、风险阈值、量表题目均由数据库配置表驱动，禁止硬编码到代码中。
- **锁库写保护**：`xy_data_lock` 锁定后原始数据不可改，解锁需审批并记录原因，所有导出必须关联锁库版本。
- **星尘结算不变量**：奖励与衰减在一次 `TrainingRewardDecision` 中给出，当日已发放过奖励不再重复衰减，衰减只在"恢复训练"时结算。
- **Trial 防篡改**：Session 上报报文附加 HMAC-SHA256 完整性签名，后端 `UploadSession` 入口验签，不匹配即 Fail Fast 拒收并落审计。
- **C# 现代语法**：更倾向于使用 **.NET 10**和**C# 14**的现代语法。优先使用 `sealed record`（DTO/值对象）、`switch` 表达式、模式匹配、`??`/`?.` 空值操作符、集合表达式 `[..]`、主构造函数。**不要**把 SqlSugar 实体改成 `record`，**不要**用 `dynamic`，**不要**把副作用藏进扩展方法。只现代化当前任务触达的代码路径。
- **安全冻结文件**：`.legacy.cs` + `#if false` 文件不参与编译，可查阅不可改。
- **SDD 规程**：业务规则/表结构/API/权限变更，必须先改 `BLUE.MD` 或 `docs/plan/`，评审通过后再改计划，最后才落代码。代码审阅发现缺陷若根因是规范含糊，必须回写规范。

---

## 4. Correct / Wrong Example（对错示例）

### ✅ Domain 纯函数 + AppService 壳
```csharp
// Domain/XyDomain.cs — 纯函数，无副作用，可单测
public static XyRiskLevel AssessRisk(XyRiskAssessmentInput input) =>
    input switch {
        { Score: >= 60 } => XyRiskLevel.Red,
        { Score: >= 45 } => XyRiskLevel.Orange,
        _ => XyRiskLevel.Green
    };

// Contexts/RiskManagement/Services/RiskAppService.cs — 命令式外壳
public async Task<XyRiskAlert> EvaluateAndSaveAsync(long participantId, ...) {
    var level = XyDomain.AssessRisk(input);   // 纯函数调用
    var alert = new XyRiskAlert { Level = level, ... };
    await _rep.InsertAsync(alert);            // 副作用在此
    return alert;
}
```

### ❌ 把副作用藏进 Domain
```csharp
public static XyRiskLevel AssessRisk(XyRiskAssessmentInput input) {
    var existing = _db.Queryable<XyRiskAlert>().Where(...).ToList(); // 禁止
    ...
}
```

### ❌ 向学生输出诊断性文案
```csharp
return "你的焦虑水平较高，建议立即就医。";      // 禁止
return "近期压力感存在波动，建议保持规律训练。";  // 正确
```

### ❌ 硬编码状态流转
```csharp
if (status == 1) status = 2;                    // 禁止
var next = XyParticipantStateMachine.Transition(current, trigger, config); // 正确
```

---

## 5. Boundaries（智能体边界）

### Always
- 改动前确认任务是简单 CRUD 还是复杂领域问题，选择对应分层策略。
- 改动心忆轻训业务规则/表结构/API/权限前，先确认 `BLUE.MD` 对应条目。
- 后端构建/测试命令始终用 `C:\Program Files\dotnet\dotnet.exe` + `-f net10.0`。
- 前端使用 `/@/` 路径别名，匹配既有 Vue 3 + Element Plus + Pinia 风格。
- 业务层异常 Fail Fast 直接抛出，不吞异常。
- 简体中文注释只写在业务意图、领域规则、兼容性原因、边界条件确实需要解释处。
- 忽略 Docker 配置、端口、环境变量、部署路径（存在历史不一致）。

### Ask First
- 修改数据库表结构、实体字段、种子数据、迁移脚本。
- 修改权限模型、角色编码、菜单结构、权限码。
- 升级任何依赖包、框架、SDK、Node/pnpm 版本。
- 删除或重命名已有 API 端点。
- 修改 `BLUE.MD` 战略规范或 `docs/plan/` 战术规范。

### Never
- 禁止把数据库访问、HTTP 调用、Redis 访问等副作用写入 `Domain/` 纯函数或扩展方法。
- 禁止向学生端输出任何临床诊断性文案。
- 禁止用 SDK `10.0.302`、`8.0.423`、`6.0.428` 或其他版本替代 `10.0.303` 作为验收依据。
- 禁止手改 `api-services/` 生成文件而忘记重新运行 `build-api-ps`。
- 禁止把默认账号密码、连接串、密钥复制到生产配置或日志中。
- 禁止清理或回滚他人已有改动；只清理自己造成的临时产物。
- 禁止给简单 CRUD/字典维护制造 DDD 复杂度。
- 禁止使用 `dynamic` 类型处理业务逻辑。
- 禁止擅自调整 Docker 配置。

---

## 6. Definition of Done（完成定义）

每次交付前必须完成以下全部步骤，并在回复中**结构化汇报**：

1. **构建验证**：运行对应范围的 `dotnet build -f net10.0`（后端）或 `pnpm run build`（前端），粘贴关键输出行。
2. **测试验证**：改动涉及 Domain 纯函数或工具类时，运行对应单元测试并粘贴 `Passed: N` 输出。无单测覆盖时明确声明。
3. **修改清单**：列出本次改动的文件路径、每个文件的改动意图（一行）。
4. **规范对齐**：改动涉及业务规则时，声明 `BLUE.MD` 对应条目编号及是否需要同步更新规范。
5. **未覆盖项声明**：明确列出本次改动中未能验证的部分（如 UI 交互、并发场景、数据库实际写入），不得隐瞒。

**禁止无证据声称成功。** "应该没问题""理论上可行"不算完成。
