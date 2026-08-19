# 心忆轻训（XinYi）

> 以 PC Web 为首发主端的青少年亚临床焦虑工作记忆微训练服务平台。

> **当前发布状态（2026-08-19）：No-Go。** SDK `10.0.303` 与非安全本地工程门已通过；NuGet/npm High/Critical 供应链门仍阻断，真实中间件与浏览器验收未执行。唯一状态账本见 [`docs/CURRENT-STATUS.md`](docs/CURRENT-STATUS.md)。

本项目针对青少年亚临床焦虑检出率高、校园轻干预工具匮乏的现状，以“微认知负荷-元认知监控-情绪调节效能”链式模型为理论核心，通过 5 分钟游戏化工作记忆微训练、心理测评、成长反馈与数据授权，构建“学术探索—技术开发—社会服务—个人成长”四位一体的科研-产品闭环。

---

## 1. 平台定位

“心忆轻训”不是普通后台系统，也不是单纯测评网站，而是四类系统的组合：

- **C 端训练系统**：学生完成知情同意、设备检测、训练、测评、报告与数据管理。
- **B 端学校心理服务系统**：心理教师/班主任查看班级看板、风险关注、转介记录。
- **科研 RCT 数据中台**：项目负责人/PI/数据分析员管理项目、被试、RCT 分组、数据锁库、导出与报表。
- **合规审计与运营后台**：学校管理员/系统管理员/合规专员/运营经理配置任务、量表、权限、审计与运营分析。

首期建设原则：

- PC Web 首发，账号由后台统一分配，学生不注册、不自助绑定。
- 训练完全 Web 化，科研可追溯，非诊断化表达，数据最小化。
- 后续小程序/H5/App 复用同一套后端 API 与数据模型。

---

## 2. 用户角色

| 角色 | 使用端 | 核心用途 | 首期是否落地 |
| --- | --- | --- | --- |
| **学生/被试** | PC Web C 端 | 训练、测评、知情同意、报告、数据申请 | 是 |
| **心理教师** | PC Web 教师端 | 班级看板、风险关注、训练完成率、转介记录 | 是 |
| **班主任/辅导员** | PC Web 教师端 | 班级参与度、关注名单、跟进记录 | 可选 |
| **心理委员** | PC Web 轻运营端 | 小组训练完成率、提醒同学 | 可选 |
| **项目负责人/PI** | PC Web 科研端 | 项目、被试、分组、数据锁库、报表 | 是 |
| **数据分析员** | PC Web 科研端 | 查看脱敏数据、导出分析表、生成图表 | 是 |
| **学校管理员/系统管理员** | PC Web 管理端 | 学校、班级、账号、权限、配置、审计 | 是 |
| **合规专员/运营经理** | PC Web 管理端 | 合规审批、运营分析 | 是 |
| **家长/监护人** | 后台录入/后续 H5 | 未成年人授权确认 | 后台录入 |

---

## 3. 核心功能

### 3.1 C 端学生系统

- **今日任务**：按 gating 流程推进（知情同意 → 设备检测 → 基线测评 → 训练）。
- **训练中心**：N-back、情绪 Stroop、视空间工作记忆、数字倒背、情绪日志、ABM 点探测（P1）、主动对照阅读。
- **测评中心**：基线/周测/中测/后测/随访问卷（支持 SWMB-S、SAI-C 等量表）。
- **成长反馈**：星尘积分、勋章、匿名排行榜。
- **个人报告**：训练趋势、非诊断化反馈。
- **个人数据管理**：数据导出/删除/退出申请入口。

### 3.2 五类核心训练任务

| 任务 | 目标 | 主要交互 |
| --- | --- | --- |
| **记忆刷新星球（N-back）** | 工作记忆刷新、持续注意 | 判断当前刺激是否与前 n 个相同，支持自适应难度 |
| **注意力打卡（情绪 Stroop）** | 情绪性干扰抑制 | 忽略词义、判断颜色，支持威胁/中性材料切换 |
| **空间导航（视空间工作记忆）** | 视空间路径保持 | 复现 3×3/4×4 网格点亮路径 |
| **数字倒背（语音环路）** | 语音环路、倒序加工 | 听/看数字后输入倒序 |
| **情绪日志** | 低负担情绪趋势采集 | Emoji/滑块选择，用于调节与风险预警 |

### 3.3 B 端教师驾驶舱

- 班级看板、学生详情、风险关注名单、训练完成率、周报、转介记录。

### 3.4 科研 RCT 中台

- 项目管理、被试管理、RCT 分组与区组/分层随机化、主动对照组内容、数据锁库、导出审批与水印、统计报表。

### 3.5 管理后台

- 学校/班级/年级管理、账号批量导入、角色权限、训练任务配置、量表配置、知情同意模板、内容配置、运营分析、合规审计。

---

## 4. 技术架构

### 4.1 技术栈

| 层 | 技术 |
| --- | --- |
| **前端** | Vue 3.5 + Vite 8 + TypeScript 6 + Element Plus 2 + Pinia + Vue Router + Axios + ECharts |
| **后端** | .NET 10（SDK `10.0.303`，Target `net10.0`）+ Furion 4.9.x + SqlSugarCore 5.1.x |
| **数据库** | PostgreSQL（默认），SqlSugar 同时支持 MySql/SqlServer/Sqlite |
| **缓存/消息/文件** | Redis、SignalR、Sundial 任务调度、本地/MinIO/OSS、Elasticsearch（可选） |

### 4.2 后端架构范式

- **DDD 限界上下文**：`SchoolManagement`、`ParticipantManagement`、`Training`、`ScaleAssessment`、`RiskManagement`、`Compliance`、`Operation` + `Shared/` 共享内核 + `Domain/` 纯函数核心。
- **Functional Core / Imperative Shell**：状态机、门控、Trial 有效性、风险评估、分层随机、锁库守卫、星尘策略、情绪风险词、自适应引擎、反馈生成等核心规则为无副作用纯函数；数据库读写、审计、通知、文件、调度等副作用只出现在各上下文的 `AppService`。
- **AOP 权限守卫**：`[XyAuthorize(XyRole.Xxx)]` + `XyRole` 角色域 + `XyResearchAccessPolicy` 集中映射，RBAC 与数据范围显式可读。

### 4.3 项目结构

```text
LIUYUXIN/
├── Admin.NET-v2/                  # 前后端代码仓库（基于 Admin.NET 通用权限框架）
│   ├── Admin.NET/                 # .NET 解决方案
│   │   ├── Admin.NET.sln
│   │   ├── Admin.NET.Core/        # 基础设施、ORM、缓存、实体、通用服务
│   │   ├── Admin.NET.Application/ # 业务应用层（含心忆轻训 XinYi/）
│   │   ├── Admin.NET.Web.Core/    # 启动、DI、中间件、JWT/签名认证
│   │   ├── Admin.NET.Web.Entry/   # 宿主入口、Controllers
│   │   ├── Admin.NET.Test/        # 单元/集成测试
│   │   └── Plugins/               # 插件
│   └── Web/                       # Vue 3 前端 SPA
│       ├── src/                   # 源码、页面、组件、API、Store
│       ├── api_build/             # API 生成脚本
│       └── package.json           # pnpm 11 / Node >= 22
├── BLUE.MD                        # 战略规范（Single Source of Truth）
├── xinyi_implementation_plan.md   # 技术计划与落地指南（SDD 第 3 层）
├── principle,design＆bluePrint.md # 项目申报书：原则、设计、蓝图
├── docs/plan/                     # 战术规范
├── docs/xinyi/sql/                # DDL 脚本
├── xinyi.sql / xinyiALL.sql       # 数据库脚本
└── global.json                    # SDK 锁定 10.0.303
```

---

## 5. 快速开始

### 5.1 环境准备

- **.NET SDK**：`10.0.303`（由根目录与后端子目录 `global.json` 一致强制锁定）。
- **Node.js / pnpm**：Node >= 22，pnpm 11.x。
- **数据库**：PostgreSQL（推荐），或修改 `Database.json` 使用其他数据库。
- **缓存**：Redis。

> 注意：当前仓库 `.env`/配置文件已就位，真实连接串、密钥需通过受控配置或密钥管理系统交付，禁止写入文档或日志。

### 5.2 后端构建与运行

```powershell
# 校验 SDK 版本（必须为 10.0.303）
& 'C:\Program Files\dotnet\dotnet.exe' --version

# 全量构建
& 'C:\Program Files\dotnet\dotnet.exe' build Admin.NET-v2\Admin.NET\Admin.NET.sln -f net10.0

# 启动
& 'C:\Program Files\dotnet\dotnet.exe' run --framework net10.0 --project Admin.NET-v2\Admin.NET\Admin.NET.Web.Entry\Admin.NET.Web.Entry.csproj
```

### 5.3 前端构建与运行

```powershell
cd Admin.NET-v2\Web
pnpm install
pnpm run dev       # 默认 8888
pnpm run build     # 生产构建
```

### 5.4 后端测试

```powershell
& 'C:\Program Files\dotnet\dotnet.exe' test Admin.NET-v2\Admin.NET\Admin.NET.Test\Admin.NET.Test.csproj -f net10.0
```

> `Admin.NET.Test` 包含 Selenium UI 测试，无人值守运行需按需 `--filter` 排除。

---

## 6. 开发规范

### 6.1 规范驱动开发（SDD）

文档层级：

```text
战略规范  BLUE.MD
    ↓
战术规范  docs/plan/00~18
    ↓
技术计划  xinyi_implementation_plan.md
    ↓
实现产物  Admin.NET-v2 前后端代码
```

业务规则、表结构、API、权限、文案红线的变更，**必须先改规范/计划，评审通过后再落代码**。

### 6.2 架构与编码原则

- 复杂状态流转/多规则组合 → DDD + Functional Core / Imperative Shell。
- 简单 CRUD/字典/低变化配置 → 沿用既有分层贫血模型，执行 Surgical Change。
- 核心规则抽为纯函数，可单元测试、可复现、可审计。
- 副作用（DB、HTTP、Redis、文件、消息、调度）限制在应用/基础设施层。
- 业务逻辑层 Fail Fast，异常由顶层全局处理器脱敏。
- 禁止用 `dynamic`；ORM 实体不改为 `record`。
- 非诊断化红线：严禁向学生输出“焦虑症”“心理疾病”“诊断”“必须治疗”等临床判定语。

### 6.3 安全红线

- 输入校验、SQL 注入防护、鉴权/权限、敏感数据脱敏、错误信息不泄露内部细节。
- Trial 上报使用 HMAC-SHA256 完整性签名，后端 `UploadSession` 验签，不匹配即拒收并落审计。
- 导出审批、水印、过期清理、下载审计；数据锁库后原始数据不可改，解锁需审批并记录原因。

---

## 7. 当前状态与路线图

### 7.1 已落地代码能力（不等同运行验收）

- 7 个 DDD 限界上下文、41 张 `xy_` 业务表、41 个活动实体、20 个枚举、DTO/服务拆分。
- 58 个 XinYi Vue 页面、42 个训练引擎文件、7 个 Pinia store。
- 7 个 AppService、144 个 HTTP 方法特性、12 个角色、AOP 权限守卫；唯一 OpenAPI 路由数仍须以每次生成结果校验。
- 训练引擎高级质控、Trial 有效性判定、HMAC 防篡改、星尘衰减、情绪风险词、锁库守卫、自适应引擎后端下发、数据导出审批与审计。
- `Admin.NET.Test/XinYi/Domain/` 函数式核心单测覆盖状态机、门控、Trial、风险、哈希、锁库、星尘、分层、访问策略等。

### 7.2 V1.1 正式运营版当前剩余门（按顺序）

| 门禁 | 当前事实 | 退出条件 |
| --- | --- | --- |
| G0 供应链 | NuGet：`SSH.NET 2025.1.0` High；npm production：2 Critical / 21 High | High/Critical=0，且全门禁回归通过 |
| G1 运行预检 | 共享 PostgreSQL/Redis/Kafka/MinIO 未连接 | 隔离租户、备份、安全配置、初始化全关和停止阈值签字 |
| G2 Live API | 3 个 HTTP 角色隔离测试 skipped | 当前受控环境实际运行且 0 failed/0 skipped |
| G3 浏览器闭环 | 学生/教师/科研/合规/运营/管理矩阵未在当前快照执行 | 主路径、401/403、非诊断化和下载证据齐全 |
| G4 一致性/恢复 | 并发重放、锁库、导出、故障和恢复未执行 | 数据/审计不变量及恢复演练全部通过 |
| G5 发布运营 | 当前没有完整 L6 证据包 | 发布、回滚、监控、告警、责任人与签字齐全 |

### 7.3 明确暂缓

C 端注册/自助绑定、微信小程序/H5/App、在线支付、商城兑换、AI 心理咨询/诊断、微服务拆分、脑电/神经影像数据接入。

---

## 8. 验证与测试

| 项 | 命令/方法 | 验收要求 |
| --- | --- | --- |
| 后端构建 | `dotnet build Admin.NET-v2\Admin.NET\Admin.NET.sln -f net10.0` | SDK 必须为 `10.0.303`，0 error |
| 前端构建 | `pnpm run build` | 0 error并生成产物；不替代浏览器、CSP、部署与供应链验收 |
| XinYi 前端静态门禁 | `pnpm run typecheck:xinyi`、`pnpm run format:check:xinyi`、专项 ESLint | 全部 0 error，格式检查只覆盖一方维护的 XinYi 代码 |
| 生产依赖审计 | `pnpm run audit:prod`；后端构建将 `NU1903/NU1904` 视为 error | High/Critical 必须为 0 |
| 函数式核心单测 | `dotnet test Admin.NET-v2\Admin.NET\Admin.NET.Test\Admin.NET.Test.csproj -f net10.0` | 覆盖 Domain 纯函数 |
| 非诊断化扫描 | `Select-String` 扫描 `xinyi-*` 下禁用诊断词 | 0 命中 |
| 人工测试 | 3.8.3 学生端全闭环用例（登录 → 知情同意 → 设备检测 → 基线 → 训练 → 报告） | 通过 |

---

## 9. 相关文档

- [docs/CURRENT-STATUS.md](docs/CURRENT-STATUS.md) — 当前构建、测试、安全阻断与未覆盖项的唯一状态账本
- [BLUE.MD](./BLUE.MD) — 战略蓝图（Single Source of Truth）
- [xinyi_implementation_plan.md](./xinyi_implementation_plan.md) — 技术计划与落地指南
- [principle,design＆bluePrint.md](./principle,design%EF%BC%86bluePrint.md) — 项目申报书：原则、设计、蓝图
- [Admin.NET-v2/CLAUDE.md](./Admin.NET-v2/CLAUDE.md) — Admin.NET-v2 代码仓库 AI 代理指南
- [Admin.NET-v2/README.md](./Admin.NET-v2/README.md) — Admin.NET 框架原始介绍

---

## 10. 声明

- 本平台定位为青少年亚临床焦虑的轻干预训练与科研工具，**不提供临床诊断、心理治疗或医疗建议**。
- 所有面向学生的文案均采用非诊断化、假设性表述；涉及量表得分仅用于反馈与风险关注，不替代专业评估。
- 平台数据收集遵循数据最小化原则，知情同意与监护人授权为必需前置流程。
