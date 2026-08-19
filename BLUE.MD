# “心忆轻训”Web 平台设计蓝图：PC Web 首发主端完整方案

## 0. 项目基本信息

版本：v2.6（正式运营供应链门与全量文档一致性版）
状态：Active——本蓝图是全项目的**核心事实来源（Single Source of Truth）**
最后更新：2026-08-19

> 本蓝图遵循《principle,design＆bluePrint.md》中的设计规范，将项目申报书中的“学术—技术—商业—育人”四位一体目标映射到 PC Web 平台的技术实现与阶段规划中。

**变更记录（Changelog）**

| 版本 | 日期 | 变更摘要 |
| --- | --- | --- |
| v2.6 | 2026-08-19 | **当前证据与发布门收口**：新增 `docs/CURRENT-STATUS.md` 作为可变工程证据账本；所有规范、计划、历史评审、运维、SQL 与上游框架文档按“规范事实 / 当前证据 / 历史快照 / 参考资料”分类。正式发布新增供应链硬门：NuGet `NU1903/NU1904` 与 npm 生产依赖 Critical/High 必须为 0；当前 `SSH.NET 2025.1.0` High 及前端 2 Critical/21 High 使发布保持 No-Go。数据模型文档同步为 41 张 DDL 表/41 个活动实体，20 个枚举/96 个数值对；历史 SDK、测试数字和“漏洞已清零”结论不得复用。 |
| v2.5 | 2026-08-19 | **可复现 SDK 基线收口**：经用户明确授权，将后端唯一构建、测试和 CI 验收基线由 .NET SDK `10.0.302` 调整为已安装的 `10.0.303`；仓库根目录与后端子目录 `global.json` 均以 `rollForward=disable` 精确锁定同一版本，禁止目录层级产生 SDK 漂移。此次调整不改变 `net10.0` 目标框架、业务规则、API、权限、数据结构或部署 Go/No-Go 门。 |
| v2.4 | 2026-08-10 | **正式运营安全与 SDD 事实链收口**：恢复 `docs/plan/00~18` 战术规范；仓库配置禁止保存真实数据库/Redis/MinIO 等凭据，连接串由环境变量或密钥管理注入；建库、建表、增量结构和种子初始化默认全部关闭，代码层要求 `AllowDangerousInitialization=true` 才可在已审批隔离环境临时执行；共享环境连接、写入、压测、故障注入和恢复演练分别授权；静态/构建结果不得替代 Live 权限、数据库、浏览器和恢复证据。 |
| v2.3 | 2026-08-05 | **导出安全与审计语义收口（依据代码审阅报告 P0-2 / P1-2 / P1-3 / P1-5）**：新增 `23.4`——① 下载审计终态语义（`Started/Completed/Aborted`，服务端下载追踪流回写，客户端不可伪造）；② 查询串 JWT 仅放行 SignalR Hub 路径（`/hubs/*`），普通 API 必须 Authorization 头；iframe 外链禁止携带令牌；③ SAR 个人数据目录完整性（Trial/ScaleAnswer/HRV/知情同意链）；④ 导出可下载状态由服务端权威裁决（`canDownload`），前端禁止拼凑判定；⑤ `xy_export_download_log` 扩充 `status/completed_time/transferred_bytes` 三列（附迁移 SQL）。 |
| v2.2 | 2026-07-07 | **学术深化落地版（依据 `docs/profession-2.md` + `docs/profession-3.md` 补齐“机制假设—干预成分—测量工具—RCT 控制—数字化行为设计—风险预警”证据闭环）**：① `10B` 学术补丁 A-L 由“提纲式”深化为**可执行规范**——每条统一给出 `机制假设 / 限界上下文落点 / 复用表或纯函数 / 非诊断化红线 / 优先级 / 表述红线`，并新增 `10B.8` **学术补丁 → 技术计划落地映射表**（SDD 可追溯性收口），显式区分“V1.1 落代码”与“规范冻结·YAGNI 不提前实现”。② 明确 4 项 P0/P1 补丁落到 V1.1 代码（因复用既有量表引擎/风险模型/前端运行时，边际成本低）：补丁 A 元认知重构话术 + MCQ-C 精简量表、补丁 E ABM 点探测（`taskType=7`）、补丁 F **AR(1) 情绪惯性**（纯函数 `Domain/XyAffectiveDynamics.cs`）、补丁 G CEQ 期望等效（`T0_5` 时点 + 量表种子）；对应**完整可运行代码**见 `xinyi_implementation_plan.md` 新增 `3.6A.6`。③ **代码事实漂移修正**：`xinyi_implementation_plan.md` 校正 `3.6B` 门面示例（`XyConsentGating.IsConsentPassed`、真实仓储字段 `_pointLedgerRep`/`_pointRuleRep`）与 `3.6A.4`（`XyEmotionSafetyValve.ShouldInsertBreak` 真实签名），保证内嵌代码与 `Domain/` 事实一致、可编译。④ 强化全项目**表述红线**（防 WMT 神化）与非诊断化红线，统一采用假设句式。 |
| v2.1 | 2026-07-06 | ① **HRV 接入范式反转**：`10A` 由“Web Bluetooth 设备直连优先”改为 **“WEB 手工填入优先”**（研究员/被试直接录入 RR 序列或已算好的时域指标），设备直连降级为远期实验通道（P3）；理由：当前无法实现设备直连，需最小化接入复杂度。② 新增 `10B` **学术深化路线**：依据 `docs/profession-2.md` + `docs/profession-3.md`，覆盖 S-REF/MCT 元认知（P0）、WMT 远迁移争议与 sham 主动对照（P0）、心理测量学信效度/测量不变性（P0）、非诊断化风险分层与 stepped care 转介（P0）、ABM 注意偏向修正（P1）、EMA/JITAI/AR(1) 时序风险（P1）、CEQ 期望等效（P1）、SDT 内驱防御（P1）、发展阶段分层（P1）、CONSORT-EHEALTH/TIDieR 报告（P1）、实施科学 RE-AIM/CFIR/COM-B（P2）；按优先级分期冻结，遵循 YAGNI 不提前实现。③ `xinyi_implementation_plan.md` 新增 `3.6A` 全部重难点**完整可运行代码**（G1 高级质控 / 星尘衰减 / G2 HRV 手工 / G3 自适应接线 / G4 回归）。④ 新增 `5.4.1` **单文件职责与体量红线**（DRY + SOLID 治理规则）：AppService 单文件 ≤ 600 行软阈值、> 1000 行必须以 `partial class` 按能力拆分（保持类名/路由/端点/DI 不变）；代码事实扫描确认 `ResearchAppService`(1282 行)/`ClientAppService`(1202 行) 越红线，`xinyi_implementation_plan.md` 对应新增 `3.6B` 分层重构方案与实码；DTO/Entity 现状已“一文件一类型”达标，本轮不改造。 |
| v2.0 | 2026-07-02 | 建立 SDD 规范基线：DDD 限界上下文拆分、纯函数核心、10.7 高级质控、10A HRV 选配模块、27A 差距清单。 |

> **当前发布状态**：`No-Go`。本蓝图定义目标与不变量；最近一次构建、测试、依赖审计和未覆盖项统一见 [`docs/CURRENT-STATUS.md`](docs/CURRENT-STATUS.md)，任何历史 review 或验收纪要不得覆盖该状态页。

**架构约束**：沿着 Admin.NET 已有的 Furion + ASP.NET Core DI + Filter/Middleware/Attribute 体系使用 IoC 与 AOP；IoC 管依赖，AOP 管横切，业务规则必须显式可读。

**代码规范**：遵循 Microsoft .NET Coding Conventions - C#，遵循 DRY/KISS/SOLID/YAGNI，分层架构职责分离，遵循 Domain-Driven Design（DDD）和 Functional & Immutable Architecture。

**范式原则**：DDD + 状态机 + 纯函数核心 + Outbox/Saga + 可观测性 + 架构约束。

### 0.1 规范驱动开发（SDD）工作流与文档层级

> Specifications don't serve code—code serves specifications. 规范不服务于代码——代码服务于规范。

本项目采用规范驱动开发（Spec-Driven Development，SDD）组织全部研发工作。完整工作流为 **规范 → 计划 → 任务 → 实现** 四个阶段，四阶段**支持随时迭代、非刚性串行**：维护软件意味着演进规范，调试意味着修复生成了错误代码的规范或计划；技术计划和代码只是围绕规范持续再生的输出物。

文档层级与再生方向：

```text
第 1 层（战略规范）  BLUE.MD                     ← 本文件，唯一战略事实来源
第 2 层（战术规范）  docs/plan/00~18             ← 对 BLUE.MD 的战术解构（PRD/角色/引擎/API/合规/测试…）
第 3 层（技术计划）  xinyi_implementation_plan.md ← 由规范生成的开发方案与任务清单（含重难点可运行代码）
第 4 层（实现产物）  Admin.NET-v2 前后端代码       ← 由计划生成并持续验证的代码
```

变更规程（强制）：

1. 任何业务规则、表结构、API、权限、文案红线的变更，必须**先改本蓝图或对应 docs/plan 战术规范**，评审通过后再改 `xinyi_implementation_plan.md`，最后才落代码。
2. 代码审阅发现的缺陷，若根因是规范含糊或计划错误，必须回写规范/计划（修复“生成了错误代码的规范”），不允许只打代码补丁。
3. 每次规范变更须同步更新文档头部“版本/最后更新”，并在 `docs/plan/00-index.md` 记录变更历史。
4. 蓝图中标注 `【已落地】` 的条目代表代码事实已验证；标注 `【建设中】` 的条目代表规范已冻结、实现进行中；未标注者为待排期规范。

## 1. 核心结论

本项目 Web 平台应确定为：

> 以 PC Web 为首发主端，完整承载 C 端训练、测评、成长反馈、知情同意、个人数据管理；同时承载 B 端学校管理、教师驾驶舱、科研 RCT 管理、运营分析与合规审计。微信小程序、移动 H5、App 仅作为后续多端拓展，不作为首期核心依赖。


与上一版方案相比，关键变化是：

1. C 端训练不再依赖小程序首发。
2. PC Web 不只是后台，而是完整产品主端。
3. 学生端暂不开放注册。
4. 学生端暂不开放自助绑定。
5. 后台统一分配账号、角色、班级、研究项目、RCT 身份。
6. 学生登录后直接进入其被分配的训练、测评、知情同意、报告和个人数据页面。
7. 小程序/H5/App 后续只复用 Web 已沉淀的 API、训练任务配置、量表体系、积分体系和数据模型。

---

## 2. 平台定位

### 2.1 一句话定义

“心忆轻训”是一个以 PC Web 为首发主端的青少年亚临床焦虑工作记忆微训练服务平台，面向学生完成 5 分钟微训练、心理测评、成长反馈与数据授权，面向学校和研究团队完成教师监管、RCT 管理、运营分析、风险预警和合规审计。

### 2.2 平台边界

本平台不是普通后台系统，也不是单纯心理测评网站，而是四类系统的组合：

```text
C端训练系统
+ B端学校心理服务系统
+ 科研RCT数据中台
+ 合规审计与运营后台
```

### 2.3 首期建设原则

| 原则         | 说明                                      |
| ---------- | --------------------------------------- |
| PC Web 首发  | 所有核心训练、测评、报告和后台能力都先在 PC Web 落地          |
| 账号后台分配     | C 端学生不注册、不自助绑定，由后台统一建号                  |
| 训练完整 Web 化 | N-back、Stroop、空间记忆、数字倒背、情绪日志均必须 Web 可运行 |
| 科研可追溯      | 每一次训练、每一个 Trial、每一次测评、每一次导出都可追溯         |
| 非诊断化表达     | 不输出临床诊断，不替代心理咨询或医疗治疗                    |
| 数据最小化      | 只采集研究和训练必要字段                            |
| 分权可控       | 学生、教师、研究员、管理员看到的数据必须不同                  |
| 后续多端复用     | 后续小程序/H5/App 复用同一套后端 API 和数据模型          |

---

## 3. 研究目标与核心指标

### 3.1 四位一体目标

项目申报书明确以“学术探索—技术开发—社会服务—个人成长”四位一体为定位，PC Web 平台作为承载体，需将四项目标转化为可验收的指标：

| 目标维度 | 平台映射 | 核心指标 | 验收方式 |
| --- | --- | --- | --- |
| 学术探索 | 科研 RCT 中台、测评中心、数据锁库 | 提出并验证“微认知负荷-元认知监控-情绪调节效能”链式模型；2-back 正确率提升 ≥ 15% 中介焦虑下降 ≥ 10% | 学术论文 / 白皮书 |
| 技术开发 | PC Web 训练引擎、后台管理、教师驾驶舱 | 首屏渲染 < 500ms；并发 ≥ 500 人；Trial 数据完整率 ≥ 95%；数据埋点覆盖率 100% | 上线运行 / 测试报告 |
| 社会服务 | 学校/班级管理、风险预警、转介记录 | 完成 50 人 RCT；12 周完成率 ≥ 60%；7 日留存 ≥ 65%；服务 ≥ 1 所学校 | 试点报告 / 用户反馈 |
| 个人成长 | 项目文档、复盘报告、赛事材料 | 完成 12,000 字商业计划书、20 页路演 PPT、参赛证书 | 赛事材料 / 复盘报告 |

### 3.2 核心成果清单

| 成果 | 说明 | 时间节点 |
| --- | --- | --- |
| 学术理论白皮书 | ≥ 18,000 字，含链式模型、RCT 结果、政策建议 | 2027.06 |
| SWMB-S 体验量表 | 16 题，四维度，Cronbach's α ≥ 0.85 | 2026.06 |
| “心忆轻训”PC Web 平台 V1.0 | 5 类训练任务、测评中心、教师驾驶舱、科研中台 | 2026.09 |
| RCT 数据集 | 100 人 × 4 时点 × 68 变量，缺失值 < 5% | 2026.12 |
| 典型案例集 | 10 个完整案例，含无响应案例 | 2027.03 |
| 商业计划书 / PPT | 12,000 字 / 20 页，含 DEMO 视频 | 2027.05 |
| “挑战者杯”省级证书 | 二等奖及以上 | 2027.05 |

### 3.3 关键绩效指标（KPI）

| 指标 | 目标值 | 采集来源 |
| --- | --- | --- |
| 需求调研样本 | ≥ 400 份 | 问卷星 / 纸质问卷 |
| 深度访谈人数 | 12 人 | 半结构化访谈 |
| 可用性 SUS 得分 | ≥ 70 | 20 人实验室测试 |
| RCT 入组人数 | 100 人 | 后台随机化记录 |
| 12 周完成率 | ≥ 60% | 训练 Session 完成状态 |
| 数据完整率 | ≥ 85% | 4 时点均完成 |
| 7 日留存率 | ≥ 65% | 行为日志 |
| API 响应时间 | < 200ms | 后端监控 |
| 并发支持 | 500 人无崩溃 | 压力测试 |

---

## 4. 用户角色

### 4.1 角色总览

| 角色       | 使用端         | 核心用途                 | 是否首期    |
| -------- | ----------- | -------------------- | ------- |
| 学生/被试    | PC Web C 端  | 训练、测评、知情同意、报告、数据申请   | 是       |
| 心理教师     | PC Web 教师端  | 班级看板、风险关注、训练完成率、转介记录 | 是       |
| 班主任/辅导员  | PC Web 教师端  | 查看班级参与度、关注名单、跟进记录    | 可选      |
| 心理委员     | PC Web 轻运营端 | 查看小组训练完成率、提醒同学       | 可选      |
| 项目负责人    | PC Web 科研端  | 项目、被试、分组、数据锁库、报表     | 是       |
| 指导教师/PI  | PC Web 科研端  | 审核方案、审批导出、查看研究进展     | 是       |
| 数据分析员    | PC Web 科研端  | 查看脱敏数据、导出分析表、生成图表    | 是       |
| 学校管理员    | PC Web 管理端  | 学校、班级、教师、学生账号管理      | 是       |
| 系统管理员    | PC Web 管理端  | 全局配置、权限、菜单、字典、审计     | 是       |
| 家长/监护人   | 后续 H5 或线下流程 | 未成年人授权确认             | 首期可后台录入 |
| 赛事评委演示账号 | PC Web 演示端  | 查看脱敏 Demo 和成果大屏      | 是       |

### 4.2 学生端账号原则

学生不做注册、不做绑定，账号生命周期如下：

```text
后台创建学生账号
→ 关联学校/班级/研究项目/被试编号
→ 分配默认角色“学生/被试”
→ 分配初始密码或一次性密码
→ 学生首次登录
→ 完成知情同意
→ 完成设备检测
→ 完成基线测评
→ 进入训练计划
```

学生只能修改：

* 登录密码。
* 个人偏好设置。
* 通知偏好。
* 头像/匿名昵称，若项目允许。
* 隐私授权撤回申请。
* 数据导出/删除申请。

学生不能自行修改：

* 学校。
* 班级。
* 被试编号。
* RCT 分组。
* 项目归属。
* 量表时点。
* 训练计划。
* 风险等级。
* 研究数据状态。

---

## 5. 总体架构

### 5.1 产品架构

```mermaid
flowchart TB
    subgraph C端["PC Web C端学生系统"]
        C1["登录"]
        C2["知情同意"]
        C3["设备检测"]
        C4["训练中心"]
        C5["测评中心"]
        C6["成长反馈"]
        C7["个人报告"]
        C8["个人数据管理"]
    end

    subgraph B端["PC Web B端学校系统"]
        B1["学校管理"]
        B2["班级管理"]
        B3["教师驾驶舱"]
        B4["关注名单"]
        B5["转介记录"]
    end

    subgraph R端["PC Web科研中台"]
        R1["研究项目"]
        R2["被试管理"]
        R3["RCT分组"]
        R4["训练数据"]
        R5["测评数据"]
        R6["数据锁库"]
        R7["统计报表"]
    end

    subgraph A端["PC Web管理后台"]
        A1["账号分配"]
        A2["角色权限"]
        A3["任务配置"]
        A4["量表配置"]
        A5["内容配置"]
        A6["运营分析"]
        A7["合规审计"]
    end

    C端 --> API["Admin.NET Web API"]
    B端 --> API
    R端 --> API
    A端 --> API
    API --> DB["数据库/缓存/文件/日志"]
```

### 5.2 技术架构

```text
前端：
Vue 3 + Vite + TypeScript + Element Plus + Pinia + Vue Router + Axios + ECharts

后端：
.NET + Furion + SqlSugar + JWT + RBAC + 数据权限 + Sundial任务调度 + SignalR通知 + 文件存储 + 日志审计

后端架构范式（已落地，详见 xinyi-ddd-refactoring-report.md）：
DDD 限界上下文 + Functional Core / Imperative Shell（函数式核心 + 命令式外壳）。
心忆轻训模块按限界上下文物理拆分为 Contexts/{SchoolManagement, ParticipantManagement, Training, ScaleAssessment, RiskManagement, Compliance, Operation}；
共享内核置于 Shared/；纯函数领域核心（状态机/门控/Trial 有效性/风险评估/分层随机/锁库守卫/风险规则引擎/星尘策略/情绪风险词/自适应引擎/反馈生成器）集中于 Domain/，无副作用、可单测、可复现；
副作用（数据库读写、审计、通知、文件、Sundial 调度）仅出现在各上下文的 AppService（应用层/命令式外壳）。

权限横切范式（已落地，详见《心忆轻训权限守卫AOP改造方案.md》）：
RBAC 角色准入通过 AOP 特性 `[XyAuthorize(XyRole.Xxx)]`（`IAsyncAuthorizationFilter`）在 MVC 授权阶段统一拦截；
角色域 → 角色编码映射集中于纯函数策略类 `XyResearchAccessPolicy.GetRoleCodes`；
`XyAccessGuard` 作为 IoC 服务只负责角色查询与统一失败抛出（旧 `RequireXxxAccess()` 已标记 `[Obsolete]`，仅冻结文件保留调用）；
数据范围/ABAC 校验（班级、项目、锁库）保留在业务方法中显式可读（`EnsureTeacherClassAccess`/`EnsureResearchProjectAccess`/`EnsureProjectWritable`）。

后端构建约束：
必须使用 `C:\Program Files\dotnet\dotnet.exe`，并由仓库根目录与后端子目录 `global.json` 一致强制锁定 .NET SDK `10.0.303`。所有后端构建、运行、测试命令必须显式指定 `net10.0`，不得改用 SDK `10.0.302`、`8.0.423`、`6.0.428` 或其他版本作为当前验收依据。

数据库：
默认 PostgreSQL

缓存：
Redis，可用于训练计划缓存、字典缓存、权限缓存、导出任务状态

文件：
本地存储 / MinIO / OSS，用于知情同意附件、报告、导出文件、刺激材料

部署：
Nginx + 前端静态资源 + 后端 API + 数据库 + Redis + 文件服务
```

### 5.3 配置文件与中间件地址

#### 后端配置

入口项目 `Admin.NET/Admin.NET.Web.Entry/` 下的 `appsettings.json` 与 `appsettings.Development.json` 只声明了配置扫描目录：

```json
{
  "ConfigurationScanDirectories": [ "Configuration", "" ]
}
```

真正的运行配置需要放在**与 DLL 同级的 `Configuration/` 目录**下，Furion 启动时会自动合并该目录下所有 `.json` 文件。当前仓库源配置位于：

```text
Admin.NET-v2/Admin.NET/
├── Admin.NET.Web.Entry/Configuration/  # Web 宿主配置
└── Admin.NET.Application/Configuration/ # 应用层随附配置
```

#### 修改数据库地址

编辑部署环境同级 `Configuration/Database.json`，连接串必须由环境变量 `DbConnection__ConnectionConfigs__0__ConnectionString` 或受控密钥配置覆盖：

```json
{
  "DbConnection": {
    "AllowDangerousInitialization": false,
    "ConnectionConfigs": [
      {
        "DbType": "PostgreSQL",
        "ConnectionString": "",
        "DbSettings": { "EnableInitDb": false, "EnableInitView": false, "EnableDiffLog": false, "EnableUnderLine": false },
        "TableSettings": { "EnableInitTable": false, "EnableIncreTable": false },
        "SeedSettings": { "EnableInitSeed": false, "EnableIncreSeed": false }
      }
    ]
  }
}
```

- 心忆轻训 DDL 默认基于 PostgreSQL（见 `docs/xinyi/sql/xinyi_postgresql_schema.sql`），运行前需确认目标数据库类型与连接字符串一致。
- 正式运营和共享测试环境必须保持所有初始化项为 `false`。结构或种子变更只通过已审批迁移执行；只有隔离环境具备恢复点时，才可临时同时打开具体初始化项和 `AllowDangerousInitialization`，结束后立即关闭。

#### 修改 Redis/缓存/事件总线地址

编辑部署产物同级 `Configuration/Cache.json`；仓库文件只保留空模板，实际值由安全配置源覆盖：

```json
{
  "Cache": {
    "CacheType": "Redis",
    "Redis": {
      "Configuration": ""
    }
  },
  "Cluster": {
    "Enabled": true,
    "SignalR": {
      "RedisConfiguration": ""
    }
  }
}
```

编辑部署产物同级 `Configuration/EventBus.json` 可切换为 RabbitMQ/Kafka；地址与凭据必须由安全配置源注入。

#### 前端接口地址

开发环境：编辑 `Web/.env.development`：

```text
VITE_API_URL = http://localhost:5005
```

生产环境：编辑 `Web/.env.production` 中的 `VITE_API_URL`，或部署后通过 `Web/public/config.js` 运行时配置覆盖。

#### 本地运行 vs 实际服务器

> 🚨 **当前环境状态：本轮未验证共享运行环境**
>
> 共享测试服务器的地址与凭据由环境所有者通过安全渠道提供，不写入仓库、蓝图、日志或验证产物。仓库只保留空连接模板。
>
> 如需本地跑通：
> 1. 取得环境所有者、测试租户、时间窗口、数据上限、停止阈值与恢复点的明确授权。
> 2. 通过安全配置源注入数据库、Redis、Kafka、MinIO 参数，确认 schema/seed 初始化全部关闭。
> 3. 使用 `dotnet run --framework net10.0` 启动后端；先完成健康检查和只读连通性，再按授权执行造数或 E2E。
>
> 当前 Docker 文件存在目标框架、挂载和端口历史不一致，正式验收忽略 Docker，禁止把 Docker 结果作为本项目发布证据。
>
> 请勿将默认密码用于生产。

### 5.4 推荐代码组织

首期不建议拆成多个前端项目，直接在现有 Admin.NET Web 工程中做多 Layout：

```text
Web/src/
├── layouts/
│   ├── ClientLayout.vue              # 学生端沉浸式布局
│   ├── TrainingLayout.vue            # 训练全屏布局
│   ├── TeacherLayout.vue             # 教师驾驶舱布局
│   ├── ResearchLayout.vue            # 科研中台布局
│   └── AdminLayout.vue               # 原Admin.NET后台布局
├── views/
│   ├── xinyi-client/                 # C端学生系统
│   ├── xinyi-training/               # 训练任务页面
│   ├── xinyi-teacher/                # 教师端
│   ├── xinyi-research/               # 科研端
│   ├── xinyi-admin/                  # 管理端
│   └── system/                       # 保留原系统管理
├── training-engine/                  # PC Web训练引擎
├── components/
│   └── xinyi/
├── stores/
│   ├── xinyiClient.ts
│   ├── xinyiTraining.ts
│   ├── xinyiResearch.ts
│   └── xinyiTeacher.ts
└── api-services/
```

后端采用 **DDD 限界上下文 + 函数式核心**落地于 `Admin.NET.Application/XinYi/`（已完成物理拆分，原 4 个巨型文件 → 35 个聚焦文件，详见 `xinyi-ddd-refactoring-report.md`），不污染框架核心：

```text
Admin.NET/
├── Admin.NET.Core/                        # 框架核心，不改
├── Admin.NET.Web.Core/                    # 横切注册，不改
├── Admin.NET.Web.Entry/                   # 入口，少量配置
└── Admin.NET.Application/
    └── XinYi/                             # 心忆轻训模块
        ├── Shared/                        # 共享内核
        │   ├── Enums.cs                   # 全部枚举
        │   ├── Enums/XyRole.cs            # AOP 角色域枚举
        │   ├── Attribute/XyAuthorizeAttribute.cs  # AOP 角色准入特性（IAsyncAuthorizationFilter）
        │   ├── SharedDtos.cs              # 通用分页/Id 输入
        │   ├── DataMasker.cs              # 纯函数脱敏
        │   ├── XyAccessGuard.cs           # 角色查询守卫 + XyResearchAccessPolicy 策略
        │   └── CrossCuttingEntities.cs    # 跨域实体（同意/报告等）
        ├── Domain/                        # 函数式核心（无副作用、可单测）
        │   ├── XyDomain.cs                # 状态机/门控/Trial 有效性/风险/哈希/锁库守卫/星尘策略/分层随机/风险规则
        │   ├── XyAdaptiveEngine.cs        # 自适应难度引擎 + 情绪安全阀
        │   ├── XyEmotionRiskPolicy.cs     # 情绪日志风险词判定
        │   └── XyFeedbackGenerator.cs     # 非诊断化反馈文案
        ├── Contexts/                      # 限界上下文（AppService 命令式外壳 + 实体 + DTO）
        │   ├── SchoolManagement/          # 学校/班级/任务/量表配置
        │   ├── ParticipantManagement/     # 被试/项目/RCT 随机
        │   ├── Training/                  # 训练 Session/Trial、学生端、教师端
        │   ├── ScaleAssessment/           # 量表/答卷
        │   ├── RiskManagement/            # 风险预警/转介
        │   ├── Compliance/                # 锁库/导出/审计
        │   └── Operation/                 # 积分/勋章/运营分析
        │       每个上下文内：Entities/ + Dtos/ + Services/(AppService) [+ Repositories/]
        ├── Job/                           # Sundial 异步任务（导出 CSV 生成等）
        └── SeedData/                      # 菜单/角色/权限/试点种子（幂等）
```

> **分层职责**：表现层仅路由 + 权限特性 → 应用层 AppService 编排用例/事务/副作用（命令式外壳）→ 领域层 Domain 纯函数（核心规则）→ 基础设施 SqlSugar 仓储。
>
> **安全冻结**：重构前的 `XyServices.cs`/`XyEntities.cs`/`XyDtos.cs`/`XyEnums.cs` 以 `.legacy.cs` + `#if false` 编译级隔离保留于 `Entity/`、`Dto/`、`Enum/`、`Service/`，可随时查阅历史逻辑，不参与编译。
>
> 路由与端点在拆分后保持不变（7 个 AppService、103 条路由）；前端 API 对应模块化为 `Web/src/api/xinyi/modules/*.ts` + barrel。

#### 5.4.1 单文件职责与体量红线（DRY + SOLID 治理规则，v2.1 新增）

> **规范意图**：物理拆分成 7 个 AppService 只是"按上下文"拆分，并未约束"单个 AppService 内部体量"。随着用例增多，个别应用服务已重新膨胀，违背 SRP（单一职责）与可维护性。特此确立单文件红线，作为代码评审与工程化验收的硬门槛。

**红线（Definition of Done 级约束）**：

1. **AppService 单文件 ≤ 600 行**（软阈值），**> 1000 行必须拆分**（硬阈值）。拆分优先采用 **`partial class` 按业务能力切文件**（如 `ClientAppService.Session.cs` / `.Consent.cs` / `.Scale.cs`），**保持类名、DI 构造、路由与端点完全不变**（不触发 API 重新生成、不违反"删除/重命名端点须审批"）。
2. **纯计算/编排逻辑下沉**：AppService 内的确定性规则（难度推荐、结算、校验）应抽为 `Domain/` 纯函数或 `internal` 协作者，AppService 只保留"查库→调纯函数→写库"的命令式外壳。
3. **DTO 一文件一类型**：每个 Input/Output DTO 独立成文件，置于对应上下文 `Dtos/` 目录（现状已达标，`*Dtos.cs` 仅作命名空间占位/共享小类型，禁止回退为巨型 DTO 聚合文件）。
4. **Entity 一文件一聚合根/实体**：现状已按 `Entities/Xy*.cs` 一实体一文件（达标），新增实体沿用此约定。

**当前代码事实（2026-07 扫描，作为拆分待办的依据）**：

| 文件 | 行数 | 状态 | 处置 |
| --- | --- | --- | --- |
| `ParticipantManagement/Services/ResearchAppService.cs` | **1282** | 超硬阈值 | 必须 `partial` 拆分（见 plan 3.6B） |
| `Training/Services/ClientAppService.cs` | **1202** | 超硬阈值 | 必须 `partial` 拆分（见 plan 3.6B） |
| `SchoolManagement/Services/SchoolAppService.cs` | 906 | 逼近阈值 | 建议拆分，观察 |
| `Training/Services/TeacherAppService.cs` | 553 | 达标 | 维持 |
| 其余 AppService / DTO / Entity | ≤ 483 | 达标 | 维持 |

> **说明**：DTO 现状已是"一文件一类型"（`Dtos/` 下 60+ 个独立 DTO 文件，`*Dtos.cs` 均 ≤ 24 行），符合 DRY + SOLID，本轮不需要改造，仅需在新增时坚持约定。

---

## 6. 登录与账号分配设计

### 6.1 取消 C 端注册

首期 C 端不提供：

* 注册入口。
* 手机号注册。
* 邮箱注册。
* 微信绑定。
* 学号自助绑定。
* 邀请码自助入组。
* 自助选择学校/班级。
* 自助选择研究项目。

### 6.2 登录页设计

学生端登录页只保留：

```text
账号
密码
验证码，按系统安全要求决定是否开启
忘记密码，提交给管理员处理
项目说明
隐私政策
知情同意预览
联系项目组
```

### 6.3 后台账号分配流程

```mermaid
flowchart TD
    A["管理员导入/创建学生账号"] --> B["生成SysUser账号"]
    B --> C["创建XyParticipant被试档案"]
    C --> D["关联学校/班级/项目"]
    D --> E["分配训练计划"]
    E --> F["分配测评计划"]
    F --> G["生成初始密码"]
    G --> H["发放账号给学生"]
    H --> I["学生首次登录"]
    I --> J["强制修改密码，可选"]
    J --> K["完成知情同意"]
    K --> L["进入正式流程"]
```

### 6.4 账号数据结构

后台账号应由两层组成：

| 层     | 表             | 作用                      |
| ----- | ------------- | ----------------------- |
| 系统账号层 | SysUser       | 登录、权限、菜单、角色、状态          |
| 研究被试层 | XyParticipant | 被试编号、学校班级、RCT分组、测评与训练数据 |

两者关系：

```text
SysUser.Id 1:1 XyParticipant.UserId
```

### 6.5 账号状态

学生账号状态建议包括：

| 状态    | 说明            |
| ----- | ------------- |
| 未启用   | 后台已创建，但暂不允许登录 |
| 待首次登录 | 账号已发放，尚未登录    |
| 待知情同意 | 已登录，但未签署同意    |
| 待基线测评 | 已同意，但未完成 T0   |
| 训练中   | 正常训练          |
| 暂停训练  | 因风险、请假、研究安排暂停 |
| 已退出   | 用户退出研究        |
| 已失访   | 长期未完成任务       |
| 已完成   | 完成全部训练与随访     |
| 已冻结   | 管理员冻结账号       |

---

## 7. C 端 PC Web 学生系统

### 7.1 C 端总导航

```text
心忆轻训学生端
├── 今日任务
├── 训练中心
│   ├── 记忆刷新星球
│   ├── 注意力打卡
│   ├── 空间导航
│   ├── 数字倒背
│   ├── 情绪日志
│   └── 呼吸休息
├── 测评中心
│   ├── 基线测评 T0
│   ├── 每周小测
│   ├── 中测 T1
│   ├── 后测 T2
│   ├── 随访 T3
│   └── 训练体验反馈
├── 我的成长
│   ├── 星尘积分
│   ├── 勋章墙
│   ├── 等级进度
│   ├── 连续训练
│   └── 匿名排行榜
├── 个人报告
│   ├── 训练趋势
│   ├── 专注表现
│   ├── 工作记忆表现
│   ├── 情绪趋势
│   └── 阶段总结
├── 消息中心
├── 知情同意
├── 帮助与支持
└── 个人数据管理
```

### 7.2 学生端首页：今日任务

#### 页面目标

学生登录后不需要理解复杂后台结构，只需要知道“今天该做什么”。

#### 页面模块

```text
今日任务页
├── 今日状态卡
│   ├── 今日训练是否完成
│   ├── 本周完成进度
│   ├── 当前星尘
│   ├── 当前阶段：T0/训练期/T1/T2/T3
│   └── 温和提醒
├── 今日任务列表
│   ├── 训练任务
│   ├── 情绪日志
│   ├── 周测/阶段测评
│   └── 未完成事项
├── 一键开始
├── 最近训练趋势
├── 我的星球
├── 消息提醒
└── 帮助入口
```

#### 状态逻辑

| 状态      | 首页展示           |
| ------- | -------------- |
| 未签署知情同意 | 只显示同意流程，不显示训练  |
| 未完成设备检测 | 提示先完成设备检测      |
| 未完成基线测评 | 提示完成 T0        |
| 今日未训练   | 显示“一键开始今日训练”   |
| 今日已训练   | 显示结果和星尘反馈      |
| 有风险休息建议 | 显示休息建议，暂停高负荷训练 |
| 项目已完成   | 显示阶段总结和随访任务    |

---

## 8. 知情同意设计

### 8.1 知情同意强制流程

学生首次登录后，必须先完成知情同意，否则不能进入正式训练。

```text
首次登录
→ 查看项目说明
→ 查看训练内容
→ 查看数据收集说明
→ 查看风险与退出权利
→ 勾选确认
→ 签署
→ 生成签署记录
→ 进入设备检测
```

### 8.2 知情同意内容

必须包含：

1. 项目目的。
2. 训练内容。
3. 测评内容。
4. 预计耗时。
5. 可能收益。
6. 可能不适。
7. 数据采集范围。
8. 数据使用范围。
9. 谁能看到数据。
10. 如何退出。
11. 如何申请删除数据。
12. 联系方式。
13. 未成年人授权说明。
14. 非医疗诊断声明。

### 8.3 未成年人处理

首期如果不做家长 H5 在线签署，可以采用后台录入方式：

```text
线下收集家长/监护人授权
→ 管理员上传授权文件
→ 后台标记监护人同意
→ 学生账号允许进入
```

后续再拓展移动 H5 家长签署。

### 8.4 知情同意状态

| 状态        | 说明            |
| --------- | ------------- |
| 未签署       | 禁止训练          |
| 已签署       | 可进入流程         |
| 已撤回       | 停止训练，进入数据处理流程 |
| 版本过期      | 强制重新签署        |
| 未成年人待家长同意 | 禁止训练          |
| 管理员确认线下授权 | 可进入流程         |

---

## 9. 设备检测设计

PC Web 训练对浏览器和输入环境依赖更强，设备检测必须作为正式训练前置步骤。

### 9.1 检测项

| 检测项   | 内容                            | 不通过处理       |
| ----- | ----------------------------- | ----------- |
| 浏览器   | Chrome/Edge/Firefox/Safari 版本 | 提示使用推荐浏览器   |
| 屏幕    | 分辨率、缩放比例、可视区域                 | 提示调整窗口      |
| 全屏    | 是否支持全屏 API                    | 不支持则降级并标记   |
| 键盘    | 空格、J/K、方向键、数字键                | 进入键盘校准      |
| 鼠标    | 点击响应                          | 用于空间任务备用输入  |
| 音频    | 数字倒背播放检测                      | 失败则切换视觉数字模式 |
| 网络    | 延迟、上传成功率                      | 开启本地缓存补传    |
| 页面可见性 | 切屏/失焦检测                       | 不支持则标记低可信   |
| 性能    | FPS、主线程卡顿                     | 降低动画复杂度     |
| 本地存储  | IndexedDB/localStorage        | 不支持则禁用离线缓存  |

### 9.2 设备检测结果

```text
适合正式训练
可训练但降级
不建议正式训练
```

### 9.3 设备检测数据

每次正式训练前记录：

* 浏览器类型。
* 浏览器版本。
* 操作系统。
* 屏幕分辨率。
* DPR。
* 缩放比例。
* 是否全屏。
* 输入方式。
* 网络延迟。
* 音频状态。
* 帧率估计。
* 检测时间。
* 设备检测结论。

---

## 10. PC Web 训练引擎

### 10.1 训练引擎目标

训练引擎不是普通 Vue 页面，而是独立的实验运行时，负责：

* 任务加载。
* 刺激呈现。
* Trial 调度。
* 键盘响应。
* 鼠标响应。
* 反应时记录。
* 难度调整。
* 切屏检测。
* 全屏管理。
* 中断恢复。
* 本地缓存。
* 数据上传。
* 训练反馈。
* 异常 Trial 标记。

### 10.2 训练引擎目录

```text
Web/src/training-engine/
├── core/
│   ├── clock.ts
│   ├── scheduler.ts
│   ├── trial-runner.ts
│   ├── adaptive.ts
│   ├── scoring.ts
│   ├── randomizer.ts
│   └── quality-control.ts
├── runtime/
│   ├── fullscreen.ts
│   ├── visibility.ts
│   ├── keyboard.ts
│   ├── pointer.ts
│   ├── audio.ts
│   ├── worker.ts
│   ├── cache.ts
│   └── uploader.ts
├── tasks/
│   ├── nback/
│   ├── emotional-stroop/
│   ├── spatial-span/
│   ├── digit-backward/
│   └── emotion-log/
├── components/
│   ├── TrainingShell.vue
│   ├── InstructionPanel.vue
│   ├── Countdown.vue
│   ├── FixationCross.vue
│   ├── StimulusStage.vue
│   ├── ResponseHint.vue
│   ├── BreakScreen.vue
│   └── FeedbackPanel.vue
└── types/
    ├── task.ts
    ├── session.ts
    ├── trial.ts
    └── response.ts
```

### 10.3 训练生命周期

```mermaid
flowchart TD
    A["进入训练"] --> B["检查登录态"]
    B --> C["检查知情同意"]
    C --> D["检查设备"]
    D --> E["加载训练计划"]
    E --> F["加载任务配置"]
    F --> G["加载刺激材料"]
    G --> H["进入全屏"]
    H --> I["练习Trial"]
    I --> J["正式训练"]
    J --> K["Trial循环"]
    K --> L["生成Session摘要"]
    L --> M["本地缓存"]
    M --> N["上传数据"]
    N --> O["更新星尘/报告"]
    O --> P["返回今日任务"]
```

### 10.4 Trial 状态机

```text
INIT
→ PRELOAD
→ INSTRUCTION
→ COUNTDOWN
→ FIXATION
→ STIMULUS_ON
→ RESPONSE_WINDOW
→ FEEDBACK
→ INTER_TRIAL_INTERVAL
→ BREAK_CHECK
→ NEXT_TRIAL
→ FINISHED
→ UPLOADED
```

### 10.5 训练质量控制

每个 Trial 记录：

| 字段                   | 说明       |
| -------------------- | -------- |
| scheduled_show_time  | 计划呈现时间   |
| actual_show_time     | 实际呈现时间   |
| timing_error_ms      | 呈现误差     |
| response_time        | 用户响应时间   |
| reaction_time_ms     | 反应时      |
| key_pressed          | 按键       |
| is_correct           | 是否正确     |
| is_timeout           | 是否超时     |
| is_focus_lost        | 是否失焦     |
| is_visibility_hidden | 是否切屏     |
| is_fullscreen_exit   | 是否退出全屏   |
| is_long_frame        | 是否出现长帧   |
| is_valid_trial       | 是否纳入有效分析 |
| invalid_reason       | 无效原因     |

### 10.6 Web 训练精度原则

PC Web 可用于首发训练，但要诚实记录浏览器环境的限制：

1. 不声称浏览器计时等同专业实验软件。
2. 每个 Trial 记录计划时间和实际时间。
3. 切屏、失焦、卡顿、退出全屏要标记。
4. 反应时异常值要保留原始值，并在分析层标记。
5. 正式统计时可按规则筛除无效 Trial。
6. 报告中说明 Web 环境和质量控制方法。

### 10.7 训练引擎高级质控规范（V1.1 建设中）

在 10.5/10.6 基线质控（`performance.now` 计时、rAF 调度、切屏/失焦/退全屏/长帧标记、IndexedDB 断点补传【已落地】）之上，正式运营版必须补齐四项高级质控能力：

#### 10.7.1 视角一致性校准（虚拟银行卡校准法）

* 设备检测流程新增“物理尺寸校准”步骤：屏幕绘制一个可拖拽缩放的矩形，用户以一张标准尺寸卡片（银行卡/校园卡，85.60mm × 53.98mm，ISO/IEC 7810 ID-1）贴屏对齐。
* 由对齐后的像素宽度计算 `pixelsPerMm = rectWidthPx / 85.6`，连同 `devicePixelRatio` 写入设备检测快照。
* N-back/空间导航刺激物按物理毫米动态换算像素渲染，保证跨设备视角度一致。
* 校准结果缓存于被试档案；显示器分辨率或 DPR 变化超过 5% 时强制重新校准。
* 未校准允许训练但 Session 标记 `calibration=none`，分析层可分组处理。

#### 10.7.2 Web Audio 数字倒背精确播放

* 数字倒背音频禁止使用 HTML5 `<audio>` 直接播放；必须 `AudioContext` + 预解码 `AudioBuffer` + `bufferSource.start(time)` 样本级调度。
* 通过 `AudioContext.outputLatency`（不支持时回退 `baseLatency`）预估硬件输出延迟并写入 Trial 遥测。
* 无音频资源时回退 `speechSynthesis`（TTS）并标记 `audioMode=tts`；音频初始化失败自动切换视觉数字模式并标记 `audioMode=visual`。

#### 10.7.3 Trial 上报防篡改（AES-GCM + HMAC）

* Session 上报报文附加完整性签名：前端使用 Web Crypto API 以“会话密钥”对 `trials` 载荷计算 HMAC-SHA256；会话密钥由后端 `session/start` 返回的一次性 `sessionToken` 派生（HKDF）。
* 敏感载荷（情绪日志文本）在传输层 TLS 之上可选 AES-GCM 加密封装。
* 后端在 `UploadSession` 入口用同一 `sessionToken` 重算 HMAC，签名不匹配即 Fail Fast 拒收并落审计（`TrialIntegrityViolation`）。
* 防篡改属于纵深防御：签名校验失败不误伤断点补传（补传报文使用缓存时的原始签名）。

#### 10.7.4 对象池 Zero-Allocation

* Session `INIT` 阶段一次性预分配全部 Trial 记录对象与复用的结果缓冲，Trial 循环内只做属性赋值，禁止 `map/filter/解构` 产生临时对象。
* 目标：Trial 循环期 GC 触发次数为 0（Chrome DevTools Performance 面板验证），长帧率（>33.3ms）≤ 2%。

---

## 10A. HRV 生理数据接入规范（V1.1 选配模块 · 手工填入优先）

> 申报书 WP3 要求“随机抽取 20 名被试佩戴 Polar H10 监测 HRV 生理唤醒”。HRV 属**选配子研究模块**：仅对抽样被试开启，不作为全体被试的门控条件。
>
> **v2.1 范式反转（关键决策）**：当前无法实现设备（Polar H10 等）与浏览器的稳定直连（Web Bluetooth 兼容性差、需 HTTPS+用户手势+配对、跨设备一致性无法保证），故 **HRV 数据接入以“WEB 手工填入”为唯一首期通道（P1）**，把接入复杂度降到最低；设备直连（蓝牙/串口/厂商 SDK）整体降级为**远期实验通道（P3）**，规范冻结但不在 V1.1 实现。

### 10A.1 采集通道（按优先级）

| 优先级 | 通道 | 技术形态 | 状态 |
| --- | --- | --- | --- |
| **P1（首期唯一）** | **WEB 手工填入** | 研究员在科研端表单**直接粘贴 RR 间期序列**（逗号/空格/换行分隔的毫秒数），或**直接录入已在外部算好的时域指标**（MeanHR/SDNN/RMSSD/pNN50）。系统即时用纯函数复算并回显。 | ✅ V1.1 落地 |
| P2（兜底增强） | 文件导入 | 上传 Polar Flow / Kubios 等导出的 RR 序列 `.txt`/`.csv`，前端解析为数值数组后走同一手工填入通道。 | 规范冻结，随手工填入一并可选 |
| **P3（远期实验）** | 设备直连 | Web Bluetooth 直连 Polar H10（心率服务 `0x180D` / 特征 `0x2A37` 解析 RR-Interval），或原生 App 桥接。**当前不实现**。 | 冻结待排期，不阻塞 V1.1 |

> 手工填入的两种录入形态：
> 1. **原始 RR 序列**（推荐，可审计）：录入后由 `XyHrvMetrics` 纯函数**后端复算**所有指标并落库，`capture_source=manual_rr`。
> 2. **仅指标**（应急，外部已算好）：直接录入四项时域指标，`rr_intervals_json` 置空，`capture_source=manual_metric`，`artifact_ratio` 记为 `null`（无原始序列不可复算）。

### 10A.2 指标与计算（前后端同构纯函数）

* RR 间期单位统一为**毫秒**；若来源为 Polar 1/1024s 计数，由录入者换算后填入（表单标注单位，避免歧义）。
* 纯函数核心计算时域指标：`MeanHR`（60000/mean(RR)）、`SDNN`、`RMSSD`、`pNN50`。
* 伪迹剔除（Artifact Rejection）：RR `<300ms` 或 `>2000ms`、或相邻 RR 差值 `>20%` 者剔除，并记录 `artifact_ratio`（剔除数/总数）。
* 计算逻辑**前后端同构**：前端 `training-engine/core/hrv-metrics.ts` 用于录入即时预览，后端 `Domain/XyHrvMetrics.cs` 为**归档权威口径**（以后端为准，前端仅预览）。
* HF/LF 等频域指标涉及重采样与 FFT，**首期不做**（YAGNI），规范预留字段但不实现。

### 10A.3 数据模型与权限

* 新增追加型表 `xy_hrv_record`（`EntityBaseId`，不软删、不物理删）：`participant_id`、`session_id`（可空，静息基线为空）、`phase`（rest/training）、`rr_intervals_json`（仅 RR 通道有值）、`mean_hr`、`sdnn`、`rmssd`、`pnn50`、`artifact_ratio`（可空）、`sample_count`、`capture_source`（manual_rr/manual_metric/import/bluetooth）、`device_model`（可空）、`capture_time`、`entered_by_user_id`（录入人，审计用）、`note`。
* HRV 属敏感生理数据：**学生端仅可见“已记录/未记录”状态**（非诊断化，不展示任何数值结论）；**教师端不可见**；科研端脱敏可见聚合指标，原始 `rr_intervals_json` 仅 `RawResearchData` 角色可导出，导出走既有审批链（`xy_export_job`）。
* 知情同意书 HRV 附加条款版本化：未签署 HRV 附加同意的被试不得录入其 HRV 记录（后端 Fail Fast 拒绝并审计）。
* 每次录入写 `xy_audit_event`（`Action=HrvRecordEntered`），记录录入人与被试编号（脱敏）。

### 10A.4 非诊断化红线

HRV 指标不得向学生输出任何“自主神经失调/交感张力异常/焦虑水平”等临床结论，学生端仅允许展示“本次记录完成，感谢参与”。科研端展示指标须标注“仅供研究分析，非诊断依据”。

---

## 10B. 学术深化路线（规范冻结 · 分期落地）

> 本节最初依据 `docs/profession-2.md` 与 `docs/profession-3.md` 提出的学术补丁形成；两份源文件当前不在工作区，现行要求只以本节已冻结条目为准。核心方法论一句话：**用 S-REF/MCT 解释焦虑为何被维持；用 WMT+ABM 定义干预靶点；用 EMA/JITAI 捕捉真实波动；用 CEQ/主动 sham 对照排除期望效应；用心理测量学证明量表可靠；用 SDT 防止游戏化反噬；用 CONSORT-EHEALTH/TIDieR 保证可发表。**
>
> 为遵循 **YAGNI**，只有 `10B.8` 明确标记为 V1.1 落代码的条目可以进入当前实现；其余内容仅冻结限界上下文、数据落点、优先级与验收口径，待研究需求触发后再按 SDD 流程逐项落地。
>
> **表述红线（防 WMT 神化）**：全项目对外表述统一采用假设句式——“短时高频自适应工作记忆训练，**可能通过**提升注意控制与元认知监控，改善亚临床焦虑学生在学业压力下的认知负荷管理能力；其情绪获益**需经 RCT、主动等效对照、期望效应控制与多时点追踪进一步验证**。”严禁“训练大脑就能治焦虑”的过强因果结论。

### 10B.1 补丁总览（按优先级）

| # | 补丁 | 限界上下文 | 落点 | 优先级 |
| --- | --- | --- | --- | --- |
| A | S-REF / MCT / CAS 元认知信念测量与反馈 | `ScaleAssessment` + `Training` | 新增 MCQ-30/MCQ-C 精简量表；`XyFeedbackGenerator` 增加元认知重构话术 | **P0（理论闭环）** |
| B | WMT 远迁移争议 + sham 主动对照升级 | `Research` + `Training` | 主动对照从“科普阅读”升级为“同界面/同时长/同反馈的低负荷中性 sham 训练”（`taskType=6` 语义强化） | **P0（方法学）** |
| C | 心理测量学：信效度、测量不变性、自编量表全流程 | `ScaleAssessment` + `Research` | SWMB-S 走 CVI→EFA→CFA→信度(α/ω)→聚合区分效度→测量不变性→分层常模；导出支持 RCI/MCID | **P0（可发表）** |
| D | 非诊断化 + 风险分层 + stepped care 转介 | `RiskManagement` + `Training` | 分级照护（自助/教师关注/心理中心转介）+ 不良事件监测 + 转介协议 | **P0（上线底线）** |
| E | ABM 注意偏向修正（改良 Dot-Probe / Visual Search） | `Training` | 新增 `taskType=7` 点探测任务（与 `#9 ControlReading` 同属新任务型扩展），定位“与 WMT 联合靶向、待验证” | P1 |
| F | EMA / JITAI / AR(1) 时序风险动力学 | `RiskManagement` | 情绪日志时序自回归残差纯函数 `XyAffectiveDynamics`（情绪惯性 ρ、变异性、个体内基线偏移） | P1 |
| G | CEQ / TEX-Q 期望等效性控制 | `ScaleAssessment` + `Research` | T0.5 时点新增 CEQ 量表；分析层作协变量（ANCOVA/LMM） | P1 |
| H | SDT 内驱防御（防过度理由效应） | `Operation` | 从“积分弹窗”过渡到“脑力成长雷达图/稳定性曲线”；皮肤主题自主选择；streak repair 恢复训练 | P1 |
| I | 发展阶段分层（14–22 岁） | `SchoolManagement` + `Training` + `RiskManagement` | 按初中/高中/大学低/大学高分层配置刺激词库、训练负荷、反馈文案、风险阈值 | P1 |
| J | CONSORT-EHEALTH / TIDieR 报告规范 | `Research`（文档产物） | 导出/结项材料按数字健康 RCT 报告；干预成分/剂量/材料可复制 | P1 |
| K | 实施科学 RE-AIM / CFIR / COM-B / TDF | `Operation` + `Research`（文档产物） | 面向学校推广的可及性、采纳、依从、维持评估 | P2 |
| L | 计算精神病学拔高（数字表型 / 潜增长 / MRT / 因果中介） | `Research`（科研包装） | digital phenotyping、LGM/GMM、micro-randomized trial、causal mediation | P2 |

### 10B.2 补丁 A：S-REF/MCT/CAS 元认知（P0，理论闭环）

* **规范**：核心假设链“工作记忆↑→元认知监控↑→焦虑↓”须由 Wells 的自我调节执行功能模型（S-REF）与元认知疗法（MCT）支撑。焦虑维持的机制核心是认知注意综合征（CAS：反复担忧、反刍、威胁监控、无效应对）；单纯 N-back 仅扩大“认知缓存”，若“担忧有用/我必须控制想法”等元认知信念不变，新增资源仍会被反刍占满。
* **落点**：`ScaleAssessment` 引入 MCQ-30/MCQ-C 精简变体（测“积极/消极元认知信念”，而非只测焦虑强度），复用既有量表引擎（`xy_scale`/`xy_scale_question`/`xy_scale_option`，**无需新表**，仅追加量表种子）；`Training` 的 `XyFeedbackGenerator` 增加**纯函数** `MetacognitiveRestructuring(...)` 分支（仍受 `ForbiddenTerms` 非诊断化红线约束）；detached mindfulness / 注意训练技术转化为非治疗化的“注意脱钩练习”。
* **非诊断化红线**：元认知反馈只描述“注意切换/放下无效担忧的能力更稳定”，禁止出现“你的焦虑降低/你有反刍障碍”等结论；文案须通过 `XyFeedbackGenerator.IsCompliant` 静态校验。
* **表述红线**：MCQ-C 得分对外称“元认知信念倾向”，非“元认知障碍程度”；不向学生展示分数结论。
* **验收**：MCQ-C 精简量表可配置发放；训练后反馈至少含 1 条元认知重构文案（示例：“你识别并切换注意的能力更稳定了”，而非“你的焦虑降低了”）。
* **落地（V1.1，P0）**：完整可运行代码见 `xinyi_implementation_plan.md` `3.6A.6.2`（`XyFeedbackGenerator.MetacognitiveRestructuring` 纯函数增量 + MCQ-C 量表种子）。

### 10B.3 补丁 B：WMT 远迁移争议 + sham 主动对照升级（P0，方法学）

* **规范**：WMT 近迁移稳、远迁移（情绪/学业/症状）争议大；主动对照仅“科普阅读”易被识破，产生治疗可信度/期望差。须正面回应认知训练安慰剂争议。
* **落点**：主动对照（`taskType=6` `ControlReading`）语义从“阅读文章”升级为 **sham cognitive training**——相同界面、相同时长、相同积分反馈的低负荷、中性刺激训练（缺核心机制剂量）；`Research` 记录并分析 near/far transfer、dose-response、responder analysis（高/低/无响应）。
* **验收**：对照组“像一个训练”；分析报告含剂量-效应与响应者分层。

### 10B.4 补丁 C：心理测量学（P0，可发表）

* **规范**：不能只报 Cronbach's α。自编 SWMB-S 必须走完整测量学流程；多时点/多人群比较须验证测量不变性；个体改善用 RCI/MCID 判断实际意义。
* **落点**：`ScaleAssessment` 量表元数据支持维度/反向计分；`Research` 导出支持 α/ω、EFA/CFA 输入宽表、测量不变性分组（中学/大学、男女、T0/T2）、RCI/MCID 计算。自编量表流程：`访谈生成题库 → 专家内容效度 CVI → 小样本预测 → EFA → CFA → 信度 → 聚合/区分效度 → 测量不变性 → 分层常模`。
* **验收**：SWMB-S 有完整测量学证据链文档；导出数据满足信效度与不变性分析所需字段。

### 10B.5 补丁 D：非诊断化 + 风险分层 + stepped care 转介（P0，上线底线）

* **规范**：定位“亚临床焦虑”，C 端反馈严禁诊断化标签；真实上线到学校，风险分层比训练模块更重要。教师端不承担临床诊断责任。
* **落点**：`RiskManagement` 建立 stepped care 分级照护（自助训练 → 教师关注 → 心理中心转介）；引入 risk formulation（看风险组合而非单一分数）、adverse event monitoring（训练后焦虑升高/挫败/睡眠变差记录）、referral protocol（哪些情况必须转人工）、school counselor workflow。既有 `XyRiskAssessment.SuggestedAction`（非诊断化建议）与红/橙/黄/绿分级为此地基。
* **验收**：预警可路由到对应照护层级；转介动作有审计；C 端文案通过非诊断化静态扫描（`3.8.6`）。

### 10B.6 补丁 E（ABM，P1）与补丁 F（EMA/JITAI/AR(1)，P1）

* **补丁 E（ABM，P1）**：改良 Dot-Probe 点探测作为 `taskType=7` 引入干预矩阵，Visual Search 作为更游戏化变体；与 `#9 ControlReading` 一起走“新增训练任务型”扩展流程（新增前端运行时 + 路由 + 菜单 + Session 语义）。**定位为“与 WMT 联合靶向、待 RCT 验证的认知偏向干预模块”，不写“必然有效”**。
  - **落点**：新增前端任务运行时 `Web/src/training-engine/tasks/dot-probe/index.ts`，复用既有 `TrialRunner`/`clock.performance.now()`/质控与上报管线；后端复用 `xy_training_task`（`TaskType=7`）+ `xy_training_trial`（Trial 附加 `probe_congruent` 探针一致性字段进 `ExtJson`），**无需新表**。
  - **非诊断化红线**：ABM 任务不向学生解释“威胁注意偏向”等机制标签，仅呈现“注意小游戏”；不输出偏向分数结论。
  - **表述红线**：ABM 效果统一表述为“可能通过训练威胁脱离改善注意控制，需 RCT 验证”，不写“修正焦虑偏向 = 降低焦虑”。
  - **落地（V1.1，P1）**：可运行前端任务骨架见 `xinyi_implementation_plan.md` `3.6A.6.3`。
* **补丁 F（EMA/JITAI/AR(1)，P1）**：新增**纯函数** `Domain/XyAffectiveDynamics.cs`，输入情绪日志时间序列 `Y_t`，输出情绪惯性（一阶自相关 ρ，AR(1)：$Y_t = \mu + \rho Y_{t-1} + \varepsilon_t$）、情绪变异性（rolling SD）、不稳定性（MSSD/RMSSD）、个体内基线偏移（within-person baseline offset）；风险模型从“分数>阈值”升级为“个体基线偏移 + 情绪惯性升高 + 训练中断 + 反应时波动恶化 → 分层预警”（JITAI tailoring variable）。EMA 须控制负担（随机少量题）。副作用（查历史、建预警）仍在 `RiskManagement` AppService，纯函数不查库。**首期不改现有静态规则（`XyRiskAssessment` 保持不变），新增为并联增强项**（两者取更高预警等级）。
  - **非诊断化红线**：AR(1) 指标仅供教师端/科研端内部分层与研究分析，**不向学生展示 ρ/变异性数值或任何“情绪不稳定”结论**。
  - **表述红线**：动态指标为“波动性观察”，非“情绪失调诊断”。
  - **落地（V1.1，P1）**：完整可运行代码（`XyAffectiveDynamics.cs` 纯函数 + 前端同构预览 + 单测 + `RiskManagement` 并联接线）见 `xinyi_implementation_plan.md` `3.6A.6.1`。

### 10B.7 补丁 G（CEQ，P1）· H（SDT，P1）· I（发展分层，P1）· J（报告规范，P1）· K/L（P2）

* **补丁 G（CEQ 期望等效，P1）**：`XyScaleTimePointEnum` 预留 `T0_5`（干预第一周末），对两组同发 CEQ/TEX-Q，分析作协变量（ANCOVA/LMM）剔除安慰剂效应；依赖 `#9 ControlReading` 进入 pilot。**落地（V1.1，P1）**：复用量表引擎，`T0_5` 时点 + CEQ 量表种子（6 题信念/期望二维度）见 `xinyi_implementation_plan.md` `3.6A.6.4`；`T0_5` 仅新增枚举值，不改现有时点调度语义。**非诊断化红线**：CEQ 属研究测量，不向学生反馈任何结论。
* **补丁 H（SDT 内驱防御，P1）**：`Operation` 游戏化从“外控奖赏”过渡到“内在需求满足”——① 胜任感：减少“+100 积分”机械弹窗，改展示“脑力成长雷达图/反应时抖动收敛曲线”（复用既有 `growth` 数据，前端呈现层改造，低风险）；② 自主感：满足同等认知负荷算法前提下允许自选刺激皮肤主题（字符/植物/星体/纯色块），由任务 `ParamsJson` 驱动；③ 排行榜默认关闭或仅匿名小组进度（防评价焦虑）；④ 连续打卡改“streak repair 恢复训练”（防失败羞耻）；⑤ 任务失败加关怀降级。**注意**：星尘衰减（损失厌恶）与 SDT 内驱存在张力，RCT 结束后应可一键切换“弱外部奖赏”模式，防止断崖式塌陷（Relapse）。
* **补丁 I（发展阶段分层，P1）**：不写“青少年”笼统人群，按 `初中/高中/大学低年级/大学高年级` 分层配置刺激词库、训练负荷、反馈文案、风险阈值；初中侧重监护人同意与教师端，高中侧重考试/排名威胁词，大学侧重自主选择与就业压力语料。落 `SchoolManagement`（年级/学段字段）+ `Training`（词库/负荷配置）+ `RiskManagement`（阈值分层）。
* **补丁 J（CONSORT-EHEALTH / TIDieR，P1）**：RCT 结果论文与结项材料按数字健康 RCT 报告规范（CONSORT-EHEALTH）撰写；干预成分/剂量/材料/流程按 TIDieR 可复制描述。属**文档产物**，不改代码。
* **补丁 K（实施科学，P2）**：面向学校推广用 RE-AIM（覆盖/效果/采纳/实施/维持）、CFIR（是否愿采纳）、COM-B/TDF（学生为何不训练）评估；Acceptability/Feasibility/Appropriateness 试点前测。
* **补丁 L（计算精神病学拔高，P2）**：digital phenotyping（训练频率/反应时波动/失焦/情绪日志）、latent growth model、growth mixture model、dynamic SEM、micro-randomized trial、causal mediation（验证 WMT 是否经元认知影响焦虑）。面向高级科研包装，非首期。

### 10B.8 学术补丁 → 技术计划落地映射（SDD 可追溯性收口）

> **意图**：SDD 要求规范可被技术计划与代码追溯。下表把每条学术补丁映射到 `xinyi_implementation_plan.md` 的落地形态，并**显式区分“V1.1 落代码”与“规范冻结·YAGNI 不提前实现”**，防止把远期研究补丁误当首期工程任务。

| 补丁 | 优先级 | 落地形态（V1.1） | 是否落代码 | 计划出处 |
| --- | :--: | --- | :--: | --- |
| A S-REF/MCT 元认知 | P0 | `XyFeedbackGenerator.MetacognitiveRestructuring` 纯函数 + MCQ-C 量表种子（复用量表引擎，无新表） | ✅ 落代码 | `3.6A.6.2` |
| B WMT 远迁移 + sham 主动对照 | P0 | 主动对照语义规范 + 分析口径（near/far transfer、dose-response、responder），依赖 `#9 ControlReading` 全栈 | 📋 规范 + 依赖 G6 | `BLUE.MD 27A-G6` |
| C 心理测量学（信效度/测量不变性/RCI） | P0 | `Domain/XyPsychometrics`（α/RCI/MCID）+ 科研 DTO/导出宽表标注；EFA/CFA/测量不变性仍在 R/SPSS 侧 | ✅ 落代码（RCI/α；不变性仍离线） | `xinyi_implementation_plan` v2.8 / `3.12.5` |
| D 非诊断化 + 风险分层 + stepped care 转介 | P0 | 复用 `XyRiskAssessment` + 非诊断化静态扫描；分级照护路由规范 | 📋 规范（地基已落地） | `3.8.6` 静态扫描 |
| E ABM 点探测 | P1 | 前端任务运行时 `tasks/dot-probe/index.ts`（`taskType=7`，复用上报管线，无新表） | ✅ 落代码（前端骨架） | `3.6A.6.3` |
| F EMA/JITAI/AR(1) 情绪惯性 | P1 | `Domain/XyAffectiveDynamics.cs` 纯函数 + 前端同构预览 + 单测 + `RiskManagement` 并联接线 | ✅ 落代码 | `3.6A.6.1` |
| G CEQ/TEX-Q 期望等效 | P1 | `T0_5` 枚举 + CEQ 量表种子（复用量表引擎） | ✅ 落代码（种子 + 枚举） | `3.6A.6.4` |
| H SDT 内驱防御 | P1 | 前端呈现层改造（成长雷达图/皮肤主题）+ 星尘规则可开关（复用 `xy_point_rule`） | 📋 规范（呈现层迭代） | `3.6A.2 SDT 钩子` |
| I 发展阶段分层 | P1 | 学段字段 + 分层配置（词库/负荷/阈值），表驱动 | 📋 规范（配置驱动） | `BLUE.MD 10B.7-I` |
| J CONSORT-EHEALTH / TIDieR | P1 | `Domain/XyInterventionReportMeta` 配置驱动字段 + 导出水印元数据；结项/论文正文仍为文档产物 | ✅ 落代码（元数据）；正文文档 | `xinyi_implementation_plan` v2.8 / `3.12.5` |
| K 实施科学 RE-AIM/CFIR/COM-B | P2 | 文档产物（推广评估），不改代码 | ❌ 文档 | — |
| L 计算精神病学拔高 | P2 | 科研包装（数字表型/LGM/MRT/因果中介），不改代码 | ❌ 科研 | — |

> **YAGNI 边界（2026-07-10 更新）**：V1.1 已落代码：A/E/F/G 及 **C（RCI/α 纯函数+导出/科研标注）**、**J（TIDieR 元数据水印）**——均纯函数/配置驱动、不扩学生端、无新表。B/D 为“规范 + 既有地基”；H/I 为“配置/呈现层迭代”；K/L 为文档与科研产物。将 K/L 拉入首期工程仍须先回写本表评审。

---

## 11. 五类核心训练任务

### 11.1 记忆刷新星球：N-back

#### 目标

训练工作记忆刷新能力、持续注意和任务规则保持。

#### Web 交互

* 屏幕中央呈现星球/图标/字母/词语。
* 用户按键判断是否与前 n 个刺激相同。
* 默认按键：

  * J：匹配。
  * K：不匹配。
* 支持练习模式和正式模式。
* 正式训练默认全屏。

#### 参数

| 参数      | 建议                              |
| ------- | ------------------------------- |
| 初始难度    | 2-back                          |
| 难度范围    | 1-back 到 4-back，MVP 可先做到 3-back |
| Trial 数 | 20/40/60 可配置                    |
| 刺激呈现    | 500ms 起                         |
| 反应窗口    | 1500-2500ms                     |
| 间隔      | 500-1000ms                      |
| 反馈      | 正确轻反馈，错误低刺激反馈                   |
| 情绪材料    | 可配置开启，不默认强刺激                    |

#### 自适应规则

```text
连续若干 Trial 正确率 >= 80%：
    难度上调

连续若干 Trial 正确率 <= 50%：
    难度下调

当日压力/焦虑指标显著高于个人近7日水平：
    降低难度或减少情绪性刺激比例

连续挫败：
    插入呼吸休息
```

---

### 11.2 注意力打卡：情绪 Stroop

#### 目标

训练情绪性刺激下的干扰抑制能力。

#### Web 交互

* 屏幕中央呈现彩色词汇。
* 用户忽略词义，只判断颜色。
* 按键 1/2/3/4 或 J/K/L/;。
* 可使用中性词版本、学业压力词版本、社交压力词版本。

#### 风控要求

* 高威胁词不应默认对所有用户开放。
* 情绪材料需要后台审核。
* 高风险用户自动切换中性版本。
* 错误反馈不使用刺耳音效。
* 任务结束后提供短呼吸休息。

---

### 11.3 空间导航：视空间工作记忆

#### 目标

训练视空间路径保持与顺序回忆。

#### Web 交互

* 展示 3×3 或 4×4 网格。
* 系统依次点亮格子。
* 用户用鼠标点击或方向键复现路径。
* 难度随路径长度变化。

#### 参数

| 参数   | 建议            |
| ---- | ------------- |
| 初始网格 | 3×3           |
| 路径长度 | 3-8           |
| 呈现间隔 | 500-800ms     |
| 输入方式 | 鼠标优先，键盘备用     |
| 难度调整 | 连续正确升级，连续错误降级 |

---

### 11.4 数字倒背：语音环路训练

#### 目标

训练语音环路和倒序加工能力。

#### Web 交互

* 播放数字音频，或逐个显示数字。
* 用户输入倒序数字。
* 默认使用键盘数字输入。
* 可配置是否允许重听。

#### 技术要求

* 训练前必须音频检测。
* 音频失败自动切换视觉模式。
* 输入框必须防止输入法干扰。
* 记录是否重听。
* 记录音频加载失败与播放延迟。

---

### 11.5 情绪日志

#### 目标

低负担采集每日情绪与压力趋势，为训练调节和风险预警提供依据。

#### 交互

* Emoji 选择。
* 滑块评分。
* 可选一句话备注。
* 完成时间不超过 30 秒。
* 可跳过，但记录跳过。

#### 字段

* 今日心情。
* 今日压力。
* 今日专注感。
* 今日睡眠主观感受。
* 今日是否愿意训练。
* 可选备注。
* 是否触发风险词规则。

---

## 12. 测评中心

### 12.1 测评类型

| 测评 | 时点 | 作用 |
| --- | --- | --- |
| SAI-C 青少年亚临床焦虑量表 | T0 / T1 / T2 / T3 | 主要结局指标，焦虑水平变化 |
| 2-back 工作记忆测试 | T0 / T2 | 次要结局指标，认知刷新能力 |
| SWMB-S 训练体验量表 | 阶段后 | 产品迭代与用户体验评估 |
| 每周简版测评 | 每周 | 趋势监测 |
| T1 中测 | 第 6 周 | 阶段效果 |
| T2 后测 | 第 12 周 | 干预效果 |
| T3 随访 | 结束后 4 周 | 维持效果 |
| NASA-TLX | 可选 | 主观负荷评估 |

> SWMB-S（校园工作记忆微训练体验量表）为项目自创量表，16 题、四维度（认知负荷、情绪效用、使用意愿、社群归属），Cronbach's α ≥ 0.85，重测信度 ≥ 0.78。

### 12.2 测评流程

```text
测评说明
→ 逐题作答
→ 进度条
→ 暂存
→ 防漏答检查
→ 提交
→ 非诊断化反馈
→ 记录测评版本和时点
```

### 12.3 测评反馈原则

允许展示：

* “你已完成本次测评。”
* “近期压力感存在波动。”
* “建议保持规律训练和休息。”
* “如持续不适，可联系学校心理中心。”

禁止展示：

* “你患有焦虑症。”
* “系统诊断你有心理疾病。”
* “你必须治疗。”
* “你的情况很严重。”

---

## 13. 成长反馈系统

### 13.1 星尘积分

积分来源：

* 完成训练。
* 完成测评。
* 完成情绪日志。
* 连续训练。
* 完成阶段任务。
* 完成随访。
* 提交体验反馈。

积分规则由 `xy_point_rule` 表驱动（免发版），结算决策由纯函数 `Domain/XyDomain.cs · XyStardustPolicy` 生成【已落地】：

| 配置项   | 说明          | 落地方式 |
| ----- | ----------- | ----- |
| 每日上限  | 防止刷分        | 规则 `DailyTraining`（默认 10 分/日上限 10）【已落地】 |
| 星尘衰减  | 漏训 N 天恢复训练时按天扣减，单次封顶 | 规则 `StardustDecay`（默认 2 分/漏训日，单次最多扣 10；当日首次结算才扣，避免重复衰减）【已落地】 |
| 连续训练  | `CountCurrentStreak` 计算连续天数（昨日训练保留连续态） | 纯函数【已落地】 |
| 任务权重  | 不同任务积分不同    | 规则编码扩展（V1.1） |
| 兑换规则  | MVP 只做虚拟奖励 | 【已落地】 |
| 排行榜规则 | 只匿名展示       | 【已落地】 |

星尘结算不变量（函数式核心保证）：

1. 奖励与衰减在**一次决策**中给出（`TrainingRewardDecision`），应用层按决策写 `xy_point_ledger` 两条流水（正奖励 + 负衰减），杜绝分散扣分。
2. 当日已发放过奖励（`pointsAwardedToday > 0`）不再重复衰减。
3. 衰减只在“恢复训练”时结算，不做后台定时扣分，避免学生在未登录期间被静默扣成负资产。

### 13.2 勋章系统

勋章示例：

* 初次启航。
* 三日探索者。
* 一周守护者。
* 记忆星球领航员。
* 专注力修复师。
* 情绪观察者。
* 完成 T1。
* 完成 T2。
* 完成随访。
* 科研贡献者。

### 13.3 匿名排行榜

排行榜维度：

* 个人匿名榜。
* 班级榜。
* 小组榜。
* 连续训练榜。
* 进步榜。

隐私原则：

* 不展示真实姓名。
* 不展示焦虑得分。
* 不展示风险等级。
* 不展示敏感标签。
* 允许关闭个人展示。

---

## 14. 个人报告

### 14.1 报告定位

个人报告不是医疗报告，而是训练反馈和自我观察报告。

### 14.2 报告模块

```text
个人报告
├── 本周概览
├── 训练完成率
├── 工作记忆表现趋势
├── 专注稳定性
├── 情绪日志趋势
├── 星尘成长
├── 阶段总结
└── 温和建议
```

### 14.3 报告措辞

推荐：

* “你本周训练完成率为 80%。”
* “你的反应稳定性较上周有所提升。”
* “你在高负荷任务中更容易出现波动。”
* “建议在状态较好时完成训练。”
* “如果近期持续不适，可以联系学校心理中心。”

避免：

* “你的焦虑已被治愈。”
* “你存在心理疾病。”
* “你比同学更差。”
* “你必须完成训练，否则结果无效。”

---

## 15. 个人数据管理

### 15.1 学生可见数据

学生可以查看：

* 自己的训练记录摘要。
* 自己的成长反馈。
* 自己的测评完成状态。
* 自己签署过的知情同意。
* 自己的数据使用说明。
* 自己的数据导出/删除申请状态。

学生默认不查看：

* RCT 分组详情。
* 原始 Trial 全量数据。
* 教师标注。
* 风险算法细节。
* 研究员备注。
* 其他同学数据。

### 15.2 数据权利入口

学生端提供：

```text
我的数据
├── 查看授权状态
├── 查看知情同意记录
├── 申请导出个人数据
├── 申请删除个人数据
├── 申请退出研究
└── 联系项目组
```

### 15.3 数据申请流程

```mermaid
flowchart TD
    A["学生提交申请"] --> B["系统记录申请"]
    B --> C["项目负责人审核"]
    C --> D{"申请类型"}
    D -->|"导出"| E["生成脱敏个人数据包"]
    D -->|"删除"| F["进入数据删除/匿名化流程"]
    D -->|"退出"| G["停止训练计划"]
    E --> H["通知学生"]
    F --> H
    G --> H
```

---

## 16. B 端教师驾驶舱

### 16.1 教师首页

展示：

* 本校参与人数。
* 本班参与人数。
* 本周训练活跃率。
* 平均完成率。
* 需关注人数。
* 连续未训练人数。
* 本周测评完成率。
* 风险预警待处理数。

### 16.2 班级看板

模块：

```text
班级看板
├── 班级概览
├── 训练完成热力图
├── 训练趋势
├── 测评完成率
├── 群体压力趋势
├── 需关注名单
├── 未训练名单
├── 转介记录
└── 教师周报
```

### 16.3 学生详情

教师端默认看：

* 匿名编号。
* 训练完成情况。
* 最近是否活跃。
* 风险等级。
* 系统建议行动。
* 跟进记录。

敏感明细需要额外权限：

* 具体量表得分。
* 情绪日志文本。
* 危机表达。
* 家长或联系方式。
* 研究备注。

### 16.4 教师建议行动

系统建议必须非诊断化：

* “建议普通关怀。”
* “建议提醒其完成训练。”
* “建议观察一周。”
* “建议联系校心理中心进一步评估。”
* “建议启动学校既有危机流程。”

---

## 17. 科研 RCT 管理

### 17.1 研究项目管理

字段：

* 项目名称。
* 项目编号。
* PI。
* 项目负责人。
* 学校。
* 项目周期。
* 样本目标。
* 纳入标准。
* 排除标准。
* 干预周期。
* 测评时点。
* 伦理批件。
* 数据留存策略。
* 状态。

### 17.2 被试管理

字段：

* 被试编号。
* 用户账号 ID。
* 学校。
* 班级。
* 年级。
* 性别。
* 年龄段。
* 是否未成年人。
* 知情同意状态。
* 家长授权状态。
* 入组状态。
* 分组状态。
* 干预状态。
* 退出状态。
* 风险等级。

### 17.3 RCT 分组

流程：

```text
设定项目
→ 设定分组比例
→ 设定分层变量
→ 导入符合纳排标准的被试
→ 生成随机序列
→ 分配干预组/对照组
→ 锁定分组
→ 记录随机种子和操作者
```

### 17.4 主动对照组

对照组不应空白，应提供：

* 心理健康科普文章。
* 等时长阅读任务。
* 阅读确认。
* 每周简版测评。
* 与干预组相近的接触频率。

### 17.5 数据锁库

锁库流程：

```text
数据完整率检查
→ 异常 Trial 标记
→ 缺失数据标记
→ 研究负责人确认
→ PI 审批
→ 生成锁库版本
→ 生成哈希摘要
→ 后续分析基于锁库版本
```

锁库后：

* 原始数据不可改。
* 如需修改必须解锁审批。
* 解锁原因必须记录。
* 所有导出必须关联锁库版本。

---

## 18. 管理后台

### 18.1 学校管理

功能：

* 新增学校。
* 管理年级。
* 管理班级。
* 绑定心理教师。
* 绑定班主任/辅导员。
* 绑定试点项目。
* 上传合作/授权文件。
* 设置数据展示权限。

### 18.2 账号分配

功能：

* 单个创建学生账号。
* 批量导入学生账号。
* 批量生成初始密码。
* 批量重置密码。
* 批量启用/禁用。
* 批量关联项目。
* 批量关联班级。
* 批量生成被试编号。
* 导出账号发放表。

### 18.3 任务配置

配置：

* 训练任务。
* 刺激材料。
* 难度规则。
* 反馈动画。
* 积分规则。
* 训练计划。
* 训练频次。
* 休息规则。
* 异常判定规则。

### 18.4 量表配置

配置：

* 量表题目。
* 选项。
* 分值。
* 维度。
* 反向计分。
* 阈值。
* 时点。
* 版本。
* 是否启用。
* 是否强制完成。

### 18.5 内容配置

配置：

* 科普文章。
* 帮助中心。
* 项目说明。
* 知情同意模板。
* 隐私政策。
* 通知模板。
* 风险提示文案。
* 训练说明文案。

---

## 19. 风险预警与转介

### 19.1 预警来源

* 量表得分超过阈值（规则表 `xy_risk_rule.RuleJson`，策略引擎 `XyRiskRuleEngine` 解析，支持总分与按题条件 AND 组合）【已落地】。
* 得分连续上升（`XyRiskAssessment.AdjustForUpwardTrend`，连续 3 次上升自动升一级）【已落地】。
* 情绪日志风险词（纯函数 `XyEmotionRiskPolicy.Evaluate`：红色词表直升红色、橙色词表直升橙色，命中词随预警记录留痕）【已落地】。
* 训练表现突然下降。
* 连续未训练。
* 训练中多次挫败（`XyEmotionSafetyValve.ShouldInsertBreak`）。
* 教师人工标记。
* 学生主动求助。

### 19.2 预警等级

| 等级 | 含义     | 动作         |
| -- | ------ | ---------- |
| 绿色 | 正常     | 无动作        |
| 黄色 | 轻度关注   | 系统提醒或休息建议  |
| 橙色 | 需要教师查看 | 教师处理       |
| 红色 | 需要快速响应 | 启动学校既有危机流程 |

### 19.3 处理闭环

```mermaid
flowchart TD
    A["触发预警"] --> B["生成预警记录"]
    B --> C["通知心理教师/PI"]
    C --> D["查看触发原因"]
    D --> E["填写处理意见"]
    E --> F{"是否转介"}
    F -->|"否"| G["持续观察"]
    F -->|"是"| H["转介心理中心/辅导员/家长"]
    G --> I["设置复查时间"]
    H --> I
    I --> J["关闭或继续跟踪"]
```

---

## 20. 数据库核心表

### 20.1 表名前缀

建议统一使用：

```text
xy_
```

### 20.2 核心表

40 张业务表【已落地，DDL 见 `docs/xinyi/sql/xinyi_postgresql_schema.sql`】+ 1 张 V1.1 规划表：

```text
xy_school
xy_grade
xy_class
xy_project
xy_project_member
xy_participant
xy_account_batch
xy_consent_template
xy_consent_record
xy_guardian_consent
xy_scale
xy_scale_question
xy_scale_option              # 量表选项（V1.0 扩充）
xy_scale_response
xy_scale_answer
xy_training_task
xy_training_plan
xy_training_plan_item        # 训练计划条目（V1.0 扩充）
xy_stimulus_material
xy_training_session
xy_training_trial
xy_training_quality_event
xy_rct_group
xy_randomization_record
xy_control_content
xy_point_rule                # 星尘积分规则（表驱动，V1.0 扩充）
xy_point_ledger
xy_badge
xy_user_badge
xy_risk_rule
xy_risk_alert
xy_followup_record
xy_referral_record
xy_notification
xy_report
xy_export_job
xy_export_download_log       # 导出下载留痕（V1.0 扩充）
xy_data_request
xy_data_lock
xy_audit_event
xy_hrv_record                # HRV 生理记录（代码/DDL 已落地，真实库与浏览器未验收，见 10A）
```

> **导出用途隔离与受控下载加固（V1.1 安全修复，审阅报告 review-2）**
>
> * `xy_export_job` 新增不可变字段：`purpose`（`ResearchDeidentified`/`SubjectAccessRequest`）、`origin`（`ResearchApplication`/`DataRequest`）、`data_request_id`、`subject_participant_id`。法律处理目的不再由 `datasettype` 字符串前缀隐式表达（前缀仅为存量兼容回退）。
> * 科研导出申请 `datasetType` 收敛为封闭枚举白名单（被试档案 / Session 汇总 / Trial 长表 / 量表长表 / 完整率摘要及其历史别名），服务端强制校验；`PersonalData:*` 及任意未知字符串禁止通过科研 API 提交。
> * `SubjectAccessRequest` 任务只能由已批准的 `xy_data_request` 内部创建；科研端任务分页与下载强制 `purpose=ResearchDeidentified`（含存量前缀兜底过滤），个人数据文件仅合规端可下载并移交数据主体。
> * 导出文件格式升级 **XYENC3**：分块 AES-256-GCM（每块独立 Nonce/Tag，块序号与文件头进入块级 AAD，防伪序/截断/跨文件拼接），文件头携带 `KeyId`；配置侧 Key Ring（`XinYi:Export:Keys` + `XinYi:Export:ActiveKeyId`）支持滚动轮换，新文件用活动密钥、旧文件按 `KeyId` 取钥。生产环境拒绝非 Base64-32 的低熵密钥材料。XYENC2/XYENC1 仅保留读取。
> * 导出生成/下载为流式管线（分块写盘、分块验签、流式响应），明文字节上限在写入过程中实时熔断；下载链路贯穿 `RequestAborted`。
> * 导出 Worker：租约统一 UTC；进程级 `InstanceId` + 每次领取独立 `AttemptId`（`WorkerId=InstanceId:AttemptId` 作 CAS 令牌）；60 秒心跳续租，续租失败即中止执行；完成态 CAS 与 `ExportGenerated` 审计同事务提交；导出文件名携带 `AttemptId` 且发布禁止覆盖。
> * XYENC3 协议不变量（review.md 复核修正）：数据块一律 `isFinal=false`，终止语义仅由末尾 `CipherLen=0` 空块（`isFinal=true`）表达，与解密侧 `isFinal := (cipherLength == 0)` 严格对齐；文件头长度解析只允许经 7 字节前缀（`GetV3HeaderSizeFromPrefix`），禁止用要求完整头部的解析器解析前缀。
> * 存量 XYENC2/V1 跨轮换兼容：文件头无 `KeyId`，下载时按 Key Ring 受控枚举历史密钥、以 GCM 验签成功为匹配依据；部署文档须注明轮换窗口策略。
> * 用途字段不变量由 `XyExportPurposeGuard.ValidateInvariant` 在 Worker 生成文件前强制执行（Fail Fast），不依赖属性赋值约定；数据库层建议补 `CHECK` 约束。
> * OOM 治理状态如实记录：CSV 编码/加密/下载已流式有界；数据库行物化阶段仍为全量 `ToListAsync`（50 万行/256MB 双熔断兜底），行级游标化改造列为后续演进项。

### 20.3 关键关系

```mermaid
erDiagram
    SYS_USER ||--|| XY_PARTICIPANT : owns
    XY_SCHOOL ||--o{ XY_CLASS : has
    XY_CLASS ||--o{ XY_PARTICIPANT : contains
    XY_PROJECT ||--o{ XY_PARTICIPANT : enrolls
    XY_PROJECT ||--o{ XY_RCT_GROUP : defines
    XY_PARTICIPANT ||--o{ XY_CONSENT_RECORD : signs
    XY_PARTICIPANT ||--o{ XY_SCALE_RESPONSE : completes
    XY_PARTICIPANT ||--o{ XY_TRAINING_SESSION : performs
    XY_TRAINING_SESSION ||--o{ XY_TRAINING_TRIAL : contains
    XY_PARTICIPANT ||--o{ XY_RISK_ALERT : triggers
    XY_RISK_ALERT ||--o{ XY_FOLLOWUP_RECORD : handled_by
```

---

## 21. API 设计

### 21.1 C 端 API

```http
GET    /api/xinyi/client/me
GET    /api/xinyi/client/today
GET    /api/xinyi/client/consent/current
POST   /api/xinyi/client/consent/sign
GET    /api/xinyi/client/device/check-config
POST   /api/xinyi/client/device/check-result
GET    /api/xinyi/client/training/today-plan
GET    /api/xinyi/client/training/task/{id}
POST   /api/xinyi/client/training/session/start
POST   /api/xinyi/client/training/session/upload
POST   /api/xinyi/client/training/session/finish
GET    /api/xinyi/client/scale/todo
POST   /api/xinyi/client/scale/submit
GET    /api/xinyi/client/growth/summary
GET    /api/xinyi/client/report/my
POST   /api/xinyi/client/data-request
```

### 21.2 教师端 API

```http
GET    /api/xinyi/teacher/dashboard
GET    /api/xinyi/teacher/class/{id}/summary
GET    /api/xinyi/teacher/class/{id}/risk-list
GET    /api/xinyi/teacher/participant/{id}/summary
POST   /api/xinyi/teacher/risk/{id}/handle
POST   /api/xinyi/teacher/referral
GET    /api/xinyi/teacher/weekly-report
```

### 21.3 科研端 API

```http
GET    /api/xinyi/research/project/page
POST   /api/xinyi/research/project
GET    /api/xinyi/research/participant/page
POST   /api/xinyi/research/participant/import
POST   /api/xinyi/research/rct/randomize
POST   /api/xinyi/research/rct/lock
GET    /api/xinyi/research/rct/balance-report
GET    /api/xinyi/research/training/session/page
GET    /api/xinyi/research/training/session/{id}/trials
POST   /api/xinyi/research/data-lock
POST   /api/xinyi/research/export/apply
```

### 21.4 管理端 API

```http
POST   /api/xinyi/admin/account/create
POST   /api/xinyi/admin/account/import
POST   /api/xinyi/admin/account/reset-password
POST   /api/xinyi/admin/account/enable
POST   /api/xinyi/admin/account/disable
GET    /api/xinyi/admin/school/page
POST   /api/xinyi/admin/school
GET    /api/xinyi/admin/task/page
POST   /api/xinyi/admin/task
GET    /api/xinyi/admin/scale/page
POST   /api/xinyi/admin/scale
GET    /api/xinyi/admin/audit/page
```

---

## 22. 权限设计

### 22.1 角色（12 个，种子 `XySysRoleSeedData` 已落地）

```text
xinyi_student                        # 学生/被试（DataScope=Self）
xinyi_teacher                        # 心理教师（Define）
xinyi_class_advisor                  # 班主任/辅导员（Define）
xinyi_psychological_commissioner     # 心理委员（Define）
xinyi_project_owner                  # 项目负责人（Define）
xinyi_pi                             # 指导教师/PI（Define）
xinyi_data_analyst                   # 数据分析员（Define，默认脱敏）
xinyi_school_admin                   # 学校管理员（Define）
xinyi_system_admin                   # 系统管理员（All）
xinyi_demo_viewer                    # 演示访客（Self，仅脱敏数据）
xinyi_compliance_officer             # 合规专员（Define）
xinyi_operation_manager              # 运营经理（Define）
```

### 22.1a AOP 角色域（`XyRole` 枚举 → 角色编码集合）【已落地】

| 角色域 | 允许角色 | 典型入口 |
| --- | --- | --- |
| `Student` | student | `ClientAppService`（类级） |
| `Teacher` | teacher / class_advisor / psychological_commissioner / school_admin / system_admin | `TeacherAppService`（类级） |
| `Admin` | school_admin / system_admin | `SchoolAppService`、`ParticipantAppService`（类级） |
| `Research` | project_owner / pi / data_analyst / demo_viewer / system_admin | `ResearchAppService` 查询方法（方法级） |
| `ResearchManager` | project_owner / pi / system_admin | `ResearchAppService` 写操作（方法级） |
| `Compliance` | compliance_officer / pi / system_admin | `ComplianceAppService`（类级） |
| `Operation` | operation_manager / data_analyst / project_owner / pi / school_admin / system_admin | `OperationAppService`（类级） |

约束：混合角色服务（如科研端）**只用方法级标注**，禁止类级 + 方法级叠加（Filter 累积执行为 AND 语义）；超级管理员在 `XyAccessGuard.HasAnyRole` 内直接放行。

### 22.2 权限码

```text
xinyi:client:view
xinyi:client:training
xinyi:client:scale
xinyi:client:report
xinyi:client:data-request

xinyi:teacher:dashboard
xinyi:teacher:class-view
xinyi:teacher:risk-view
xinyi:teacher:risk-handle
xinyi:teacher:referral

xinyi:research:project
xinyi:research:participant
xinyi:research:rct
xinyi:research:data-lock
xinyi:research:export
xinyi:research:report

xinyi:admin:account
xinyi:admin:school
xinyi:admin:task
xinyi:admin:scale
xinyi:admin:content
xinyi:admin:audit
```

### 22.3 数据权限

| 角色      | 数据范围    |
| ------- | ------- |
| 学生      | 仅自己     |
| 心理教师    | 授权学校/班级 |
| 班主任/辅导员 | 授权班级    |
| 项目负责人   | 授权项目    |
| 数据分析员   | 脱敏数据集   |
| PI      | 授权项目全量  |
| 学校管理员   | 本校      |
| 系统管理员   | 全局      |

---

## 23. 数据安全与合规

### 23.1 数据最小化

首期学生端不注册、不绑定，本身可以减少采集字段。

建议采集：

* 系统账号 ID。
* 被试编号。
* 学校/班级。
* 年级。
* 性别或年龄段。
* 训练数据。
* 测评数据。
* 知情同意记录。
* 风险处理记录。

不建议采集：

* 身份证号。
* 家庭住址。
* 精准地理位置。
* 通讯录。
* 无关设备权限。
* 无关社交账号绑定。
* 无关人脸/声纹数据。

### 23.2 敏感数据控制

| 数据          | 控制方式           |
| ----------- | -------------- |
| 量表得分        | 分权查看、导出审批      |
| 情绪日志文本      | 风险处理人员有限查看     |
| 原始 Trial 数据 | 研究端可查，教师端不默认开放 |
| 被试身份映射      | 管理员/项目负责人有限查看  |
| 导出文件        | 审批、水印、加密、过期    |
| 风险预警        | 处理闭环、日志留存      |

### 23.3 日志审计

必须审计：

* 登录。
* 查看敏感数据。
* 导出数据。
* 修改分组。
* 修改量表。
* 修改训练任务。
* 关闭预警。
* 删除数据。
* 重置密码。
* 批量导入账号。
* 数据锁库/解锁。

### 23.4 导出安全与审计语义（代码审阅报告收口）【已落地】

1. **下载审计终态语义**（审阅报告 P0-2）：验签解密通过仅代表下载"开始"，不代表文件完整到达调用方。`xy_export_download_log` 状态机：`Started`（验签通过、下载流建立）→ `Completed`（流读到 EOF 正常关闭）或 `Aborted`（客户端断连/取消/传输中断）。终态由服务端 `XyExportDownloadTrackingStream` 在流关闭时经独立 DI 作用域回写（CAS 幂等），客户端无法伪造"下载完成"。权威下载记录只允许由真实下载路径写入，独立写接口已停用。
2. **查询串 JWT 最小面**（审阅报告 P1-3）：浏览器 WebSocket 无法自定义 Authorization 头，查询串令牌仅放行 SignalR Hub 路径（`/hubs/*`）；普通 API 一律要求 Authorization 头——URL 会被访问日志、代理、Referer 记录，全路径放行等于把 JWT 持久化到各处日志。前端 iframe 仅对同源（本站或后端 API 域）链接附加 token，禁止向外站泄露。
3. **SAR 个人数据目录完整性**（审阅报告 P1-2）：数据主体访问（Subject Access Request）导出副本必须覆盖主体本人的全部个人数据：被试档案、知情同意签署链（含监护人授权）、训练 Session、**Trial 明细**、量表答卷与**逐题答案**、**HRV 生理记录**、星尘积分流水。内部处置记录（如教师风险处理备注）非主体本人提交数据，不属于 SAR 副本范围。
4. **导出可下载状态服务端权威裁决**（审阅报告 P1-5）：导出分页 DTO 输出 `canDownload`（完成态 + 文件就绪 + 未过期，与 `AssertExportDownloadable` 语义一致）与审批证据链字段（`purpose/reviewUserId/reviewTime/reviewRemark`）；前端直接消费，禁止用状态码 + 文件字段拼凑判定。
5. **`xy_export_download_log` 列扩充**（审阅报告 P0-2，迁移 SQL）：

```sql
ALTER TABLE xy_export_download_log
    ADD COLUMN status           integer     NOT NULL DEFAULT 0,   -- 0=Started 1=Completed 2=Aborted
    ADD COLUMN completed_time   timestamptz NULL,
    ADD COLUMN transferred_bytes bigint     NOT NULL DEFAULT 0;
-- 存量数据语义回填：迁移前已记录的下载均无终态追踪证据，统一视为 Aborted（保守口径）
UPDATE xy_export_download_log SET status = 2 WHERE completed_time IS NULL;
```

---

## 24. 运营分析

### 24.1 C 端运营指标

* 登录人数。
* 今日训练人数。
* 首训完成率。
* 单次训练完成率。
* 平均训练时长。
* 训练中断率。
* 7 日留存。
* 12 周完成率。
* 测评完成率。
* 情绪日志完成率。
* 星尘系统参与率。
* 排行榜查看率。

### 24.2 科研指标

* 样本入组数。
* 分组平衡。
* T0/T1/T2/T3 完成率。
* 数据完整率。
* 缺失数据比例。
* 有效 Trial 比例。
* 训练剂量。
* 对照组阅读完成率。
* 失访率。
* 退出率。

### 24.3 教师指标

* 班级参与率。
* 班级活跃率。
* 班级训练完成率。
* 需关注人数。
* 风险处理及时率。
* 转介闭环率。
* 周报查看率。

---

## 25. 报表与导出

### 25.1 学生端报告

* 本周训练报告。
* 阶段训练报告。
* 个人成长报告。
* 个人数据导出包。

### 25.2 教师端报告

* 班级周报。
* 班级月报。
* 关注名单。
* 训练完成率报告。
* 风险处理报告。

### 25.3 科研端报告

* 样本基线表。
* 分组平衡表。
* 训练依从性表。
* Trial 有效性表。
* T0/T1/T2/T3 量表宽表。
* 训练 Session 长表。
* 训练 Trial 长表。
* 缺失数据报告。
* 数据锁库报告。

### 25.4 赛事报告

* 需求调研摘要。
* 用户画像。
* 试点数据摘要。
* 训练前后趋势图。
* RCT 效果图。
* 运营漏斗图。
* 教师驾驶舱截图。
* 产品演示数据包。

---

## 26. 开发阶段规划

开发阶段与项目申报书的“工作包（WP）+ Stage-Gate”模型对齐，以 Gate 评审为刚性质量控制点。

### 阶段 0：预研立项

对应申报书 WP1（需求基线与理论模型构建）的前期准备。

平台侧交付：

* 项目仓库初始化，确定 Admin.NET + Vue/Vite 技术栈。
* 完成 PostgreSQL 数据库 DDL（`docs/xinyi/sql/xinyi_postgresql_schema.sql`）。
* 完成核心实体与枚举设计（`XinYi/Shared/`）。
* 明确账号分配、知情同意、数据最小化、非诊断化表达等约束。
* 输出《需求基线报告》初稿。

里程碑：Gate 0 —— 需求评审通过。

### 阶段 1：需求洞察

对应 WP1 的大规模调研与理论模型构建。

平台侧交付：

* 问卷与量表配置模块上线，支持 SAI-C、SWMB-S 条目录入。
* 后台支持批量导入学校/班级/学生账号。
* 完成用户画像（轻度困扰型、学业压力型、社交焦虑型）在系统中的标签映射。
* 建立“微认知负荷-元认知监控-情绪调节效能”链式模型数据字段。

里程碑：Gate 1 —— 理论框架与账号体系评审通过。

### 阶段 2：MVP 开发与可用性测试

对应 WP2（小程序功能设计与技术开发），迁移到 PC Web 平台落地。

平台侧交付：

* 学生端 Layout + 登录页。
* 知情同意强制流程。
* 设备检测。
* 今日任务首页。
* Training Engine（N-back、情绪 Stroop、空间导航、数字倒背、情绪日志）。
* 基线/周测/中测/后测/随访问卷。
* 星尘积分、勋章、匿名排行榜。
* 个人报告与数据管理入口。
* 20 人可用性测试，SUS ≥ 70。

里程碑：Gate 2 —— 产品评审通过，平台 V1.0 上线。

### 阶段 3：RCT 干预与数据锁库

对应 WP3（随机对照试验干预验证）。

平台侧交付：

* 科研中台：研究项目、被试管理、RCT 分组、主动对照组内容。
* 100 人区组随机化（block size = 4），记录随机种子与操作者。
* T0/T1/T2/T3 时点量表自动推送。
* 训练完成率监控、流失预警、人工挽回流程。
* 数据完整率检查、异常 Trial 标记、数据锁库。

里程碑：Gate 3 —— 数据评审通过，RCT 初步结论锁定。

### 阶段 4：赛事转化与商业包装

对应 WP4（商业模式设计与赛事转化）。

平台侧交付：

* 教师驾驶舱与风险预警模块完善。
* 运营分析报表：C 端漏斗、科研指标、教师指标。
* 赛事图表包：需求摘要、用户画像、RCT 趋势图、运营漏斗、教师驾驶舱截图。
* 演示账号与脱敏 Demo 数据。
* 商业计划书（12,000 字）、路演 PPT（20 页）、DEMO 视频。

里程碑：Gate 4 —— 成果评审通过，获得省级参赛证书。

### 阶段 5：迭代推广与成果固化

对应 WP5（数据治理）与长期推广。

平台侧交付：

* 数据导出审批、审计日志、数据删除流程上线。
* 白皮书（≥ 18,000 字）、案例集（10 例）、量表手册。
* 试点中学对接，至少 1 所转化正式合作意向。
* 软件著作权申请。
* 最终结项报告。

里程碑：最终结项。

---

## 27. MVP 必须完成清单

> 状态说明：下列四端清单对应的页面（52 个 `.vue`）、API（103 端点）、种子（菜单/12 角色/权限/试点数据/13 个测试账号）均**已落地**；未落地项在 27A 差距清单中单列。

### C 端必须完成

* 后台分配账号登录。
* 首次登录强制知情同意。
* 设备检测。
* 今日任务。
* N-back 训练。
* 情绪 Stroop 训练。
* 情绪日志。
* 基线/周测/中测/后测/随访问卷。
* 训练数据上传。
* 个人成长反馈。
* 个人报告。
* 数据导出/删除/退出申请入口。

### B 端必须完成

* 学校管理。
* 班级管理。
* 教师账号。
* 班级训练看板。
* 关注名单。
* 风险处理。
* 周报。

### 科研端必须完成

* 项目管理。
* 被试管理。
* RCT 分组。
* 对照组内容。
* 数据完整率。
* 数据锁库。
* 数据导出。

### 管理端必须完成

* 账号批量导入。
* 密码重置。
* 角色权限。
* 训练任务配置。
* 量表配置。
* 知情同意模板。
* 操作审计。

---

## 27A. V1.0 → V1.1 正式运营版差距清单（规范冻结）

正式投入运营的第一版（V1.1）在 V1.0 已落地能力之上，必须闭环以下差距（按优先级排列，作为 `xinyi_implementation_plan.md` 的任务输入）：

| # | 差距项 | 规范出处 | 优先级 |
| --- | --- | --- | --- |
| G0 | 正式发布门：SDK/构建/测试可复现，NuGet 与 npm 生产依赖 Critical/High 为 0，Live 权限、真实数据库/中间件、浏览器、并发、恢复和容量证据齐全 | 5.3 / 23 / 26 / XY-17 / XY-18 | P0 |
| G1 | 训练引擎高级质控：代码与静态门已落地；目标浏览器的视角校准、Web Audio、HMAC、对象池、弱网和多标签页证据仍须闭环 | 10.7 | ◐ 运行验收 P1 |
| G2 | HRV 选配子研究模块：WEB 手工录入、纯函数、`xy_hrv_record` 与页面代码已落地；真实库迁移、附加同意、锁库和浏览器尚未验收 | 10A | ◐ 运行验收 P1 |
| G3 | 自适应引擎已由后端 `session/start` 下发；跨语言固定向量、真实 Session 与重放证据仍须验证，不以代码存在替代运行验收 | 11.1 | ◐ 运行验收 P1 |
| G4 | 权限/锁库静态与单测已有证据；3 个 Live HTTP 仍 skipped，Demo 脱敏和锁库拒写需真实环境复验 | 22 / 17.5 | ◐ 发布前必验 |
| G5 | ~~消息中心页面~~ **复核后已落地**：`message-center/index.vue` + `client/notification/list|read|read-all` 端点 + 菜单种子；学生端专用匿名榜 `client/ranking` 同步落地 | 7.1 | ✅ |
| G6 | 主动对照组阅读 taskType=6 前后端代码已落地；停留计时、已读打卡、计划补种和真实浏览器仍待验收 | 17.4 | ◐ 含对照组试点时必验 |
| G7 | CSV 水印与过期清理 Worker 代码已落地；对象存储、下载中断、清理与审计终态未在真实环境验证 | 25 | ◐ 运行验收 P1 |
| G8 | 周/阶段量表调度代码已落地；项目 JSON、时区、跨周与真实计划节奏仍待运行验证 | 12.1 | ◐ 运行验收 P1 |
| G9 | XinYi 作用域显式 `any` 已清零且 TypeScript 门通过；OpenAPI 生成、138 API 键与 144 HTTP 特性的持续契约对账仍需保持 | 21 | ◐ 持续工程门 |

---

## 28. 明确暂缓内容

首期暂缓：

* C 端注册。
* C 端自助绑定。
* 微信小程序。
* 移动 H5。
* App。
* 在线支付。
* 商城兑换。
* AI 心理咨询。
* AI 诊断。
* 复杂多租户计费。
* 微服务拆分。
* 脑电/神经影像数据接入。

> 变更记录（v2.0）：**HRV 设备接入从暂缓清单移出**，按申报书 WP3（20 名抽样被试 Polar H10）升级为 V1.1 选配子研究模块，规范见第 10A 章；仅限抽样被试 + HRV 附加知情同意，不影响主流程门控。脑电/神经影像仍然暂缓。

---

## 29. 经费预算与资源

经费预算严格遵循申报书 4,000 元上限，平台侧支出聚焦在可复用的 PC Web 技术资源上。

| 开支科目 | 经费预算（元） | 平台侧用途 |
| --- | --- | --- |
| 问卷调研与资料费 | 500 | 电子问卷扩容、纸质问卷备份、文创书签、文献检索 VPN |
| 平台开发辅助费 | 1,000 | PC Web 服务器/测试环境、图标素材包、第三方组件授权 |
| 试点运营费 | 1,200 | 50 名被试训练打卡奖励、减压贴纸、随访抽奖礼品 |
| 赛事筹备费 | 800 | “挑战者杯”校赛+省赛报名费、路演易拉宝、材料彩印 |
| 成果整理费 | 500 | 白皮书/案例集印刷、结项报告查重、移动硬盘（脱敏数据备份） |
| **合计** | **4,000** | — |

资源置换策略：

* 与美术学院合作：免费插画换取被试招募。
* 与计算机学院社团合作：技术支持换取被试资源。
* 与心理学院合作：理论指导、学术背书、试点班级。

---

## 30. 风险与备选方案

| 风险项 | 触发信号 | 应对策略 | 缓冲时间 | 备选方案 |
| --- | --- | --- | --- | --- |
| PC Web 训练精度不足 | 反应时标准差 > 15ms | 降低动画复杂度、增加 Trial 有效性标记、使用键盘事件时间戳 | 2 周 | 标记低可信数据，分析时剔除 |
| 被试招募不足 | 2 周内 < 80 人 | 心理中心转介、辅导员推荐、现场报名 | 3 周 | 降低样本量至 80 人，统计效能仍达 0.78 |
| 12 周完成率 < 60% | 第 4 周流失率 > 20% | 自动提醒+人工私聊、降低训练频次、弹性任务 | 持续 | 放宽完成标准，以“有效训练次数”纳入分析 |
| 经费超支 | 单科目超预算 20% | 每笔支出关联 KR，未达标冻结 10% 尾款 | 连续 | 团队垫付 1,000 元 |
| 平台安全漏洞 | 渗透测试发现高危漏洞 | 修复漏洞、重新审计 | 2 周 | 缩小数据范围，仅保留最小必要字段 |
| 赛事未获奖 | 省赛未入围 | 转投“互联网+”或省科创赛 | 1 个月 | 以“完成参赛”替代“获奖”结项 |
| 成员学业冲突 | 考试周/假期无法推进 | 学期中每周 20 小时、寒暑假每周 40 小时 | 2 周/学期 | 启用备份成员协助 |
| 小程序/H5 政策变化 | 无法作为多端复用 | 聚焦 PC Web 主端，后续评估 Uni-app 编译 | 2 周 | 企业微信机器人替代推送 |

---

## 31. 最终实施建议

本项目应按“PC Web 主产品”而不是“后台系统”来开发。学生端训练、测评、成长反馈、知情同意和个人数据管理是首期核心，不是附属模块；教师驾驶舱、科研 RCT 中台、运营分析和合规审计则是支撑训练系统可信落地的后台能力。

最推荐的落地方式是：

```text
一个 Admin.NET 后端
一个 Vue/Vite 前端工程
多 Layout 分区
一个独立 Training Engine
一套统一账号体系
一套研究被试档案
一套任务/量表/风险/报表配置
后续多端复用同一套 API
```

一句话总结：

> 首期目标不是做“后台系统”，而是做“完整 PC Web 训练平台”；学生不用注册、不用绑定，后台分配账号，学生登录后即可按研究流程完成知情同意、设备检测、训练、测评、成长反馈和数据管理。

SDD 收口：本蓝图 v2.6 是当前战略规范，冻结 V1.1 正式运营版能力与发布门；可变工程事实统一记录在 `docs/CURRENT-STATUS.md`。代码中的【已落地】只表示实现可定位，不等于运行验收或正式发布。**表述红线（防 WMT 神化）、非诊断化红线、供应链 Critical/High 为 0、运行证据完整均为正式运营硬约束**。后续一切实现以本蓝图为准生成；实现与蓝图冲突时，先修蓝图或证伪蓝图，再改代码（“调试即修复生成了错误代码的规范或计划”）。
