# 心忆轻训（XinYi）实施方案与落地指南

> 适用范围：`Admin.NET-v2` 项目中的"心忆轻训"模块（后端 `Admin.NET.Application/XinYi`、前端 `Web/src/views/xinyi-*` 与 `Web/src/training-engine`）。
>
> 文档定位（SDD 第 3 层·技术计划）：本文件由规范层（`BLUE.MD` v2.6 + `docs/plan/00~18` v1.2）生成，是**代码事实盘点 + V1.1 正式运营版可执行落地规划**。规范是核心事实来源，本计划与代码只是持续再生的输出物；调试发现的规范/计划错误必须回写上游文档。
>
> 当前可用基准文档：`BLUE.MD`（v2.6）、`docs/plan/00~18`（v1.2）、`docs/CURRENT-STATUS.md`、`principle,design＆bluePrint.md`、`规范.md`、`AGENTS.md`、`Admin.NET-v2/CLAUDE.md`、`Admin.NET-v2/心忆轻训权限守卫AOP改造方案.md`、`docs/xinyi/sql/*`。历史段落引用的 `profession.md`、`docs/profession-2.md`、`docs/profession-3.md` 当前不在工作区，仅保留来源追溯，不得作为未经复核的现行证据。
>
> 扫描日期：2026-07-02（代码事实复扫）／2026-07-06（对齐 `BLUE.MD` v2.1）／2026-07-07（对齐 `BLUE.MD` v2.2，学术补丁落地 + 代码事实漂移修正）／2026-07-09（V1.1 正式运营版代码落地）／2026-07-10（学术 P0 心理测量/报告学）／2026-07-28（训练闭环、工程门禁与发布证据复核）／2026-07-29（无损 Int64 全模块前端边界与发布门校准）／**2026-08-19（SDK 10.0.303 基线与本地工程门禁收口）**。技术栈以真实配置为准：后端 .NET 10 + Furion 4.9.x + SqlSugarCore 5.1.x；前端 Vue 3.5 + Vite 8 + Element Plus 2 + Pinia + TypeScript，pnpm 11 / Node ≥ 22。
>
> **v2.17 当前唯一有效执行口径（2026-08-19，覆盖下文全部历史快照中的 SDK、测试数字、安全结论与发布判断）**：唯一后端验收基线为 SDK `10.0.303` + `net10.0`；战略规范以 `BLUE.MD` v2.6、战术规范以 `docs/plan/00~18` v1.2 为准，实时工程状态统一登记于 [`docs/CURRENT-STATUS.md`](docs/CURRENT-STATUS.md)。本轮非安全代码与本地工程门禁已收口，但 NuGet 与 npm 官方生产依赖审计仍命中 High/Critical，且共享 PostgreSQL/Redis/Kafka/MinIO、全角色浏览器、并发/故障与恢复演练尚未执行，因此正式发布判定为 **No-Go**。
>
> **v2.17 当前实测证据**：① 根目录与 `Admin.NET-v2/Admin.NET` 均精确解析 SDK `10.0.303`；Application build 0 error（766 warnings），全解决方案 `net10.0` build 0 error（52 warnings，串行增量口径）。② XinYi 测试 506 passed / 3 个 Live skeleton skipped / 0 failed；数据库启动与仓库配置安全测试 6 passed / 0 failed。③ Node `24.14.1`、pnpm `11.5.0` 下，XinYi TypeScript、ESLint、作用域 Prettier、138 个 API 键完整性检查和 Vite 生产构建（5447 modules，56.59s）通过。④ Application 与 Web.Entry 仓库 `Database.json` 均保持空连接串、`AllowDangerousInitialization=false`、建库/建表/视图/种子/增量更新全部关闭，并由自动化测试锁定。⑤ NuGet 官方审计确认 `Admin.NET.Core` 直接依赖 `SSH.NET 2025.1.0` 存在 High 漏洞并传递到 Web/测试/插件；npm 官方生产依赖审计为 49 项（2 critical / 21 high / 22 moderate / 4 low），`vue-plugin-hiprint → jspdf` 命中 2 项 critical；后端严格审计产生 5 errors，`pnpm run audit:prod` 以 exit 1 拒绝，证明安全门按设计阻断而非“审计通过”。
>
> **v2.16 历史工程快照（2026-08-19，已由 v2.17 覆盖）**：这是本轮代码与本地工程门禁刚收口时的证据记录；其中具体数字已汇入 v2.17 与 `docs/CURRENT-STATUS.md`，不得单独据此作发布判断。
>
> **v2.15 历史发布口径（2026-08-10，已由 v2.17 覆盖）**：`docs/plan/00~18` 已按当时的 `BLUE.MD` v2.4 恢复；数据库连接串改由安全配置源注入，schema/seed 初始化默认关闭并增加显式启动授权策略。当时本地证据为 SDK 10.0.302、串行非增量全解决方案 build 0 error/1553 warnings（主要是解决方案重复项目产生的重复 XHFH001 文件头告警及既有过时 API 告警）、XinYi 及基础工具测试 541 passed/3 Live skipped、pnpm 11.5.0 前端专项 typecheck/ESLint/Prettier/API 键检查与生产构建全部通过；XinYi 业务页面显式 `any` 已清零。该段仅供追溯，不得覆盖当前安全审计结果。
>
> **v2.13 历史发布口径（2026-07-29，已由 v2.17 覆盖）**：心忆前端当时完成 Snowflake Int64 无损字符串边界改造，覆盖 API 契约、管理表单、训练 HMAC、IndexedDB、Pinia、路由与回传；当时记录了 SDK、build、357 项 XinYi 测试、前端 lint/生产构建和 NuGet 审计结果。该段只保留为演进历史，其中自动初始化风险、依赖审计和发布判断均不得作为当前事实。
>
> **v2.14 落地纪要（2026-07-31 · 复审报告证据化整改）**：依 `review.md` 对可由现行规范与代码事实直接支持的缺陷落地修复，对需要新协议或产品决策的项目保留为发布前设计门。① **P1-3 审批状态机**：新增 `Domain/XyReviewStateMachine.cs` 唯一合法迁移表；`ApproveExport`/`ApproveDataRequest` 改为带旧状态 `Pending` 条件的数据库 CAS + `ReviewUserId/ReviewTime/ReviewRemark` 审批证据字段（两表新增列），并通过 `UnitOfWork` 约束状态与审计写入。② **P1-4 下载审计证据链**：前端移除独立写日志调用；后端为兼容既有 API 契约保留 `download-log`/`export/download-log` 路由但统一 Fail Fast 拒绝写入，权威下载审计仅由真实下载路径验签成功后追加。③ **P1-5 审计 IP**：业务代码只读 Forwarded Headers Middleware 处理后的 `RemoteIpAddress`；未配置代理名单时保留框架默认 Loopback 信任边界，配置 `ForwardedHeaders:KnownProxies/ForwardLimit` 时才替换为显式受信代理，非法 IP 启动即失败。④ **P1-6 Worker 崩溃恢复**：`XyExportJob` 新增 `WorkerId/LeaseUntil/AttemptCount/LastError`；领取条件扩展为 `Approved OR (Processing AND LeaseUntil<now)`，完成/失败回写加 WorkerId 守卫；失败未达上限回 `Approved` 重排队，达上限（3 次）入死信 `Closed`；租约 10min > 单任务超时 5min，当前非流式任务无需心跳。⑤ **P1-1 导出字段策略**：新增 `Domain/XyExportFieldPolicy.cs`，拆分 `ResearchDeidentified`（默认删除 ParticipantNo/SchoolId/ClassId/GradeName/Consent 状态/RiskLevel，墙钟时间泛化到日，Session 派生 SessionDurationMs）与 `SubjectAccessRequest`（PersonalData 主体完整副本）；量表 Feedback 经代码核实为系统生成非诊断化文案而非被试自由文本，保留并澄清。⑥ **P1-2 删除语义**：新增 `Domain/XyErasurePolicy.cs` 逐表策略（Erase/RetainAnonymized/RetainMinimal），`AnonymizeParticipant` 补 SchoolId/ClassId 清零与监护人授权匿名化，审计措辞明确为"撤回直接身份绑定、匿名保留科研记录"，不虚构物理删除。⑦ **P2 收口**：P2-2 使用同卷唯一 tmp、显式 Flush、长度校验、Move 原子发布，并在生成失败/CAS 失权时清理孤儿文件；P2-3 以 `XinYi:Export:AllowLegacyV1Read` 默认关闭遗留 CBC 读取；P2-5 将 Cronbach α 改为一次分组、完整性统计改为数据库侧 Join 聚合；P2-1 先以全数据集 50 万行、256MB 明文字节、5 分钟超时限制 OOM/长任务风险；P2-4 先支持 Base64 32 字节随机密钥，分块流式 AEAD 与 XYENC3/KeyId 密钥环因缺少冻结帧协议和轮换策略暂缓，不得宣称已完成。⑧ **本轮静态验证**：SDK 10.0.302；全解决方案串行 build 0 warning/0 error；XinYi 450 passed、3 个 Live 骨架 skipped；前端全量 ESLint 0 error、专项 Prettier 通过、`pnpm build` 成功。**仍未覆盖**：实体新增列的受控数据库同步/回滚验证、CAS/租约/SqlSugar Join 的真实 PostgreSQL 翻译与并发测试、代理链部署验证、文件崩溃注入、UI 下载链路、数据库/Redis/浏览器 E2E；`vue-tsc` 未安装，未形成独立类型检查证据。
>
> **版本目标**：V1.0 试点能力已落代码；V1.1 正式运营版必须同时满足“代码闭环 + 精确 SDK 构建/测试 + 运行库补种与迁移核对 + 全角色浏览器 E2E + 安全与运维证据”，不得再用静态代码或非指定 SDK 的结果替代正式发布结论。
>
> **v2.9 落地纪要（2026-07-10 · 学生开户完整性与运行就绪）**：① 将普通系统用户管理中已具备 `xinyi_student` 角色、但没有 `XyParticipant` 的账号正式定义为**候选学生账号**，新增候选分页与显式关联入口，禁止登录时自动猜测项目/学校/班级。② 新建账号与关联既有账号统一进入事务化 `StudentAccountProvisioningService`，候选资格/项目学校班级关系由 `XyStudentAccountProvisionPolicy` 纯函数判定；学生角色按 Code 动态解析且缺失即 Fail Fast，不再在该开户路径回退种子 Id。③ 新增系统级/被试级开户就绪检查，明确区分知情同意模板、量表、训练任务、训练计划等**配置阻塞**与监护授权、设备检测、T0 等**正常流程待办**。④ 管理端新增候选关联与就绪面板，项目/学校/班级改为真实选择器；`xuesheng` 不硬编码，部署后由管理员通过候选关联完成真实领域资料录入。⑤ 运行库仍需人工启用经审核的知情同意模板、关联 `xuesheng` 并配置有效训练计划；未执行前不得宣称浏览器端业务闭环已完成。
>
> **v2.8 落地纪要（2026-07-10 · 学术 P0 + 残留收口）**：① **心理测量学（3.12.5 P0 / BLUE 10B.4）**：`Domain/XyPsychometrics.cs`（Cronbach α、Jacobson–Truax RCI、MCID、样本 SD、`AnnotateResponse`）+ 单测；科研 `ScaleResponsePage` / 导出宽表标注 **α + RCI + MCID**（SD/α 取**项目全量样本**，与分页无关；RCI 优先用实测 α）。② **CONSORT-EHEALTH / TIDieR（3.12.5 P0 / BLUE 10B.7-J）**：`Domain/XyInterventionReportMeta.cs` 配置驱动默认干预描述 + 导出水印 `#` 元数据行 + 单测。③ **P1-5/G4 收口**：契约+矩阵无人值守通过；Live 403 仍环境开关（`XINYI_HTTP_IT=1`）；全宿主 WAF 标为 P2。④ 验证：`dotnet --version=10.0.301`；XinYi Domain/契约测试绿；`pnpm build` 0 error；非诊断扫描 PASS。
>
> **v2.7 落地纪要（2026-07-09 续4 · 补种/手测/403）**：① 补种手册 + 验收 SQL + 手测清单。② **P1-5**：契约测试 + Live 403（SM2 登录、POST 分页路由）。③ **试点库实测**：补 taskType 6/7 + `xy_control_content`；**CEQ 选项 Id 与 MCQ 重叠**已修；`EnableInitSeed` 冲突时关种子；**Redis `adminnet_sys_config:sys_captcha` 优先于 DB**。④ **Live 403 已通过 33/33**（`XINYI_HTTP_IT=1` + 本地 :5005）。
>
> **v2.6 落地纪要（2026-07-09 续3 · 性能与稳定性优先）**：① **训练引擎运行时加固全覆盖**：N-back / Stroop / DotProbe 已用 `TrialPool` + `attachTrainingGuards` + 批量 `setTrials`；本轮 **digit-backward / spatial-span** 同构接入 guards / 全屏 / 卸载 dispose / 质控写 Trial / 批量 store，**control-reading** 挂切屏失焦质控 telemetry。② **`createAudioEngine` 串行 await**（TTS `onend` / Buffer `onended`），修复叠音与 AudioContext 泄漏；visual 降级节拍。③ **上传幂等** `__uploadDone`（upload 成功 finish 失败只补 finish）保持。④ 保留项 #3「对象池」由「未接」升为「键任务已接 + 单试次任务会话级质控」。
>
> **v2.5 落地纪要（2026-07-09 续2）**：① **ABM DotProbe** 训练页 + taskType=7 种子/菜单。② **孤儿 Session 补偿** `XySessionLifecycle` + `XySessionOrphanWorker`。③ **G4 Domain 矩阵** `XyG4AccessMatrixTests`。④ **导出水印** 增 ProjectId/LockVersion。
>
> **v2.4 落地纪要（2026-07-09 续）**：① **G2 HRV 全栈**。② **SchoolAppService partial**。③ **视角校准 + 对象池 + 错误边界**。④ Research **Hrv** partial。
>
> **v2.3 落地纪要（2026-07-09）**：① **G3 自适应** ② **G1 HMAC** ③ **G4 Domain 单测** ④ **G6 ControlReading** ⑤ **AR(1)** ⑥ **Web Audio**。
>
> **v2.2 对齐要点（2026-07-07）**：① 新增 `3.6A.6` **学术补丁完整可运行代码**——落地 `BLUE.MD 10B.8` 标注“✅ 落代码”的 4 项 P0/P1 补丁：补丁 F AR(1) 情绪惯性（`XyAffectiveDynamics` 纯函数 + 前端同构 + 单测 + `RiskManagement` 并联接线）、补丁 A 元认知重构话术 + MCQ-C 精简量表种子、补丁 E ABM 点探测前端任务骨架（`taskType=7`）、补丁 G CEQ 期望等效（`T0_5` 枚举 + 量表种子）；均复用既有量表引擎/上报管线，优先无新表。② **代码事实漂移修正**：`3.6B.3` 门面示例校正为真实签名 `XyConsentGating.IsConsentPassed(...)` 与真实仓储字段 `_pointLedgerRep`/`_pointRuleRep`；`3.6A.4` 校正 `XyEmotionSafetyValve.ShouldInsertBreak(failures, threshold=5)`（此前误引不存在的 `ShouldInsertBreakThreshold()`），保证内嵌代码与 `Domain/` 事实一致、可编译。
>
> **v2.1 对齐要点（2026-07-06）**：① **G2 HRV 接入范式反转为“WEB 手工填入优先”**——当前无法设备直连，接入以研究员/被试直接录入 RR 序列或已算好指标为唯一首期通道，设备直连（蓝牙）降级为 P3 远期；完整代码见 `3.6A.3`。② 本计划的核心交付 `3.6A` 节（G1 高级质控 / 星尘衰减 / G2 HRV 手工 / G3 自适应接线 / G4 回归）在本次更新中**补全为完整可运行代码**（此前仅被引用未成文）。③ 新增 `BLUE.MD 10B` 学术深化路线（S-REF/MCT、ABM、EMA/AR(1)、CEQ、SDT）按 P1/P2 分期，落代码项见 `3.6A.6`，其余见 `3.12` 保留项。
>
> **现状要点（2026-07-10）**：AOP 权限守卫已落地；星尘衰减已接线 `FinishSession`；**自适应难度已由后端下发**；**Trial HMAC 验签已接线**；**对照阅读 G6 前端+种子已落地**；**训练全任务质控/上传稳定性已对齐**；锁库写保护覆盖学生/科研写入口；**候选学生账号显式关联 + 开户就绪检查已落地**；**心理测量 RCI/α + TIDieR 导出元数据已落地**；函数式核心单测覆盖 Domain 全套（含 Psychometrics/InterventionReportMeta/Integrity/Recommender 等）。原 `XyServices.cs` 等已冻结为 `.legacy.cs`。
>
> **v2.10 门禁复验（2026-07-13，历史记录）**：以代码事实对账 §3.12 / 3.12.5 强制 P0/P1。工程门禁曾记录 `dotnet 10.0.301` build 与 XinYi 测试结果；本轮不复用旧结果。后端 `dotnet run` 当时因测试 PostgreSQL 不可达于库初始化失败，运行库业务闭环仍依赖 ops 补种与可连测试库。


**代码开发应遵循 Microsoft .NET Coding Conventions - C#，遵循 DRY/KISS/SOLID/YAGNI，分层架构职责分离，遵循 Domain-Driven Design (DDD) 和 Functional & Immutable Architecture**
**沿着 Admin.NET 已有的 Furion + ASP.NET Core DI + Filter/Middleware/Attribute 体系使用 IoC 与 AOP，IoC 管依赖，AOP 管横切，业务规则必须显式可读**
**DDD + 状态机 + 纯函数核心 + Outbox/Saga + 可观测性 + 架构约束**

---

## 目录

- [3.1 执行摘要](#31-执行摘要)
- [3.2 现状盘点（分模块）](#32-现状盘点分模块)
  - [3.2.1 数据库（DDL）](#321-数据库ddl)
  - [3.2.2 后端实体（Entity）](#322-后端实体entity)
  - [3.2.3 后端枚举（Enum）](#323-后端枚举enum)
  - [3.2.4 后端 DTO](#324-后端-dtoinputoutput)
  - [3.2.5 后端服务（Service）](#325-后端服务service)
  - [3.2.6 前端页面（Views）](#326-前端页面views)
  - [3.2.7 前端 API 封装](#327-前端-api-封装)
  - [3.2.8 训练引擎](#328-训练引擎training-engine)
  - [3.2.9 菜单、角色、权限种子](#329-菜单角色权限种子数据)
- [3.3 缺口分析与优先级（P0/P1/P2）](#33-缺口分析与优先级p0p1p2)
- [3.4 DDD 领域模型重构建议](#34-ddd-领域模型重构建议)
- [3.5 函数式 & 不可变架构落地指南](#35-函数式--不可变架构落地指南)
- [3.6 详细实现方案（按模块）](#36-详细实现方案按模块)
- [3.6A V1.1 重难点完整可运行代码（G1~G4）](#36a-v11-重难点完整可运行代码g1g4)
- [3.6A.6 学术补丁完整可运行代码（补丁 A/E/F/G）](#36a6-学术补丁完整可运行代码对应-bluemd-10b-补丁-aefgp0p1)
- [3.6B 工程化优化：应用服务文件分层重构](#36b-工程化优化应用服务文件分层重构对应-bluemd-541-单文件红线)
- [3.7 数据库迁移与种子数据脚本](#37-数据库迁移与种子数据脚本)
- [3.8 验证计划](#38-验证计划)
- [3.9 环境配置与部署状态](#39-环境配置与部署状态)
- [3.10 风险与依赖](#310-风险与依赖)
- [3.11 附录](#311-附录)
- [3.12 保留项与后续演进](#312-保留项与后续演进)

---

## 3.1 执行摘要

### 整体架构概述

当前"心忆轻训"模块已按 DDD 限界上下文进行物理拆分。后端数据模型、枚举、DTO、动态 API、领域函数式核心、菜单/角色/权限种子已按限界上下文拆分为 `Contexts/SchoolManagement`、`ParticipantManagement`、`Training`、`ScaleAssessment`、`RiskManagement`、`Compliance`、`Operation` 七个上下文 + `Shared/` 共享内核 + `Domain/` 函数式核心；前端 52 个页面、训练引擎 31 个文件、7 个 Pinia store、模块化 API（`modules/*.ts` + barrel）均已建立。

2026-07 迭代新增落地（已验证代码事实）：

1. **AOP 权限守卫**：`Shared/Attribute/XyAuthorizeAttribute.cs`（`IAsyncAuthorizationFilter`）+ `Shared/Enums/XyRole.cs`（7 个角色域）+ `XyResearchAccessPolicy.GetRoleCodes` 集中映射；6 个 AppService 类级标注、`ResearchAppService` 混合角色全部方法级标注（`Research` × 查询 / `ResearchManager` × 写操作）；旧 `RequireXxxAccess()` 已 `[Obsolete]` 化，活跃代码零调用。
2. **星尘衰减规则**：纯函数 `XyStardustPolicy`（奖励 + 漏训衰减 + 连续天数一次决策）由 `xy_point_rule` 表驱动（`DailyTraining`/`StardustDecay`），`ClientAppService.AwardTrainingStardust` 幂等结算并在衰减时发非诊断化站内通知。
3. **情绪风险词策略**：`Domain/XyEmotionRiskPolicy.cs` 红/橙两级词表纯函数判定，`ClientAppService` 情绪日志提交已接线。
4. **锁库写保护**：`XyDataLockGuard.DecideWriteAccess` 决策记录 + `EnsureProjectWritable` 在学生端 `session/start|upload|finish`、`scale/submit`、`data-request` 与科研端全部写路径前置拦截并落审计。
5. **测试基线**：`Admin.NET.Test/XinYi/` 当前有 30 个活动 C# 测试文件，其中 `Domain/` 28 个，覆盖状态机、门控、Trial 完整性、风险、哈希、锁库、星尘、分层、权限、导出、HRV、心理测量和生命周期等；最近过滤运行结果为 506 passed / 3 Live skipped。
6. **测试账号种子**：`XyTestUserSeedData` 预置 13 个心忆测试账号（3 个不同生命周期学生 + 各角色端各 1），12 个心忆角色（新增 `xinyi_compliance_officer`、`xinyi_operation_manager`）。

> ⚠️ **测试现状（修正）**：函数式核心单测已建立；**仍缺**端到端权限隔离/锁库集成回归、前端引擎自动化测试。整体可用性仍需按 3.8 验证计划逐项确认。


**代码开发应遵循 Microsoft .NET Coding Conventions - C#，遵循 DRY/KISS/SOLID/YAGNI，分层架构职责分离，遵循 Domain-Driven Design (DDD) 和 Functional & Immutable Architecture**
**沿着 Admin.NET 已有的 Furion + ASP.NET Core DI + Filter/Middleware/Attribute 体系使用 IoC 与 AOP，IoC 管依赖，AOP 管横切，业务规则必须显式可读**
**DDD + 状态机 + 纯函数核心 + Outbox/Saga + 可观测性 + 架构约束**

### 模块结构（按层）

| 模块 | 说明 |
| --- | --- |
| 数据库 DDL | 41 张 `xy_` 表，含 HRV 追加型记录表及数据字典/枚举字典/实体映射/迁移说明 |
| 后端实体 Entity | 41 个活动实体按上下文分布于 `Contexts/*/Entities/` + `Shared/Entities/`；Trial 20 个遥测字段 |
| 后端枚举 Enum | 19 枚举集中于 `Shared/Enums.cs`（17 必需 + `XyReviewStatusEnum`/`XySessionStatusEnum`） |
| 后端 DTO | `Contexts/*/Dtos/` + `Shared/SharedDtos.cs`；Input/Output、脱敏标记 |
| 后端 Service/API | 7 个 AppService + Guard/Masker；活动代码静态扫描为 144 个 HTTP 方法特性，分布于 `Contexts/*/Services/` |
| 领域函数式核心 | `Domain/` 按规则能力拆分的纯函数模块：门控/状态机、训练质控、风险、调度、心理测量、报告元数据等 |
| 前端页面 | 52 页面；`TrainingLayout` 沉浸式布局 |
| 训练引擎 | 七类任务运行时 + 计时/质控/IndexedDB 补传/HMAC；正式运行证据仍待浏览器 E2E |
| 前端 API 封装 | 模块化为 `api/xinyi/modules/*.ts` + barrel；覆盖全部端点 |
| 菜单/角色/权限种子 | 7 目录 + ~50 菜单 + ~80 按钮权限；10 角色；幂等角色菜单映射 |
| 自动化测试 | XinYi Domain/Contract xUnit 已建立；Live API、数据库并发与浏览器 E2E 尚未闭环 |

---

## 3.2 现状盘点（分模块）

### 3.2.1 数据库（DDL）

源文件：`docs/xinyi/sql/xinyi_postgresql_schema.sql`（41 张表）、`xinyi_data_dictionary.md`、`xinyi_enum_dictionary.md`、`xinyi_entity_mapping.md`、`xinyi_migration_notes.md`。

**对照 `指令.md` 第五节 37 个领域 / 40 张历史目标表**：历史目标均已覆盖；当前 DDL 为 41 张，新增 `xy_hrv_record` 承载 BLUE 10A 的 HRV 追加型子研究数据，并补齐 `xy_scale_option`、`xy_training_plan_item`、`xy_point_rule`、`xy_export_download_log` 等映射。

| 表名 | 状态 | 备注 |
| --- | :--: | --- |
| `xy_school` / `xy_grade` / `xy_class` | ✅ | 组织维度齐全 |
| `xy_project` / `xy_project_member` | ✅ | 含 `project_code` 唯一索引 |
| `xy_participant` | ✅ | `user_id` 唯一、`(project_id,participant_no)` 唯一、`class_id` 索引 |
| `xy_account_batch` | ✅ | 批量导入批次留痕 |
| `xy_consent_template` / `xy_consent_record` / `xy_guardian_consent` | ✅ | 含签署指纹、版本快照 |
| `xy_scale` / `xy_scale_question` / `xy_scale_option` / `xy_scale_response` / `xy_scale_answer` | ✅ | 量表四层 + 提交汇总 |
| `xy_training_task` / `xy_training_plan` / `xy_training_plan_item` / `xy_stimulus_material` | ✅ | 任务/计划/条目/刺激 |
| `xy_training_session` / `xy_training_trial` / `xy_training_quality_event` | ✅ | Trial 20 个遥测字段齐全 |
| `xy_rct_group` / `xy_randomization_record` / `xy_control_content` | ✅ | 含随机种子、分层 JSON |
| `xy_point_rule` / `xy_point_ledger` / `xy_badge` / `xy_user_badge` | ✅ | 积分与勋章 |
| `xy_risk_rule` / `xy_risk_alert` / `xy_followup_record` / `xy_referral_record` | ✅ | 风险闭环 |
| `xy_notification` / `xy_report` | ✅ | 通知与报告 |
| `xy_export_job` / `xy_export_download_log` / `xy_data_request` / `xy_data_lock` | ✅ | 导出/下载日志/数据申请/锁库 |
| `xy_audit_event` | ✅ | 追加型审计 |

**与 Admin.NET 系统表关联**：✅ 正确。被试通过 `XyParticipant.UserId(bigint)` 逻辑关联 `SysUser`，不强制真实外键，符合 `指令.md` 第五节第 10 条与"不修改系统表"约束。

**软删除与审计字段覆盖**：
- 可审计可软删表统一继承 `EntityBaseTenantOrgDel`（含 `CreateTime/UpdateTime/CreateUserId/UpdateUserId/TenantId/OrgId/IsDelete`）——✅ 覆盖学校、班级、被试、项目、量表、训练任务、风险等。
- **追加型表**（不可物理删除）正确选用 `EntityBaseId`（无软删/无审计列）：`XyTrainingTrial`、`XyTrainingQualityEvent`、`XyExportDownloadLog`、`XyAuditEvent`，符合"Trial 原始数据 / 审计不物理删除"。
- ⚠️ 轻微建议：`xy_training_trial` 数据量大，建议补 `(participant_id, create_time)` 或按 `session_id` 的覆盖索引用于科研长表导出（详见 3.7）。

### 3.2.2 后端实体（Entity）

源文件：`XinYi/Contexts/*/Entities/*.cs`（7 个上下文实体文件）+ `XinYi/Shared/CrossCuttingEntities.cs`（4 跨域实体）。原 `Entity/XyEntities.cs`（1,678 行）已冻结为 `.legacy.cs`。

- ✅ 每张 `xy_` 表均有对应 PascalCase 实体（`XySchool`…`XyAuditEvent`）。
- ✅ `[SugarTable]`/`[SugarColumn]`/`[SugarIndex]` 配置齐全，字段长度、可空、`ColumnDataType="text"`、`jsonb` 语义与 DDL 对齐。
- ✅ 基类选型合理：业务主表 `EntityBaseTenantOrgDel`；追加型 `EntityBaseId`（Trial/QualityEvent/DownloadLog/AuditEvent）。
- ✅ `XyTrainingTrial` 完整支持 `指令.md` 要求的 20 个字段（`ScheduledShowTime`/`ActualShowTime`/`TimingErrorMs`/`ReactionTimeMs`/`KeyPressed`/`IsCorrect`/`IsTimeout`/`IsFocusLost`/`IsVisibilityHidden`/`IsFullscreenExit`/`IsLongFrame`/`IsValidTrial`/`InvalidReason` 等），高精度时间用 `double`。
- ✅ 敏感字段在注释标注脱敏（`XyGuardianConsent.GuardianName`、`XyFollowupRecord.InterviewSummary`）。

**结论：实体层无缺口。** 唯一可选优化：`XyParticipant` 缺少 `XyAccountStatusEnum`/`XyParticipantStatusEnum` 之外的独立账号状态字段（账号启停复用 `SysUser.Status`，设计合理，无需新增）。

### 3.2.3 后端枚举（Enum）

源文件：`XinYi/Shared/Enums.cs`（20 个枚举）。原 `Enum/XyEnums.cs` 已冻结为 `.legacy.cs`。

`指令.md` 第六节要求的 17 个枚举**全部存在**，且每个枚举值均带 `[Description]`：

| 必需枚举 | 状态 | 必需枚举 | 状态 |
| --- | :--: | --- | :--: |
| `XyAccountStatusEnum` | ✅ | `XyRandomizationStatusEnum` | ✅ |
| `XyParticipantStatusEnum` | ✅ | `XyRiskLevelEnum` | ✅ |
| `XyConsentStatusEnum` | ✅ | `XyRiskAlertStatusEnum` | ✅ |
| `XyGuardianConsentStatusEnum` | ✅ | `XyDataRequestTypeEnum` | ✅ |
| `XyProjectStatusEnum` | ✅ | `XyDataRequestStatusEnum` | ✅ |
| `XyTaskTypeEnum` | ✅ | `XyExportJobStatusEnum` | ✅ |
| `XyTrainingCompletionStatusEnum` | ✅ | `XyDataLockStatusEnum` | ✅ |
| `XyScaleTimePointEnum`（命名为 TimePoint） | ✅ | `XyAuditEventTypeEnum` | ✅ |
| `XyRctGroupTypeEnum` | ✅ | 额外：`XyReviewStatusEnum`、`XySessionStatusEnum` | ✅ |

**注意点（非缺口，统一性建议）**：实体中项目/预警/导出/数据申请状态实际使用的是通用 `XyReviewStatusEnum`（而非各自专用枚举如 `XyProjectStatusEnum`/`XyExportJobStatusEnum`）。功能可用，但建议在 `xinyi_enum_dictionary.md` 标注"专用枚举为预留，运行时统一走 `XyReviewStatusEnum`"，避免后续误用。

### 3.2.4 后端 DTO（Input/Output）

源文件：`XinYi/Contexts/*/Dtos/*.cs`（9 文件）+ `XinYi/Shared/SharedDtos.cs`。原 `Dto/XyDtos.cs`（1,044 行）已冻结为 `.legacy.cs`。

按模块覆盖情况：

| 模块 | 分页 Input | 新增/编辑 Input | 详情/分页 Output | 脱敏 |
| --- | :--: | :--: | :--: | :--: |
| 通用 | `XyPageInput`/`XyIdInput` | — | — | — |
| 管理端 | ✅ | `AddXySchoolInput`/`UpdateXySchoolInput`/`AddXyClassInput`/`CreateXyStudentAccountInput`/`XyStudentAccountImportInput`… | `XyAdminSchoolOutput`(含 `ClassCount`)/`XyAdminClassOutput`(含 `ParticipantCount`/`TeacherName`)/`XyAdminTaskOutput`/`XyAdminScaleOutput`(含 `QuestionCount`)/`XyAdminConsentTemplateOutput`/`XyAdminGuardianConsentOutput`/`XyAdminStimulusOutput`/`XyAdminRiskRuleOutput`/`XyAdminAuditEventOutput` | ✅ 监护人/载荷 |
| 学生端 | — | `XyConsentSignInput`/`XyDeviceCheckInput`/`XyStartSessionInput`/`XyTrainingSessionUploadInput`/`XyTrainingTrialInput`/`XyScaleSubmitInput`/`XyDataRequestInput` | `XyClientMeOutput`/`XyTodayOutput`(含 `GatingStep`)/`XyClientConsentOutput`/`XyClientScaleTodoOutput`/`XyClientScaleDetailOutput` | ✅ |
| 教师端 | — | `XyRiskHandleInput`/`AddXyReferralInput` | `XyTeacherRiskListOutput`/`XyTeacherAttentionListOutput`/`XyTeacherClassTrainingTrendOutput`/`XyTeacherWeeklyReportOutput`/`XyTeacherDashboardOutput`/`XyTeacherReferralOutput`/`XyTeacherRecheckReminderOutput`/`XyTeacherParticipantSummaryOutput` | ✅ 匿名编号 |
| 科研端 | `XyPageInput` | `XyProjectMemberInput`/`XyParticipantStatusInput`/`XyRctGroupInput`/`XyRctRandomizeInput`/`XyDataLockInput`/`XyDataUnlockInput`/`XyExportApplyInput` | `XyProjectOutput`/`XyResearchParticipantOutput`(含 `IsMasked`)/`XyResearchTrainingSessionOutput`/`XyResearchTrialOutput`/`XyResearchScaleResponseOutput`/`XyRctGroupOutput`/`XyRctRandomizationOutput`/`XyRctBalanceReportOutput`/`XyResearchDataIntegrityOutput` | ✅ 全量 `IsMasked` |
| 合规端 | `XyPageInput` | `XyApproveInput`/`XyLogDownloadInput` | `XyComplianceDataRequestOutput`/`XyComplianceExportJobOutput`/`XyComplianceDownloadLogOutput`/`XyComplianceAuditEventOutput`/`XyComplianceConsentRecordOutput`/`XyComplianceGuardianConsentOutput`/`XyComplianceRiskAuditOutput`/`XyComplianceDataLockOutput` | ✅ |

- ✅ **不直接暴露 Entity**：敏感/跨角色接口均返回 Output DTO，科研/合规端带 `IsMasked` 脱敏标记。
- ✅ Input 校验完整（`[Required]`/`[MaxLength]`/`[Range]`），审批 `XyApproveInput.Remark`、锁库 `LockReason`、解锁 `Remark` 均强制。
- ✅ 原小缺口已补：`XyRctRandomizeInput` 已新增 `StratifyVariables` 分层变量输入，`Randomize` 调用 `XyStratify.GroupByStrata` 并将分层快照写入 `XyRctRandomizationOutput.StratifyJson`（详见 3.6 科研端）。

### 3.2.5 后端服务（Service）

源文件：`XinYi/Contexts/*/Services/*.cs`（7 个 AppService，当前静态扫描 144 个 HTTP 方法特性）+ `XinYi/Shared/XyAccessGuard.cs` + `XinYi/Shared/DataMasker.cs`。原 `Service/XyServices.cs`（4,473 行）已冻结为 `.legacy.cs`；路由兼容性须由 OpenAPI/API 键门禁持续验证。

| AppService（上下文） | 路由组 | 端点数 | 接口覆盖 |
| --- | --- | ---: | --- |
| `SchoolAppService`（SchoolManagement） | `XyAdmin` | 24 | ✅ 学校/班级/任务/计划/量表/同意模板/家长授权/刺激/对照/风险规则 page+save、审计 |
| `ParticipantAppService`（ParticipantManagement） | `XyAdmin` | 6 | ✅ 账号 create/import/reset/enable/disable、被试分页 |
| `ClientAppService`（Training） | `XyClient` | 17 | ✅ me/today/consent/device/training(session start/upload/finish)/scale(todo/detail/submit)/growth/report/data-request |
| `TeacherAppService`（Training） | `XyTeacher` | 12 | ✅ dashboard/summary/risk-list/training-trend/attention/inactive/recheck/risk handle/referral/weekly-report |
| `ResearchAppService`（ParticipantManagement） | `XyResearch` | 27 | ✅ project/member/participant/rct(group/randomize/lock/balance)/data-integrity/data-lock/session/trials/scale/export |
| `OperationAppService`（Operation） | `XyOperation` | 6 | ✅ dashboard(含中断率/平均时长/测评完成率)/retention/badge/ranking(匿名)/growth |
| `ComplianceAppService`（Compliance） | `XyCompliance` | 11 | ✅ data-request(page+approve+真实动作)/export(page+approve)/download-log/audit/consent/guardian/risk-audit/data-lock |

**重点闭环核查**：

- ✅ **学生端今日任务 `gatingStep` 状态机完整**：`ClientAppService.Today` 调用纯函数 `XyConsentGating.ResolveGatingStep(...)`，覆盖 `consent/guardian/risk_rest/device_check/baseline/training/completed/finished` 八态。
- ✅ **教师端风险闭环**：`risk/handle`（含转介触发强校验、复查 1~90 天）、`referral/create`、`recheck-reminders`（逾期标记 + 非诊断化建议）均落地。
- ✅ **科研 RCT**：`Randomize` 使用 `XyHash.DeterministicSeed`（SHA-256 派生，跨进程可复现）+ 按 `Ratio` 加权序列；`LockRct` 空组校验；`DataLock` 计算 SHA-256 摘要并写审计。
- ✅ **管理端账号**：`account/import` 生成 `xy_account_batch` 批次 + 成功/失败行明细；`reset-password`/`enable`/`disable` 复用 `SysUserService`，初始密码仅本次返回。
- ✅ **合规审批触发真实动作**：`ExecuteApprovedDataRequest` 按类型执行——导出→`Processing`；删除→被试 `Frozen`；退出→被试 `Withdrawn` + 同意 `Withdrawn` + 停用个人计划；并写审计。
- ✅ **审计与脱敏基础设施**：`XyAccessGuard`（角色/权限校验）、`XyDataMasker`（姓名/编号脱敏）已抽出为独立单元。
- ✅ **AOP 权限守卫（2026-07 落地）**：角色准入由 `[XyAuthorize(XyRole.Xxx)]` 特性在授权阶段统一拦截——`ClientAppService`=Student、`TeacherAppService`=Teacher、`SchoolAppService`/`ParticipantAppService`=Admin、`ComplianceAppService`=Compliance、`OperationAppService`=Operation 均类级标注；`ResearchAppService` 角色混合，30+ 方法逐一方法级标注（查询=Research、写操作=ResearchManager），**未**同时使用类级标注（避免 Filter AND 语义叠加）。数据范围校验（`EnsureTeacherClassAccess`/`EnsureResearchProjectAccess`/`EnsureProjectWritable`）保留在方法体内显式可读。

**原缺口现状（均已落地）**：
- ✅ 导出审批通过后由 `Job/XyExportJobWorker.cs` 真实生成 CSV 数据包并写回 `FileUrl`/`ExpireTime`，下载前落审计。
- ✅ 随机分组已写入分层变量快照（`StratifyJson`），由纯函数 `XyStratify` 驱动。
- ✅ 数据锁库写保护已在写入路径强制：`session/start|upload|finish`、`scale/submit`、科研分组/被试状态等入口均调用锁库守卫（`XyDataLockGuard.IsWriteForbidden`），拦截写入并落 `xy_audit_event`。

### 3.2.6 前端页面（Views）

源目录：`Web/src/views/xinyi-*`（**52 个 `.vue`**：admin 12 / client 9 / teacher 7 / research 9 / compliance 5 / operation 5 / training 5）。

| 模块 | 页面 | 状态 |
| --- | --- | :--: |
| 学生端 `xinyi-client` | today / training-center / scale-center / growth / report / consent / data / device-check / help / **message-center** | ✅ 10 页，今日任务按 `gatingStep` 渲染、测评真实逐题作答、消息中心消费 `notification/*` 端点 |
| 训练端 `xinyi-training` | nback / stroop / spatial-span / digit-backward / emotion-log | ✅ 5 任务入口 |
| 教师端 `xinyi-teacher` | dashboard / school-overview / class-board / risk-list / risk-handle / referral-record / weekly-report | ✅ 7 页 |
| 科研端 `xinyi-research` | project / participant / rct / control-content / training-data / trial-data / scale-data / data-lock / export | ✅ 9 页 |
| 管理端 `xinyi-admin` | account / audit / risk-rule / stimulus / consent-template / guardian-consent / content / training-plan | ✅ 8 页功能完整 |
| 管理端 `xinyi-admin` | school / grade-class / task / scale | ✅ **已补全 CRUD**（分页/搜索/编辑弹窗/字段列/`v-auth`） |
| 运营端 `xinyi-operation` | dashboard / points / badge / ranking / retention | ✅ 5 页（看板含中断率/平均时长/测评完成率） |
| 合规端 `xinyi-compliance` | data-request / export-approve / download-log / audit / risk-rule | ✅ 5 页 |

**重点核查**：
- ✅ 学生端 `today/index.vue` 按 `gatingStep` 动态渲染并一键跳转；`scale-center/index.vue` 已从占位改为真实逐题作答弹窗（全部作答后才可提交）。
- ✅ 运营看板含全部关键指标（中断率 `interruptionRate`、平均时长 `avgTrainingDurationMinutes`、测评完成率 `scaleCompletionRate`）。
- ✅ **4 个管理端页面已补全 CRUD**（原骨架已重写）：`school`（`classCount`/联系人/备注 + 分页 + 编辑/删除）、`grade-class`（学校/教师名称映射 + 分页 + 表单弹窗）、`task`（version 列 + `paramsJson`/`difficultyRuleJson` 编辑）、`scale`（`questionCount`/`version` 列 + 编辑弹窗）。
- ✅ **沉浸式 Layout 已落地**：`Web/src/layouts/TrainingLayout.vue` 全屏暗色布局存在，训练页（nback/stroop 等）已包裹 `training-engine/components/TrainingShell.vue`。
- ✅ **消息中心已落地**（2026-07 复核）：`xinyi-client/message-center/index.vue` + `ClientLayout` 顶部入口 + 菜单种子（`Id=1320100011101`），消费 `client/notification/list|read|read-all`。

### 3.2.7 前端 API 封装

源文件：`Web/src/api/xinyi/index.ts`（barrel 合并导出）+ `Web/src/api/xinyi/modules/*.ts`（client/admin/teacher/research/compliance/operation + base）。

- ✅ API 按上下文分散到 6 个 `modules/*.ts`，含 `scaleDetail`、`approveExport`、`dataIntegrity`、`releaseDataLock`、`recheckReminders`、`rctBalanceReport` 等接口；当前扁平键门验证 138 个键、9 组遗留重复在白名单内。后端 144 个 HTTP 方法特性与最终 OpenAPI/前端覆盖关系仍须由生成与契约门持续核对，禁止复用旧“103 个全部覆盖”数字。
- ✅ 统一走项目 `axiosInstance`（`/@/utils/axios-utils`），`unwrap` 自动解包 `res.data.result`。
- ✅ `saveSchool`/`saveClass` 按 `data.id` 自动切换 POST/PUT。
- ✅ 2026-08-19 复扫 XinYi API/页面/训练引擎未发现显式 `any`，专项 TypeScript 门通过；Controller/DTO 变更后仍必须运行 `pnpm run build-api-ps` 并复验生成契约。

### 3.2.8 训练引擎（Training Engine）

源目录：`Web/src/training-engine`（当前 42 个文件）。下列为核心目录结构摘要；新增 HRV、情绪动力学、校准、对象池、完整性与训练守卫文件已超出早期 31 文件清单：

```text
core/      clock.ts scheduler.ts trial-runner.ts adaptive.ts scoring.ts randomizer.ts quality-control.ts
runtime/   fullscreen.ts visibility.ts keyboard.ts pointer.ts audio.ts cache.ts uploader.ts
tasks/     nback/ emotional-stroop/ spatial-span/ digit-backward/ emotion-log/  （各 index.ts）
components/ TrainingShell.vue InstructionPanel.vue Countdown.vue FixationCross.vue StimulusStage.vue ResponseHint.vue BreakScreen.vue FeedbackPanel.vue
types/     task.ts session.ts trial.ts response.ts
```

| 蓝图要求 | 文件 | 状态 |
| --- | --- | :--: |
| `performance.now()` 高精度计时 | `core/clock.ts` | ✅ |
| `requestAnimationFrame` 调度 | `core/scheduler.ts` | ✅（待验证 rAF 绑定） |
| 切屏 `visibilitychange` | `runtime/visibility.ts` | ✅ |
| 失焦 `blur/focus` | `runtime/visibility.ts` | ✅ |
| 退出全屏 `fullscreenchange` | `runtime/fullscreen.ts` | ✅ |
| 长帧检测 | `core/quality-control.ts` | ✅ |
| 键盘/鼠标响应 | `runtime/keyboard.ts`/`pointer.ts` | ✅ |
| 本地缓存 | `runtime/cache.ts` | ✅（待确认 IndexedDB vs localStorage） |
| 上传补传/重试 | `runtime/uploader.ts` | ✅ |
| 五任务 MVP | `tasks/*` | ✅ N-back/Stroop/空间/数字倒背/情绪日志 |

**高级质控历史复核（2026-07-02 快照，已被 v2.3~v2.12 后续实现纪要覆盖，仅保留追溯）**：
- 视角一致性"虚拟银行卡校准"**未实现**（设备检测无物理尺寸校准步骤）。
- 数字倒背音频：`digit-backward/index.vue` 已用 `AudioContext` 提示音 + `speechSynthesis` TTS 播报（非 HTML5 `<audio>`）；**未实现** `AudioBuffer` 预解码真人音频与 `outputLatency` 遥测（`runtime/audio.ts` 仅存 `canPlayAudio` 探测）。
- Trial 上报 HMAC 防篡改**未实现**（`uploader.ts` 明文直传，仅断点补传）。
- 对象池 Zero-Allocation **未实现**（Trial 循环内仍即时创建对象）。
- HRV 接入**未实现**（全仓无 HRV 相关代码，对应 27A-G2）。**v2.1 范式反转**：接入以 **WEB 手工填入优先**（研究员/被试直接录入 RR 序列或已算好指标，纯函数后端复算），设备直连（蓝牙）降级为 P3 远期；完整代码见 **3.6A.3**。
- 后端自适应引擎（`XyNBackAdaptive`/`XyEmotionSafetyValve`）已存在且有单测，但 **Contexts 服务层零调用**（对应 27A-G3，前端 `core/adaptive.ts` 自行计算，难度推荐未由后端下发）。

### 3.2.9 菜单、角色、权限种子数据

源文件：`SeedData/SysMenuSeedData.cs`、`XySysRoleSeedData.cs`、`XySysRoleMenuSeedData.cs`。

- ✅ **菜单**：1 根目录 + 7 个一级目录（学生端/训练任务/教师端/科研端/管理配置/运营分析/合规审计）+ ~50 菜单 + ~80 个按钮权限（`AddApiButtons`），`Component` 路径与真实 `.vue` 一一对应（如 `/xinyi-client/today/index` → `xinyi-client/today/index.vue`）。
- ✅ **角色**：`XySysRoleSeedData` 创建全部 10 个角色，`DataScope` 选型正确（学生 `Self`、教师/科研 `Define`、系统管理员 `All`、Demo `Self`）。
- ✅ **权限码**：`指令.md` 第七节 28 个权限码全部覆盖，并细化到按钮级（如 `xinyi:admin:school:page`/`xinyi:admin:account:reset-password`）。
- ✅ **幂等性**：菜单/角色用固定 `Id`，角色菜单映射用 `CommonUtil.GetFixedHashCode($"{roleId}{menuId}", ...)` 生成稳定主键，可重复执行不重复插入。
- ⚠️ 轻微不一致：`compliance/risk-rule` 菜单权限码为 `xinyi:admin:audit`（复用），建议改为 `xinyi:compliance:audit` 保持端内一致（非阻塞）。

---

## 3.3 缺口分析与优先级（P0/P1/P2）

> 划分原则：**P0 = 阻塞试点验收**；**P1 = 重要、试点期内补齐**；**P2 = 工程化优化、可迭代**。

### P0（历史缺口清单；当前发布门仅以文首 v2.17 与 `docs/CURRENT-STATUS.md` 为准）

| # | 缺口 | 状态 | 落地说明 |
| --: | --- | --- | --- |
| P0-1 | 管理端 `school`/`grade-class`/`task`/`scale` 四页 CRUD | ✅ 已完成 | 分页/搜索/编辑弹窗/DTO 字段列/`v-auth` 全部补齐 |
| P0-2 | 后端构建验证（SDK `10.0.303` + `net10.0`） | ✅ 本轮通过 | 两处 `dotnet --version` 均为 `10.0.303`；Application/全解决方案构建 0 error，旧版构建数字未复用 |
| P0-3 | 可重复执行的试点种子数据 | ✅ 已完成 | `XyPilotSeedData.cs` 幂等生成全链路演示数据 |

### P1（试点期内补齐）

| # | 缺口 | 影响面 | 建议顺序 |
| --: | --- | --- | --- |
| P1-1 | 导出文件生成队列（Sundial Job CSV） | ✅ 已完成 | `XyExportJobWorker` 生成 CSV 并写回 `FileUrl` |
| P1-2 | 数据锁库写入路径强制保护 | ✅ 已完成 | 写入入口调用 `XyDataLockGuard`，拦截并落审计 |
| P1-3 | RCT 分层变量配置 + 随机记录快照 | ✅ 已完成 | `XyStratify` + `StratifyJson` 快照 + 前端多选 UI |
| P1-4 | 训练端沉浸式 Layout | ✅ 已完成 | `TrainingLayout.vue` + `TrainingShell.vue` |
| P1-6 | 演示账号（`xinyi_demo_viewer`）仅脱敏数据强约束 | ✅ 已完成 | Demo 不进入 `CanViewRawResearchData`，默认脱敏 |
| P1-5 | 端到端权限隔离 + 锁库保护自动化测试 | ✅ 已完成（v2.8 收口） | Domain 矩阵 + **`XyHttpForbiddenContractTests`** 契约；Live 403 环境开关（`XINYI_HTTP_IT=1`）；WebApplicationFactory 全宿主降为 P2 |
| P1-7 | AOP 权限守卫（`[XyAuthorize]`） | ✅ 已完成 | 类级/方法级标注 + `[Obsolete]` 迁移完成，见 3.2.5 |
| P1-8 | 星尘衰减规则（表驱动） | ✅ 已完成 | `XyStardustPolicy` + `xy_point_rule`，见 3.6A.2 |

### V1.1 正式运营版差距（承接 `BLUE.MD` 27A，替代原 P2 清单）

| # | 差距项 | 优先级 | 实现方案 |
| --- | --- | :--: | --- |
| G1 | 训练引擎高级质控：视角校准 / Web Audio 预解码 / HMAC 防篡改上报 / 对象池 | ✅ 2026-07-09→v2.8 | **HMAC + Web Audio 串行引擎 + 全任务 guards/dispose + 键任务 TrialPool + digit/spatial 会话质控** 已落地；真人 AudioBuffer 素材与视角校准实测降为 P2/资产 |
| G2 | HRV 选配子研究模块（**WEB 手工填入优先**） | ✅ 2026-07-09 | `XyHrvMetrics` + 实体/DDL + `ResearchAppService.Hrv` + 科研页 + 学生布尔态 |
| G3 | 自适应引擎后端接线（`session/start` 下发难度推荐） | ✅ 2026-07-09 | `XyDifficultyRecommender` + `RecommendedDifficultyJson` + 前端消费 |
| G4 | 端到端权限隔离 + 锁库写保护自动化回归 | ✅ 2026-07-10 | Domain 矩阵 + 契约测试 + Live 骨架；与 P1-5 同口径收口 |
| G5 | 学生端消息中心 + 匿名榜 | ✅ | — |
| G6 | 主动对照组阅读任务全栈（taskType=6） | ✅ 2026-07-09 | `control-reading` 前端 + 种子 + Finish 0-Trial 语义 |
| G7 | 导出合规链收尾：CSV 水印行 + 过期文件物理清理 | P2 | 3.12 #11 |
| G8 | 周测/阶段量表按计划时点调度 | P2 | 3.12 #10 |
| G9 | 前端 API 类型化（`types.ts` 强类型化） | P2 | 3.12 P2-3 |
| — | Excel 导入/账号发放表导出/首登强制改密；依赖告警登记（不升级） | P2 | 原 P2-2 / P2-5 保持 |

### 缺口可视化（按完成度）

```mermaid
graph LR
    subgraph 已闭环["✅ V1.0 已闭环 + DDD 物理拆分"]
        A1[DDL 40表]
        A2[Contexts 实体/枚举/DTO]
        A3[7 AppService / 103 API]
        A4[Domain 函数式核心 + 单测基线]
        A5[菜单/12角色/权限种子 + 试点/测试账号种子]
        A6[训练引擎 MVP + 沉浸式 Layout + IndexedDB 补传]
        A7[gating/风险词/星尘衰减/RCT分层/锁库写保护/导出 CSV/AOP 权限]
    end
    subgraph V11["V1.1 正式运营差距（本计划执行目标）"]
        G1[G1 高级质控]
        G2[G2 HRV 接入]
        G3[G3 自适应接线]
        G4[G4 自动化回归]
        G5[G5 消息中心]
    end
    已闭环 --> V11
```

---

## 3.4 DDD 领域模型重构建议

> 现状：`XinYi/Domain/` 已抽出函数式领域核心（`XyDomain.cs`、`XyAdaptiveEngine.cs`、`XyFeedbackGenerator.cs`），且已按 `分层.md` 完成**按限界上下文的物理拆分**（`Contexts/{SchoolManagement,ParticipantManagement,Training,ScaleAssessment,RiskManagement,Compliance,Operation}` + `Shared/`）。本节建议多数已落地，保留作为领域边界固化与后续演进参考。

### 3.4.1 限界上下文（Bounded Context）

心忆轻训应被视作四个限界上下文的协作，而非单一 CRUD 系统：

```mermaid
flowchart TB
    subgraph 训练上下文["训练上下文 Training BC"]
        TS[XyTrainingSession 聚合根]
        TT[XyTrainingTrial 实体]
        TQ[XyTrainingQualityEvent]
        TS --> TT
        TS --> TQ
    end
    subgraph 科研上下文["科研 RCT 上下文 Research BC"]
        PJ[XyProject 聚合根]
        PA[XyParticipant]
        RG[XyRctGroup]
        RR[XyRandomizationRecord]
        DL[XyDataLock]
        PJ --> PA
        PJ --> RG
        PJ --> DL
    end
    subgraph 干预安全上下文["干预安全上下文 Safety BC"]
        RA[XyRiskAlert 聚合根]
        FU[XyFollowupRecord]
        RF[XyReferralRecord]
        RA --> FU
        RA --> RF
    end
    subgraph 合规上下文["合规上下文 Compliance BC"]
        DR[XyDataRequest 聚合根]
        EJ[XyExportJob]
        EL[XyExportDownloadLog]
        AE[XyAuditEvent]
        EJ --> EL
    end
    训练上下文 -. 领域事件 .-> 干预安全上下文
    科研上下文 -. 锁库约束 .-> 训练上下文
    干预安全上下文 -. 审计 .-> 合规上下文
```

### 3.4.2 聚合根识别

| 聚合根 | 内部实体/值对象 | 不变量（Invariant） |
| --- | --- | --- |
| `XyParticipant` | 知情同意状态、监护授权状态、风险等级、生命周期状态 | 未成年人未授权不得 `Training`；状态流转须经 `XyParticipantStateMachine` |
| `XyProject` | `XyProjectMember`、`XyRctGroup`、`XyDataLock` | 锁库后原始数据只读；分组锁定后不可改 `Ratio` |
| `XyTrainingSession` | `XyTrainingTrial`、`XyTrainingQualityEvent` | Trial 异常只标记不删除；Session 汇总须由 Trial 派生 |
| `XyRiskAlert` | `XyFollowupRecord`、`XyReferralRecord` | 预警必须处理留痕；转介须先有处理意见 |
| `XyDataRequest` | （引用 `XyExportJob`） | 审批通过才执行业务动作；动作须写审计 |

> 当前 `XyParticipantStateMachine`（`XyDomain.cs:17-84`）已实现合法状态转换表，是聚合不变量的优秀范例。建议把"锁库只读""分组锁定不可改"也下沉为同类纯函数守卫（见 3.6 科研端）。

### 3.4.3 领域事件（Domain Events）

建议引入轻量领域事件（可复用 Admin.NET 既有 `EventBus`/Furion `IEventPublisher`，**不引入新依赖**），把"副作用扇出"从主流程解耦：

| 领域事件 | 触发点 | 订阅者动作 |
| --- | --- | --- |
| `ConsentSignedEvent` | `XyClientService.SignConsent` | 推进被试状态、写审计 |
| `BaselineCompletedEvent` | `SubmitScale`(T0) | 被试 `PendingBaseline → Training` |
| `TrainingSessionFinishedEvent` | `FinishSession` | 发放星尘、刷新成长、生成周报快照 |
| `RiskAlertTriggeredEvent` | `EvaluateRiskRules` | 通知教师、限制高负荷训练、写审计 |
| `DataLockedEvent` | `DataLock` | 标记项目只读、关联后续导出版本 |
| `ExportApprovedEvent` | `ApproveExport` | 入队 Sundial 生成任务 |

> 落地建议：首期可"轻事件"——在应用层方法末尾显式调用订阅逻辑（保持 Imperative Shell 清晰），避免过度工程化；待订阅者增多再迁移到 EventBus。

### 3.4.4 策略模式与配置化规则

| 可变规则 | 现状 | 建议 |
| --- | --- | --- |
| 难度自适应 | `XyAdaptiveEngine.cs` + 任务 `DifficultyRuleJson` | ✅ 已配置化，保持 |
| 风险判定 | `XyRiskRule.RuleJson`（`{"minScore":N}`） | ✅ 表驱动；建议扩展为 `{"questionCode":"Q9","op":">=","value":2}` 规则数组 + 策略解析器 |
| 风险动作建议 | `XyRiskAssessment.SuggestedAction`（纯函数 switch） | ✅ 保持；如需免发版可迁移到字典表 |
| 积分发放 | `XyPointRule`（编码/分值/每日上限） | ✅ 表驱动；建议补"连续奖励/衰减"策略 |

---

## 3.5 函数式 & 不可变架构落地指南

> 当前项目**已采用 Functional Core + Imperative Shell**，本节是固化与扩展指南，与用户既定架构偏好一致。

### 3.5.1 后端：纯函数核心（Functional Core）

`XyDomain.cs` 已是范本，所有方法无副作用、确定性、可单测：

- `XyParticipantStateMachine`：状态转换表 + `CanTransition/Transition`。
- `XyConsentGating.ResolveGatingStep`：今日任务八态门控（前端只消费字符串，规则不散落页面）。
- `XyTrialValidity.Evaluate / DetectSuspiciousPattern`：Trial 有效性 + 反作弊（100ms/3000ms 阈值、连续相同 RT、过快占比）。
- `XyRiskAssessment.AssessByScore / AdjustForUpwardTrend / AdjustForEmotionLog`：风险分级纯函数。
- `XyHash.Sha256 / DeterministicSeed`：签署指纹、锁库摘要、可复现随机种子。

**扩展约束**：
1. 新增"复杂公式/阈值/状态流转/权限动作判定"一律先写为 `XinYi/Domain` 下的 `static` 纯函数。
2. 纯函数**禁止**注入 `ISqlSugarClient`、`IHttpContextAccessor`、`DateTime.Now`（时间由调用方传入），保证可复现、可审计。
3. 副作用（DB 读写、审计、通知、文件、Sundial）只允许出现在 `Service`（Imperative Shell）。

### 3.5.2 后端：不可变 DTO（C# record）

当前 DTO 为可变 `class`。建议**新增/重构 DTO 优先用 `record`/`init`**（不强制一次性重写存量，避免无谓改动）：

```csharp
// 推荐：不可变输入，构造后字段只读，杜绝服务层意外篡改入参
public record XyRctRandomizeInput
{
    public required long ProjectId { get; init; }
    public required string RandomSeed { get; init; }
    // 新增：分层变量（P1-3），不可变数组
    public IReadOnlyList<string> StratifyVariables { get; init; } = Array.Empty<string>();
}
```

### 3.5.3 前端：Pinia 单向数据流 + 不可变更新

- store 中**不要**就地 mutate 复杂对象，使用替换式更新（`state.x = { ...state.x, ...patch }`）。
- 训练引擎 Trial 数据使用**只读结构**，运行期不修改既有 Trial（异常只追加标记字段），与 `profession.md` 对象池/零分配建议一致。

```typescript
// training-engine/types/trial.ts —— Trial 建议为只读结构
export interface ReadonlyTrial {
  readonly trialIndex: number;
  readonly scheduledShowTime: number;
  readonly actualShowTime: number;
  readonly reactionTimeMs: number;
  readonly isValidTrial: boolean;
  readonly invalidReason: string;
}
// 标记无效：返回新对象，不修改原 Trial（不可变更新）
export const markInvalid = (t: ReadonlyTrial, reason: string): ReadonlyTrial =>
  ({ ...t, isValidTrial: false, invalidReason: reason });
```

---

## 3.6 详细实现方案（按模块）

> 每个缺口提供：**需求描述 / 应用场景 / 注意点 / 后端代码 / 前端代码 / 测试**。后端能力**多数已就绪**（DTO + Service 已落地），故 P0-1 主要是**前端消费已有接口**。所有代码可直接复制运行（环境阻塞除外）。

### 3.6.1【P0-1】管理端 4 个页面补全 CRUD

**需求描述**：`school`、`grade-class`、`task`、`scale` 四页从早期骨架升级为标准 CRUD（分页、搜索、新增/编辑弹窗、DTO 新增字段列、`v-auth` 按钮权限），与 `views/system/user/index.vue` 风格一致。

**应用场景**：学校管理员/系统管理员在"管理配置"下维护学校、班级、训练任务、量表，是试点前置配置能力。

**注意点**：
- 后端 Output DTO（`XyAdminSchoolOutput.ClassCount`、`XyAdminClassOutput.ParticipantCount/TeacherName`、`XyAdminTaskOutput.Version`、`XyAdminScaleOutput.QuestionCount`）**已就绪**，前端只需消费。
- 所有写按钮用 `v-auth`；任务/量表参数用 JSON `textarea`，**不硬编码**。
- 分页统一 `{ page, pageSize }`，返回 `{ items, total }`（`SqlSugarPagedList` 解包后）。

**后端代码**：无需新增（接口已存在）。仅建议补两个删除 wrapper（见前端）。若需要班级删除，后端 `XyAdminService` 已有 `school` 删除 `[HttpDelete("school/{id:long}")]`，班级删除可按需补（可选）。

**前端代码 1 —— `Web/src/api/xinyi/index.ts` 补删除/年级 wrapper（追加到 admin 区块）**：

```typescript
// 学校删除（后端已有 [HttpDelete("school/{id:long}")]）
deleteSchool: (id: number | string) => xinyiApi.delete(`/api/xinyi/admin/school/${id}`),
// 班级删除（如后端补 [HttpDelete("class/{id:long}")] 后启用）
deleteClass: (id: number | string) => xinyiApi.delete(`/api/xinyi/admin/class/${id}`),
```

**前端代码 2 —— `Web/src/views/xinyi-admin/school/index.vue`（完整替换）**：

```vue
<template>
	<XinyiSection title="学校管理" subtitle="管理学校中心与数据权限归属。">
		<template #actions>
			<el-button v-auth="'xinyi:admin:school'" type="primary" icon="ele-Plus" @click="openDialog()">新增学校</el-button>
		</template>

		<!-- 搜索栏：按学校名称模糊查询 -->
		<el-form :inline="true" :model="query" class="xy-search">
			<el-form-item label="学校名称">
				<el-input v-model="query.keyword" placeholder="名称/编码" clearable @keyup.enter="reload" />
			</el-form-item>
			<el-form-item>
				<el-button type="primary" icon="ele-Search" @click="reload">查询</el-button>
			</el-form-item>
		</el-form>

		<!-- 列表：补 contactPhone、classCount 两列（来自 XyAdminSchoolOutput） -->
		<el-table v-loading="loading" :data="rows" border stripe>
			<el-table-column prop="name" label="学校名称" min-width="160" />
			<el-table-column prop="code" label="编码" width="140" />
			<el-table-column prop="contactName" label="联系人" width="120" />
			<el-table-column prop="contactPhone" label="联系电话" width="140" />
			<el-table-column prop="classCount" label="班级数" width="90" align="center" />
			<el-table-column prop="remark" label="备注" min-width="160" show-overflow-tooltip />
			<el-table-column label="操作" width="160" fixed="right">
				<template #default="{ row }">
					<el-button v-auth="'xinyi:admin:school'" link type="primary" @click="openDialog(row)">编辑</el-button>
					<el-button v-auth="'xinyi:admin:school'" link type="danger" @click="remove(row)">删除</el-button>
				</template>
			</el-table-column>
		</el-table>

		<!-- 分页 -->
		<el-pagination
			class="xy-pager"
			background
			layout="total, prev, pager, next, sizes"
			:total="total"
			:current-page="query.page"
			:page-size="query.pageSize"
			:page-sizes="[10, 20, 50]"
			@current-change="onPage"
			@size-change="onSize"
		/>

		<!-- 新增/编辑弹窗 -->
		<el-dialog v-model="visible" :title="form.id ? '编辑学校' : '新增学校'" width="520px">
			<el-form ref="formRef" :model="form" :rules="rules" label-width="92px">
				<el-form-item label="学校名称" prop="name"><el-input v-model="form.name" maxlength="128" /></el-form-item>
				<el-form-item label="学校编码" prop="code"><el-input v-model="form.code" maxlength="64" :disabled="!!form.id" /></el-form-item>
				<el-form-item label="联系人"><el-input v-model="form.contactName" maxlength="64" /></el-form-item>
				<el-form-item label="联系电话"><el-input v-model="form.contactPhone" maxlength="32" /></el-form-item>
				<el-form-item label="备注"><el-input v-model="form.remark" type="textarea" :rows="2" maxlength="256" /></el-form-item>
			</el-form>
			<template #footer>
				<el-button @click="visible = false">取消</el-button>
				<el-button v-auth="'xinyi:admin:school'" type="primary" :loading="saving" @click="save">保存</el-button>
			</template>
		</el-dialog>
	</XinyiSection>
</template>

<script lang="ts" setup name="xinyiAdminSchool">
import { onMounted, reactive, ref } from 'vue';
import { ElMessage, ElMessageBox, type FormInstance, type FormRules } from 'element-plus';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import { xinyiApi } from '/@/api/xinyi';

const loading = ref(false);
const saving = ref(false);
const rows = ref<any[]>([]);
const total = ref(0);
const visible = ref(false);
const formRef = ref<FormInstance>();
// 查询条件：分页 + 关键字
const query = reactive({ page: 1, pageSize: 20, keyword: '' });
// 表单：id 存在则为编辑
const form = reactive<any>({ id: 0, name: '', code: '', contactName: '', contactPhone: '', remark: '' });
const rules: FormRules = {
	name: [{ required: true, message: '请输入学校名称', trigger: 'blur' }],
	code: [{ required: true, message: '请输入学校编码', trigger: 'blur' }],
};

// 加载分页数据（后端返回 XyAdminSchoolOutput 列表）
const load = async () => {
	loading.value = true;
	try {
		const res = await xinyiApi.schoolPage({ page: query.page, pageSize: query.pageSize, keyword: query.keyword });
		rows.value = res?.items ?? [];
		total.value = res?.total ?? 0;
	} finally {
		loading.value = false;
	}
};
const reload = () => {
	query.page = 1;
	load();
};
const onPage = (p: number) => {
	query.page = p;
	load();
};
const onSize = (s: number) => {
	query.pageSize = s;
	query.page = 1;
	load();
};

// 打开弹窗：无参=新增，有 row=编辑（复制一份，避免直接改表格行）
const openDialog = (row?: any) => {
	Object.assign(form, { id: 0, name: '', code: '', contactName: '', contactPhone: '', remark: '' }, row ?? {});
	visible.value = true;
};

const save = async () => {
	await formRef.value?.validate();
	saving.value = true;
	try {
		await xinyiApi.saveSchool(form); // wrapper 按 id 自动 POST/PUT
		ElMessage.success('保存成功');
		visible.value = false;
		await load();
	} finally {
		saving.value = false;
	}
};

const remove = async (row: any) => {
	await ElMessageBox.confirm(`确认删除学校「${row.name}」？`, '提示', { type: 'warning' });
	await xinyiApi.deleteSchool(row.id);
	ElMessage.success('删除成功');
	await load();
};

onMounted(load);
</script>
```

**前端代码 3 —— `Web/src/views/xinyi-admin/task/index.vue`（完整替换，含编辑弹窗 + JSON 配置 + 版本列）**：

```vue
<template>
	<XinyiSection title="训练任务" subtitle="任务参数与难度规则使用 JSON 配置，避免硬编码。">
		<template #actions>
			<el-button v-auth="'xinyi:admin:task'" type="primary" icon="ele-Plus" @click="openDialog()">新增任务</el-button>
		</template>

		<el-table v-loading="loading" :data="rows" border stripe>
			<el-table-column prop="name" label="任务名称" min-width="160" />
			<el-table-column label="类型" width="120">
				<template #default="{ row }">{{ taskTypeText(row.taskType) }}</template>
			</el-table-column>
			<el-table-column prop="version" label="版本" width="100" />
			<el-table-column label="启用" width="90" align="center">
				<template #default="{ row }"><el-tag :type="row.isEnabled ? 'success' : 'info'">{{ row.isEnabled ? '启用' : '停用' }}</el-tag></template>
			</el-table-column>
			<el-table-column label="操作" width="120" fixed="right">
				<template #default="{ row }">
					<el-button v-auth="'xinyi:admin:task'" link type="primary" @click="openDialog(row)">编辑</el-button>
				</template>
			</el-table-column>
		</el-table>

		<el-pagination class="xy-pager" background layout="total, prev, pager, next" :total="total" :current-page="query.page" :page-size="query.pageSize" @current-change="onPage" />

		<el-dialog v-model="visible" :title="form.id ? '编辑训练任务' : '新增训练任务'" width="640px">
			<el-form ref="formRef" :model="form" :rules="rules" label-width="100px">
				<el-form-item label="任务名称" prop="name"><el-input v-model="form.name" maxlength="128" /></el-form-item>
				<el-form-item label="任务类型" prop="taskType">
					<el-select v-model="form.taskType" style="width: 100%">
						<el-option v-for="t in taskTypes" :key="t.value" :label="t.label" :value="t.value" />
					</el-select>
				</el-form-item>
				<el-form-item label="版本号"><el-input v-model="form.version" maxlength="32" placeholder="如 v1.0" /></el-form-item>
				<el-form-item label="任务参数JSON">
					<el-input v-model="form.paramsJson" type="textarea" :rows="4" placeholder='{"totalTrials":20,"stimulusMs":500,"responseWindowMs":2000}' />
				</el-form-item>
				<el-form-item label="难度规则JSON">
					<el-input v-model="form.difficultyRuleJson" type="textarea" :rows="4" placeholder='{"upRate":0.8,"downRate":0.5,"min":1,"max":3}' />
				</el-form-item>
				<el-form-item label="是否启用"><el-switch v-model="form.isEnabled" /></el-form-item>
			</el-form>
			<template #footer>
				<el-button @click="visible = false">取消</el-button>
				<el-button v-auth="'xinyi:admin:task'" type="primary" :loading="saving" @click="save">保存</el-button>
			</template>
		</el-dialog>
	</XinyiSection>
</template>

<script lang="ts" setup name="xinyiAdminTask">
import { onMounted, reactive, ref } from 'vue';
import { ElMessage, type FormInstance, type FormRules } from 'element-plus';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import { xinyiApi } from '/@/api/xinyi';

// 任务类型与后端 XyTaskTypeEnum 对齐（1=N-back 2=Stroop 3=空间 4=数字倒背 5=情绪日志 6=对照阅读）
const taskTypes = [
	{ label: 'N-back', value: 1 }, { label: '情绪Stroop', value: 2 }, { label: '空间导航', value: 3 },
	{ label: '数字倒背', value: 4 }, { label: '情绪日志', value: 5 }, { label: '主动对照阅读', value: 6 },
];
const taskTypeText = (v: number) => taskTypes.find((t) => t.value === v)?.label ?? v;

const loading = ref(false);
const saving = ref(false);
const rows = ref<any[]>([]);
const total = ref(0);
const visible = ref(false);
const formRef = ref<FormInstance>();
const query = reactive({ page: 1, pageSize: 20 });
const form = reactive<any>({ id: 0, name: '', taskType: 1, version: 'v1.0', paramsJson: '{"totalTrials":20}', difficultyRuleJson: '{}', isEnabled: true });
const rules: FormRules = {
	name: [{ required: true, message: '请输入任务名称', trigger: 'blur' }],
	taskType: [{ required: true, message: '请选择任务类型', trigger: 'change' }],
};

const load = async () => {
	loading.value = true;
	try {
		const res = await xinyiApi.taskPage({ page: query.page, pageSize: query.pageSize });
		rows.value = res?.items ?? [];
		total.value = res?.total ?? 0;
	} finally {
		loading.value = false;
	}
};
const onPage = (p: number) => { query.page = p; load(); };

const openDialog = (row?: any) => {
	Object.assign(form, { id: 0, name: '', taskType: 1, version: 'v1.0', paramsJson: '{"totalTrials":20}', difficultyRuleJson: '{}', isEnabled: true }, row ?? {});
	visible.value = true;
};

// 保存前校验 JSON 合法性，避免脏配置入库
const validateJson = (text: string, label: string) => {
	if (!text) return;
	try { JSON.parse(text); } catch { throw new Error(`${label} 不是合法 JSON`); }
};
const save = async () => {
	await formRef.value?.validate();
	try {
		validateJson(form.paramsJson, '任务参数JSON');
		validateJson(form.difficultyRuleJson, '难度规则JSON');
	} catch (e: any) {
		ElMessage.error(e.message);
		return;
	}
	saving.value = true;
	try {
		await xinyiApi.saveTask(form);
		ElMessage.success('任务已保存');
		visible.value = false;
		await load();
	} finally {
		saving.value = false;
	}
};

onMounted(load);
</script>
```

**前端代码 4 —— `scale/index.vue` 与 `grade-class/index.vue`（同模式要点，篇幅省略完整体）**：

- `scale/index.vue`：参照 task 页，表格补 `code`/`version`/`questionCount` 列 + 启用 Tag + 编辑弹窗（`ScoringRuleJson` 用 textarea）；保存调用 `xinyiApi.saveScale`。题目/选项维护可作为二级弹窗（调用待补的 `scale/question` 接口，列为 P2）。
- `grade-class/index.vue`：表格用 `teacherName`/`advisorName`（来自 `XyAdminClassOutput`）替代裸 `teacherUserId`；学校选择改为 `el-select`（数据来自 `schoolPage`）；补 `participantCount` 列、分页、编辑弹窗；保存调用 `xinyiApi.saveClass`（按 id 自动 POST/PUT）。

**测试（手工验收）**：
1. 以 `xinyi_school_admin` 登录 → 管理配置 → 学校管理：新增、编辑、删除、分页、班级数列均正常。
2. 训练任务：新增任务、编辑、JSON 非法时拦截、版本列展示正常。
3. 无 `xinyi:admin:task` 权限的角色：新增/编辑按钮不显示（`v-auth` 生效）。

### 3.6.2【P1-2】数据锁库写入路径强制保护（合规红线）

**需求描述**：项目锁库后，`session/upload`、`scale/submit`、被试状态变更等写入必须被拒绝（`指令.md` 第三节第 20 条、第十二节"锁库后原始数据不可直接改"）。当前 `DataLock` 已生成锁库记录，但写入端未校验。

**应用场景**：科研负责人锁库后，任何学生端补传、管理端改动原始数据的请求应 Fail Fast 返回拒绝并写审计。

**注意点**：用纯函数判定（Functional Core），副作用（查锁库、写审计）在 Service；非诊断化、Fail Fast、不吞异常。

**后端代码 1 —— `XinYi/Domain/XyDomain.cs` 追加锁库守卫纯函数**：

```csharp
/// <summary>
/// 数据锁库领域守卫。纯函数：仅根据"是否存在生效锁"判定写入是否被禁止。
/// </summary>
public static class XyDataLockGuard
{
    /// <summary>
    /// 判断项目是否处于禁止写入原始数据的锁定态。
    /// </summary>
    /// <param name="hasActiveLock">该项目是否存在 IsLocked=true 的锁库记录</param>
    /// <returns>true 表示禁止写入原始训练/测评数据</returns>
    public static bool IsWriteForbidden(bool hasActiveLock) => hasActiveLock;
}
```

**后端代码 2 —— `XinYi/Service/XyServices.cs` 在写入入口校验（以学生端上传为例）**：

```csharp
// 在 XyClientService 内新增私有守卫（Imperative Shell：查库 + 抛错）
private async Task EnsureProjectNotLocked(long projectId)
{
    // 副作用：查询是否存在生效锁库记录
    var hasActiveLock = await _db.Queryable<XyDataLock>()
        .AnyAsync(u => u.ProjectId == projectId && u.IsLocked);

    // 纯函数判定 + Fail Fast（业务异常由全局异常处理器脱敏）
    if (XyDataLockGuard.IsWriteForbidden(hasActiveLock))
        throw Oops.Oh("该项目数据已锁库，原始数据不可写入。如需修改请先申请解锁。");
}

// 在 UploadSession / SubmitScale 方法体最前面调用：
//   var participant = await GetCurrentParticipant();
//   await EnsureProjectNotLocked(participant.ProjectId);
```

> 同理在 `XyAdminService` 改动被试原始档案、`XyResearchService.UpdateParticipantStatus` 等写入路径前置该校验。`ReleaseDataLock`（已存在）作为解锁审批出口，解锁须填原因并写审计（已实现）。

**测试**：见 3.8 后端单测 `XyDataLockGuardTests` 与集成测试"锁库后上传被拒绝"。

---

### 3.6.3【P1-1】导出文件生成队列（Sundial 异步任务）

**需求描述**：合规审批通过导出申请后，进入异步生成队列，生成脱敏数据包到私有存储，产出带过期时间的临时下载链接（`profession.md` 4.2、`指令.md` 第十五节）。当前仅状态流转。

**应用场景**：PI 审批科研导出 → 系统异步打包 → 研究者在有效期内下载 → 下载落 `xy_export_download_log`。

**注意点**：复用 Admin.NET 既有 `Sundial`（已在 `Startup` 注册），**不引入新依赖**；首期可"同步占位 + 任务骨架"，逐步接 OSS；导出内容**必须脱敏**（复用 `XyDataMasker`）。

**后端代码 —— 新增 `XinYi/Job/XyExportJobWorker.cs`（Sundial 周期任务骨架）**：

```csharp
using Furion.Schedule;
using Microsoft.Extensions.DependencyInjection;

namespace Admin.NET.Application;

/// <summary>
/// 心忆轻训导出任务后台 Worker（Sundial）。
/// 周期扫描"已通过待生成"的导出任务，生成脱敏数据包并置为已完成。
/// </summary>
[JobDetail("xy_export_worker", Description = "心忆轻训导出生成", GroupName = "xinyi", Concurrent = false)]
[PeriodSeconds(30, TriggerId = "xy_export_trigger", Description = "每30秒轮询一次")]
public class XyExportJobWorker : IJob
{
    private readonly IServiceScopeFactory _scopeFactory;
    public XyExportJobWorker(IServiceScopeFactory scopeFactory) => _scopeFactory = scopeFactory;

    public async Task ExecuteAsync(JobExecutingContext context, CancellationToken stoppingToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ISqlSugarClient>();

        // 取一批"已通过、未生成、未过期"的导出任务（Approved → Processing 已在审批时置位）
        var jobs = await db.Queryable<XyExportJob>()
            .Where(u => u.Status == XyReviewStatusEnum.Processing)
            .Take(5).ToListAsync();

        foreach (var job in jobs)
        {
            try
            {
                // TODO: 1) 按 DatasetType 拉取数据；2) 走 XyDataMasker 脱敏；3) 生成 Excel/Zip；
                //       4) 上传私有 OSS，得到对象 key；首期可先写本地受控目录。
                job.Status = XyReviewStatusEnum.Completed;      // 生成完成
                job.ExpireTime = DateTime.Now.AddDays(7);        // 临时链接 7 天有效
                await db.Updateable(job).ExecuteCommandAsync();

                // 写审计（追加型）
                await db.Insertable(new XyAuditEvent
                {
                    ProjectId = job.ProjectId,
                    Action = "ExportGenerated",
                    Summary = $"导出任务 {job.Id} 数据集 {job.DatasetType} 生成完成",
                    EventTime = DateTime.Now
                }).ExecuteCommandAsync();
            }
            catch (Exception ex)
            {
                // Fail Fast 但不阻断整批：标记关闭并审计，由人工复核
                job.Status = XyReviewStatusEnum.Closed;
                await db.Updateable(job).ExecuteCommandAsync();
                await db.Insertable(new XyAuditEvent { ProjectId = job.ProjectId, Action = "ExportFailed", Summary = ex.Message, EventTime = DateTime.Now }).ExecuteCommandAsync();
            }
        }
    }
}
```

> 说明：Furion `[JobDetail]`/`[PeriodSeconds]` 注册即生效（项目已 `AddSchedule`）。下载接口 `LogExportDownload`（已存在）在用户实际下载时落日志；前端"科研导出/下载日志"页已就绪，仅需在导出完成后展示下载入口。

---

### 3.6.4【P1-3】RCT 分层变量配置与随机记录快照

**需求描述**：随机分组时按分层变量（性别、年龄段等）分层随机，并把分层快照写入 `XyRandomizationRecord.StratifyJson`，支持分组平衡分层追溯（`BLUE.MD` 16.3、`指令.md` 第十二节）。

**应用场景**：PI 配置分层变量 → 执行分层随机 → 平衡报告按层展示。

**注意点**：分层随机是科研严谨性核心；随机种子须可复现（已用 `XyHash.DeterministicSeed`）；分层快照不可变。

**后端代码 —— DTO 与服务增量（要点）**：

```csharp
// 1) XyDtos.cs：随机输入补分层变量（建议 record，不可变）
public class XyRctRandomizeInput
{
    [Required] public long ProjectId { get; set; }
    [Required, MaxLength(64)] public string RandomSeed { get; set; }
    /// <summary>分层变量字段名，如 ["gender","ageRange"]；为空则简单随机</summary>
    public List<string> StratifyVariables { get; set; } = new();
}

// 2) XyResearchService.Randomize：分层分桶后逐桶按 Ratio 加权随机，写入分层快照
//    伪代码（保持 Functional Core：分桶/加权序列为纯函数，写库为 Shell）
//    var buckets = XyStratify.GroupByStrata(participants, input.StratifyVariables); // 纯函数
//    foreach (bucket) { var seq = XyStratify.WeightedSequence(groups, seed+bucketKey); ... }
//    record.StratifyJson = JSON(被试的分层取值快照);
```

**前端代码 —— `xinyi-research/rct/index.vue` 增量**：分组配置区补"分层变量"多选（`gender`/`ageRange`），随机记录表格补"分层快照"列展示 `stratifyJson`。

---

### 3.6.5【P1-4】学生端/训练端独立沉浸式 Layout

**需求描述**：学生端低干扰、训练页全屏沉浸（`BLUE.MD` 4.3、`指令.md` 第八节第 11/12 条）。当前菜单 `Component=Layout` 复用标准后台框架。

**应用场景**：学生进入训练时隐藏后台侧边栏/标签栏，进入近全屏专注态。

**注意点**：不改 Admin.NET 核心路由机制；通过**独立路由 + 训练专用包裹组件**实现，训练页已有 `training-engine/components/TrainingShell.vue` 可作为全屏容器。

**前端代码 —— 训练页用 TrainingShell 包裹并请求全屏（要点）**：

```vue
<!-- xinyi-training/nback/index.vue 外层包裹（要点） -->
<template>
  <TrainingShell @exit="onExit">
    <!-- N-back 训练运行时 -->
  </TrainingShell>
</template>
<script setup lang="ts">
import TrainingShell from '/@/training-engine/components/TrainingShell.vue';
import { requestFullscreen } from '/@/training-engine/runtime/fullscreen';
import { onMounted } from 'vue';
onMounted(() => requestFullscreen(document.documentElement)); // 进入即请求全屏
const onExit = () => { /* 退出全屏 + 返回今日任务 */ };
</script>
```

> 进阶（可选）：新增 `Web/src/layout/xinyi/TrainingLayout.vue` 与独立路由表项（不挂到后台主框架），在 `router` 中为 `/xinyi/training/*` 指定该 Layout。首期用 `TrainingShell` + 全屏 API 即可满足"近全屏沉浸"。

---

### 3.6.6【P0-3 配套】风险规则可扩展策略（增强）

当前 `XyRiskRule.RuleJson` 仅支持 `{"minScore":N}`。建议扩展为规则数组 + 策略解析（保持表驱动、免发版）：

```csharp
// XinYi/Domain/XyRiskRuleEngine.cs（纯函数解析，Shell 负责查规则与建预警）
public static class XyRiskRuleEngine
{
    public record RiskCondition(string Field, string Op, decimal Value); // 不可变条件
    /// <summary>判定一组条件是否命中（AND 语义）。totalScore 与按题得分由调用方提供。</summary>
    public static bool IsHit(IReadOnlyList<RiskCondition> conditions, decimal totalScore, IReadOnlyDictionary<string, decimal> questionScores)
    {
        foreach (var c in conditions)
        {
            var actual = c.Field == "TotalScore" ? totalScore : (questionScores.TryGetValue(c.Field, out var v) ? v : 0m);
            var ok = c.Op switch { ">=" => actual >= c.Value, ">" => actual > c.Value, "==" => actual == c.Value, _ => false };
            if (!ok) return false;
        }
        return true;
    }
}
```

> 兼容旧格式：解析时若仅有 `minScore`，转为单条件 `("TotalScore", ">=", minScore)`。

---

## 3.6A V1.1 重难点完整可运行代码（G1~G4）

> 本节是 V1.1 的**核心交付**：把 `BLUE.MD` 27A（G1 高级质控 / G2 HRV 手工 / G3 自适应接线 / G4 回归）与已落地的星尘衰减规则，落成**完整、可直接复制运行的实际代码**（非伪代码）。
>
> **架构纪律**：所有“复杂公式/阈值/状态判定”一律先落 `XinYi/Domain/` 纯函数（Functional Core），副作用（DB/审计/通知/加密密钥读取）只出现在 `Contexts/*/Services` 应用层（Imperative Shell）。前端训练引擎沿用既有 `training-engine/{core,runtime,components,tasks}` 结构，`core/` 保持纯函数、`runtime/` 承接浏览器副作用。
>
> **落地顺序建议**：G1.4 对象池 → G1.1 校准 → G1.2 音频 → G1.3 HMAC → G3 自适应接线 → G2 HRV → G4 回归。互不阻塞，可并行。

### 3.6A.1【G1】训练引擎高级质控（对应 `BLUE.MD` 10.7）

四项能力：视角一致性校准、Web Audio 精确播放、Trial 上报防篡改、对象池零分配。

#### 3.6A.1.1 视角一致性校准（虚拟银行卡校准法，10.7.1）

**需求描述**：Web 端设备像素比（DPR）与显示器物理尺寸各异，同样 `100px` 在不同屏幕物理大小不同，破坏刺激物视角一致性。用标准卡片（ISO/IEC 7810 ID-1，85.6mm×53.98mm）贴屏对齐，换算 `pixelsPerMm`，让 N-back/空间导航按物理毫米渲染。

**注意点**：换算逻辑是纯函数（可单测）；采集/缓存/DPR 漂移判定分离；未校准允许训练但标记 `source=none`，分析层可分组。

**前端代码 1 —— `Web/src/training-engine/core/calibration.ts`（纯函数核心，新增）**：

```typescript
// 视角一致性校准纯函数（Functional Core）。依据 BLUE.MD 10.7.1 / profession.md 2.1。
// 由银行卡对齐后的像素宽换算每毫米像素数；所有函数无副作用、确定性、可单测。

/** ISO/IEC 7810 ID-1 标准卡片宽度（毫米） */
export const ID1_CARD_WIDTH_MM = 85.6;
/** ID-1 标准卡片高度（毫米），用于等比矩形 */
export const ID1_CARD_HEIGHT_MM = 53.98;

export interface CalibrationSnapshot {
	/** 用户对齐后矩形像素宽度（CSS px） */
	rectWidthPx: number;
	/** 每毫米像素数 = rectWidthPx / 85.6 */
	pixelsPerMm: number;
	/** 采集时的设备像素比 */
	devicePixelRatio: number;
	/** 采集时的屏幕逻辑分辨率快照 */
	screenWidth: number;
	screenHeight: number;
	/** 采集时间（ISO 字符串） */
	calibratedAt: string;
	/** 校准来源：card=银行卡校准，none=未校准 */
	source: 'card' | 'none';
}

/** 由对齐后的像素宽计算每毫米像素数（纯函数）。 */
export const computePixelsPerMm = (rectWidthPx: number, cardWidthMm = ID1_CARD_WIDTH_MM): number => {
	if (rectWidthPx <= 0 || cardWidthMm <= 0) return 0;
	return rectWidthPx / cardWidthMm;
};

/** 物理毫米 → CSS 像素（纯函数），用于按视角一致渲染刺激物。 */
export const mmToPx = (mm: number, pixelsPerMm: number): number => (pixelsPerMm <= 0 ? 0 : mm * pixelsPerMm);

/** 生成“未校准”占位快照（当前环境探针）。 */
export const noneCalibration = (): CalibrationSnapshot => ({
	rectWidthPx: 0,
	pixelsPerMm: 0,
	devicePixelRatio: typeof window !== 'undefined' ? window.devicePixelRatio || 1 : 1,
	screenWidth: typeof window !== 'undefined' ? window.screen?.width ?? 0 : 0,
	screenHeight: typeof window !== 'undefined' ? window.screen?.height ?? 0 : 0,
	calibratedAt: new Date().toISOString(),
	source: 'none',
});

/**
 * 判断是否需要重新校准：DPR 或分辨率相较缓存快照漂移超过阈值（默认 5%）。
 * 纯函数：输入相同则输出相同（BLUE.MD 10.7.1“漂移超 5% 强制重校”）。
 */
export const needsRecalibration = (
	cached: CalibrationSnapshot | null | undefined,
	current: Pick<CalibrationSnapshot, 'devicePixelRatio' | 'screenWidth' | 'screenHeight'>,
	tolerance = 0.05
): boolean => {
	if (!cached || cached.source !== 'card' || cached.pixelsPerMm <= 0) return true;
	const drift = (a: number, b: number) => (b <= 0 ? 1 : Math.abs(a - b) / b);
	return (
		drift(current.devicePixelRatio, cached.devicePixelRatio) > tolerance ||
		drift(current.screenWidth, cached.screenWidth) > tolerance ||
		drift(current.screenHeight, cached.screenHeight) > tolerance
	);
};
```

**前端代码 2 —— `Web/src/training-engine/components/CardCalibration.vue`（校准交互组件，新增）**：

```vue
<template>
	<div class="xy-calib">
		<p class="xy-calib__tip">请取出一张标准银行卡/校园卡贴在屏幕上，拖动滑块使蓝色矩形与卡片<strong>完全等大</strong>后点击“完成校准”。</p>
		<div class="xy-calib__card" :style="{ width: rectWidthPx + 'px', height: rectHeightPx + 'px' }">
			<span class="xy-calib__hint">≈ {{ (rectWidthPx / (pixelsPerMmPreview || 1)).toFixed(1) }} mm 宽</span>
		</div>
		<el-slider v-model="rectWidthPx" :min="120" :max="900" :step="1" />
		<div class="xy-calib__actions">
			<el-button @click="skip">跳过（标记未校准）</el-button>
			<el-button type="primary" @click="confirm">完成校准</el-button>
		</div>
	</div>
</template>

<script setup lang="ts">
import { computed, ref } from 'vue';
import {
	ID1_CARD_WIDTH_MM,
	ID1_CARD_HEIGHT_MM,
	computePixelsPerMm,
	noneCalibration,
	type CalibrationSnapshot,
} from '../core/calibration';

const emit = defineEmits<{ (e: 'done', snapshot: CalibrationSnapshot): void }>();

// 矩形按 ID-1 宽高比联动，保证等比，避免用户只对齐一边
const ASPECT = ID1_CARD_HEIGHT_MM / ID1_CARD_WIDTH_MM;
const rectWidthPx = ref(320);
const rectHeightPx = computed(() => Math.round(rectWidthPx.value * ASPECT));
const pixelsPerMmPreview = computed(() => computePixelsPerMm(rectWidthPx.value));

const confirm = () => {
	emit('done', {
		rectWidthPx: rectWidthPx.value,
		pixelsPerMm: computePixelsPerMm(rectWidthPx.value),
		devicePixelRatio: window.devicePixelRatio || 1,
		screenWidth: window.screen?.width ?? 0,
		screenHeight: window.screen?.height ?? 0,
		calibratedAt: new Date().toISOString(),
		source: 'card',
	});
};
const skip = () => emit('done', noneCalibration());
</script>

<style scoped>
.xy-calib { max-width: 960px; margin: 0 auto; text-align: center; }
.xy-calib__card { margin: 24px auto; border: 2px solid #409eff; border-radius: 10px; background: rgba(64, 158, 255, 0.08); display: flex; align-items: center; justify-content: center; }
.xy-calib__hint { color: #409eff; font-size: 12px; }
.xy-calib__actions { margin-top: 16px; display: flex; gap: 12px; justify-content: center; }
</style>
```

**接线**：设备检测页 `xinyi-client/device-check/index.vue` 引入 `CardCalibration`，`@done` 回调把 `CalibrationSnapshot` 写入 `XyDeviceCheckInput.RawJson`（作为 `calibration` 字段）；`session/upload` 时并入 `DeviceCheckSnapshotJson`。刺激渲染处用 `mmToPx(sizeMm, snapshot.pixelsPerMm)` 换算像素；`snapshot.pixelsPerMm<=0` 时回退现有固定像素并将 Session 标记 `calibration=none`。

#### 3.6A.1.2 Web Audio 数字倒背精确播放（10.7.2）

**需求描述**：`<audio>` 标签 `play()` 到出声存在 100~300ms 不可预测延迟；数字倒背必须 `AudioContext` + 预解码 `AudioBuffer` + `bufferSource.start()` 样本级调度，并用 `outputLatency`（回退 `baseLatency`）预估硬件延迟写入遥测；无资源回退 TTS，再回退视觉。

**前端代码 —— `Web/src/training-engine/runtime/audio.ts`（完整替换现有 5 行探针）**：

```typescript
// 数字倒背 Web Audio 精确播放（BLUE.MD 10.7.2 / profession.md 1.2）。
// 优先 AudioContext + 预解码 AudioBuffer 样本级调度；回退 speechSynthesis(TTS)；再回退视觉。

export type AudioMode = 'buffer' | 'tts' | 'visual';

export interface AudioEngine {
	mode: AudioMode;
	/** 预估硬件输出延迟（毫秒），写入 Trial 遥测 */
	outputLatencyMs: number;
	/** 播放单个数字（0-9），返回该次调度的高精度开始时间（performance.now 域） */
	playDigit: (digit: number) => Promise<number>;
	dispose: () => void;
}

/** 兼容旧的 canPlayAudio 名称：探测音频能力。 */
export const canPlayAudio = async (): Promise<boolean> => {
	const Ctx = window.AudioContext || (window as unknown as { webkitAudioContext?: typeof AudioContext }).webkitAudioContext;
	if (Ctx) return true;
	return typeof window.speechSynthesis !== 'undefined';
};

const loadBuffer = async (ctx: AudioContext, url: string): Promise<AudioBuffer> => {
	const resp = await fetch(url);
	const raw = await resp.arrayBuffer();
	return await ctx.decodeAudioData(raw);
};

/**
 * 创建音频引擎。digitUrls 为 0-9 的真人发音资源（可空）。
 * 无资源/解码失败自动降级 TTS，再失败降级 visual（由调用方逐个显示数字）。
 */
export const createAudioEngine = async (digitUrls?: Record<number, string>): Promise<AudioEngine> => {
	const Ctx = window.AudioContext || (window as unknown as { webkitAudioContext?: typeof AudioContext }).webkitAudioContext;
	// 1) 优先 AudioBuffer 精确调度（需 0-9 全部资源）
	if (Ctx && digitUrls && Object.keys(digitUrls).length >= 10) {
		try {
			const ctx = new Ctx();
			if (ctx.state === 'suspended') await ctx.resume();
			const buffers: Record<number, AudioBuffer> = {};
			await Promise.all(Object.entries(digitUrls).map(async ([d, url]) => { buffers[Number(d)] = await loadBuffer(ctx, url); }));
			// outputLatency 不支持时回退 baseLatency
			const latencySec = (ctx as AudioContext & { outputLatency?: number }).outputLatency ?? ctx.baseLatency ?? 0;
			return {
				mode: 'buffer',
				outputLatencyMs: latencySec * 1000,
				playDigit: (digit: number) => {
					const startAt = performance.now();
					const buf = buffers[digit];
					if (!buf) return Promise.resolve(startAt);
					const src = ctx.createBufferSource();
					src.buffer = buf;
					src.connect(ctx.destination);
					src.start(ctx.currentTime); // 样本级调度，避免 <audio> 缓冲抖动
					return Promise.resolve(startAt);
				},
				dispose: () => { void ctx.close(); },
			};
		} catch {
			/* 落到 TTS */
		}
	}
	// 2) 回退 speechSynthesis（TTS），标记 audioMode=tts
	if (typeof window.speechSynthesis !== 'undefined') {
		return {
			mode: 'tts',
			outputLatencyMs: 0,
			playDigit: (digit: number) => {
				const startAt = performance.now();
				const u = new SpeechSynthesisUtterance(String(digit));
				u.lang = 'zh-CN';
				u.rate = 1;
				window.speechSynthesis.speak(u);
				return Promise.resolve(startAt);
			},
			dispose: () => window.speechSynthesis.cancel(),
		};
	}
	// 3) 视觉降级：由 digit-backward/index.vue 逐个显示数字
	return { mode: 'visual', outputLatencyMs: 0, playDigit: () => Promise.resolve(performance.now()), dispose: () => {} };
};
```

**接线**：`digit-backward/index.vue` 在 Session `INIT` 调 `createAudioEngine(digitUrls)`（`digitUrls` 可空，无真人素材即走 TTS），把 `engine.mode` 写入 `qualityTelemetryJson.audioMode`、`engine.outputLatencyMs` 写入每个数字 Trial 的 `stimulusPayloadJson`。`mode==='visual'` 时组件切换为逐字视觉呈现。

#### 3.6A.1.3 Trial 上报防篡改（HKDF + HMAC-SHA256，10.7.3）

**需求描述**：上报报文附加完整性签名，防止中间人伪造训练成绩。会话密钥由 `session/start` 下发的一次性 `sessionToken` 经 HKDF 派生；前端对 `trials` 载荷算 HMAC-SHA256，后端用同一 `sessionToken` 复算比对，不匹配 Fail Fast 拒收并审计（`TrialIntegrityViolation`）。

**注意点**：前后端 canonical 规则必须**字节级一致**；HKDF/HMAC 用标准库（前端 Web Crypto，后端 `System.Security.Cryptography.HKDF`）；纵深防御——签名校验失败不误伤断点补传（补传用缓存时的原始签名）。

**后端代码 1 —— `XinYi/Domain/XyTrialIntegrity.cs`（纯函数核心，新增）**：

```csharp
using System.Security.Cryptography;
using System.Text;

namespace Admin.NET.Application;

/// <summary>
/// Trial 上报完整性校验的函数式核心（BLUE.MD 10.7.3）。
/// 与前端 training-engine/runtime/integrity.ts 同构：HKDF-SHA256 派生会话密钥 + HMAC-SHA256 签名。
/// 纯函数：无副作用、确定性、可单测；副作用（查 sessionToken、写审计）在应用层。
/// </summary>
public static class XyTrialIntegrity
{
    /// <summary>签名不匹配的审计动作码</summary>
    public const string ViolationAuditAction = "TrialIntegrityViolation";

    /// <summary>参与签名的最小 Trial 摘要（值对象）。</summary>
    public sealed record TrialDigest(int TrialIndex, double ReactionTimeMs, bool IsCorrect);

    /// <summary>
    /// 规范化 trials 载荷，规则必须与前端 canonicalizeTrials 完全一致：
    /// "{sessionId}|{total}|{correct}|{i:rt:c;i:rt:c;...}"（按 TrialIndex 升序，rt 四舍五入取整）。
    /// </summary>
    public static string Canonicalize(long sessionId, int totalTrials, int correctTrials, IEnumerable<TrialDigest> trials)
    {
        var body = string.Join(";", trials
            .OrderBy(t => t.TrialIndex)
            .Select(t => $"{t.TrialIndex}:{(long)Math.Round(t.ReactionTimeMs)}:{(t.IsCorrect ? 1 : 0)}"));
        return $"{sessionId}|{totalTrials}|{correctTrials}|{body}";
    }

    /// <summary>用一次性 sessionToken 复算 HMAC-SHA256 十六进制签名（小写）。</summary>
    public static string ComputeSignature(string sessionToken, long sessionId, int totalTrials, int correctTrials, IEnumerable<TrialDigest> trials)
    {
        var salt = Encoding.UTF8.GetBytes($"xy-session:{sessionId}");
        var info = Encoding.UTF8.GetBytes("xy-trial-hmac-v1");
        var ikm = Encoding.UTF8.GetBytes(sessionToken);
        // HKDF-SHA256 派生 32 字节密钥，参数与 Web Crypto HKDF 同构
        var key = HKDF.DeriveKey(HashAlgorithmName.SHA256, ikm, 32, salt, info);
        var canonical = Encoding.UTF8.GetBytes(Canonicalize(sessionId, totalTrials, correctTrials, trials));
        var sig = HMACSHA256.HashData(key, canonical);
        return Convert.ToHexString(sig).ToLowerInvariant();
    }

    /// <summary>常量时间比较，判定签名是否有效。</summary>
    public static bool Verify(string sessionToken, long sessionId, int totalTrials, int correctTrials, IEnumerable<TrialDigest> trials, string providedSignature)
    {
        if (string.IsNullOrWhiteSpace(providedSignature)) return false;
        var expected = Encoding.UTF8.GetBytes(ComputeSignature(sessionToken, sessionId, totalTrials, correctTrials, trials));
        var provided = Encoding.UTF8.GetBytes(providedSignature.Trim().ToLowerInvariant());
        return expected.Length == provided.Length && CryptographicOperations.FixedTimeEquals(expected, provided);
    }
}
```

**后端代码 2 —— `ClientAppService` 接线（`session/start` 下发 token，`UploadSession` 校验）**：

```csharp
// 1) session/start：生成一次性 sessionToken，返回给前端并缓存（Redis/内存，TTL=当次训练）。
//    注意：sessionToken 只下发一次，不落库明文（仅用于当次 HMAC）。
private string IssueSessionToken(long sessionId)
{
    var token = XyHash.Sha256($"{sessionId}:{_userManager.UserId}:{Guid.NewGuid():N}");
    // 复用 Admin.NET 既有缓存（ICache/SysCacheService），键含 sessionId，TTL 30 分钟
    _sysCacheService.Set($"xy:sess:token:{sessionId}", token, TimeSpan.FromMinutes(30));
    return token;
}

// StartSession 返回体补充（XyStartSessionOutput 增加 string SessionToken 字段）：
//   output.SessionToken = IssueSessionToken(id);

// 2) UploadSession：校验签名（input 增加 string IntegritySignature 字段）
private void EnsureTrialIntegrity(XyTrainingSessionUploadInput input)
{
    // 无签名时按“纵深防御非强制”处理：仅当前端声明已签名才强校验，避免误伤旧客户端/断点补传
    if (string.IsNullOrWhiteSpace(input.IntegritySignature)) return;

    var token = _sysCacheService.Get<string>($"xy:sess:token:{input.SessionId}");
    if (string.IsNullOrWhiteSpace(token)) return; // token 过期不误伤补传

    var digests = input.Trials
        .Select(t => new XyTrialIntegrity.TrialDigest(t.TrialIndex, t.ReactionTimeMs, t.IsCorrect))
        .ToList();

    var ok = XyTrialIntegrity.Verify(token, input.SessionId, input.TotalTrialsCount, input.CorrectTrialsCount, digests, input.IntegritySignature);
    if (!ok)
    {
        // 副作用：审计 + Fail Fast（全局异常处理器脱敏对外）
        _ = _auditRep.InsertAsync(new XyAuditEvent
        {
            UserId = _userManager.UserId,
            Action = XyTrialIntegrity.ViolationAuditAction,
            Summary = $"Session {input.SessionId} Trial 上报签名不匹配，疑似篡改",
            EventTime = DateTime.Now
        });
        throw Oops.Oh("训练数据完整性校验未通过，已拒收本次上报。");
    }
}
// 在 UploadSession 写库前调用：EnsureTrialIntegrity(input);
```

**前端代码 —— `Web/src/training-engine/runtime/integrity.ts`（Web Crypto 同构签名，新增）**：

```typescript
// Trial 上报防篡改：以 session/start 下发的 sessionToken 经 HKDF 派生会话密钥，
// 对 trials 载荷计算 HMAC-SHA256。与后端 Domain/XyTrialIntegrity.cs 同构（BLUE.MD 10.7.3）。

const enc = new TextEncoder();
const hex = (buf: ArrayBuffer) => Array.from(new Uint8Array(buf)).map((b) => b.toString(16).padStart(2, '0')).join('');

/** HKDF-SHA256 派生 HMAC 会话密钥（salt=sessionId，info 固定，与后端一致）。 */
const deriveKey = async (sessionToken: string, sessionId: number): Promise<CryptoKey> => {
	const ikm = await crypto.subtle.importKey('raw', enc.encode(sessionToken), 'HKDF', false, ['deriveKey']);
	return crypto.subtle.deriveKey(
		{ name: 'HKDF', hash: 'SHA-256', salt: enc.encode(`xy-session:${sessionId}`), info: enc.encode('xy-trial-hmac-v1') },
		ikm,
		{ name: 'HMAC', hash: 'SHA-256', length: 256 },
		false,
		['sign']
	);
};

/** 规范化 trials（规则必须与后端 XyTrialIntegrity.Canonicalize 完全一致）。 */
export const canonicalizeTrials = (
	sessionId: number,
	totalTrials: number,
	correctTrials: number,
	trials: { trialIndex: number; reactionTimeMs: number; isCorrect: boolean }[]
): string => {
	const body = [...trials]
		.sort((a, b) => a.trialIndex - b.trialIndex)
		.map((t) => `${t.trialIndex}:${Math.round(t.reactionTimeMs)}:${t.isCorrect ? 1 : 0}`)
		.join(';');
	return `${sessionId}|${totalTrials}|${correctTrials}|${body}`;
};

/** 计算上报签名（十六进制小写）。上报载荷附带该签名，随缓存一并保存以支持断点补传。 */
export const signTrials = async (
	sessionToken: string,
	sessionId: number,
	totalTrials: number,
	correctTrials: number,
	trials: { trialIndex: number; reactionTimeMs: number; isCorrect: boolean }[]
): Promise<string> => {
	const key = await deriveKey(sessionToken, sessionId);
	const canonical = canonicalizeTrials(sessionId, totalTrials, correctTrials, trials);
	const sig = await crypto.subtle.sign('HMAC', key, enc.encode(canonical));
	return hex(sig);
};
```

> **接线**：`session.ts` 的 `startTrainingSession` 保存返回的 `sessionToken`；`finishTrainingSession` 在 `uploadTrainingSession` 前调 `signTrials(...)` 得到 `integritySignature` 一并入 payload；签名与 payload 一起写入 IndexedDB，补传时复用原签名（不重算，`sessionToken` 可能已过期）。

#### 3.6A.1.4 对象池 Zero-Allocation（10.7.4）

**需求描述**：Trial 循环内频繁 `new`/`map`/解构会触发 V8 GC，导致刺激闪烁/丢帧（`is_long_frame`）。Session `INIT` 预分配全部 Trial 对象，循环内只做属性赋值。

**前端代码 —— `Web/src/training-engine/core/object-pool.ts`（纯结构，新增）**：

```typescript
// 对象池 Zero-Allocation（BLUE.MD 10.7.4 / profession.md 1.3）。
// Session INIT 阶段一次性预分配全部 Trial 记录；Trial 循环内只做属性赋值，不产生临时对象。

import type { XyTrial } from '../types/trial';

/** 生成一个字段齐全的空白 Trial（仅在预分配阶段调用）。 */
const blankTrial = (): XyTrial => ({
	taskId: undefined,
	trialIndex: 0,
	trialType: undefined,
	stimulusId: undefined,
	difficultyLevel: '',
	stimulusType: '',
	stimulusContent: '',
	stimulusPayloadJson: undefined,
	scheduledShowTime: 0,
	actualShowTime: 0,
	timingErrorMs: 0,
	responseTime: 0,
	reactionTimeMs: 0,
	keyPressed: undefined,
	isCorrect: false,
	isTimeout: false,
	isFocusLost: false,
	isVisibilityHidden: false,
	isFullscreenExit: false,
	isLongFrame: false,
	isValidTrial: true,
	invalidReason: undefined,
});

/**
 * Trial 对象池：容量固定，循环期零分配。
 * 用法：INIT 时 new TrialPool(totalTrials)；每个 Trial 用 next() 借槽后原地赋值；
 * 上传前一次性 snapshot() 序列化（避免循环内 map/filter）。
 */
export class TrialPool {
	private readonly slots: XyTrial[];
	private cursor = 0;

	constructor(capacity: number) {
		this.slots = new Array<XyTrial>(capacity);
		for (let i = 0; i < capacity; i++) this.slots[i] = blankTrial(); // 一次性预分配
	}

	/** 借用下一个槽（复用对象，不 new）。越界返回最后一个槽以防崩溃。 */
	next(): XyTrial {
		const t = this.slots[Math.min(this.cursor, this.slots.length - 1)];
		this.cursor++;
		return t;
	}

	/** 已使用槽数。 */
	get used(): number {
		return Math.min(this.cursor, this.slots.length);
	}

	/** 上传前一次性切片（仅此处产生一次数组分配，不在 Trial 循环内）。 */
	snapshot(): XyTrial[] {
		return this.slots.slice(0, this.used);
	}

	/** 复位游标以复用整池（如练习→正式切换）。 */
	reset(): void {
		this.cursor = 0;
	}
}
```

> **验收（10.7.4）**：Chrome DevTools Performance 面板录制一次完整 Session，Trial 循环期 GC（垃圾回收）标记为 0；长帧（>33.3ms）占比 ≤ 2%。若既有 `trial-runner.ts` 仍在循环内构造 `XyTrial` 字面量，改为从 `pool.next()` 借槽后原地赋值即可（`is_long_frame` 判定逻辑不变）。

### 3.6A.2【已落地】星尘衰减规则：纯函数决策 + 表驱动结算（对应 `BLUE.MD` 24 / P1-8）

**需求描述**：完成训练发放星尘；连续中断（漏训）时对“恢复训练”那一次做温和衰减（损失厌恶），奖励与衰减在**一次决策**中给出且幂等（当日已发过奖励不重复衰减）。规则参数由 `xy_point_rule` 表驱动，免发版可调。

**核心不变量（`AGENTS.md` 星尘结算不变量）**：奖励与衰减在一次 `TrainingRewardDecision` 中给出；当日已发放过奖励不再重复衰减；衰减只在“恢复训练”时结算。

**后端代码 1 —— `XinYi/Domain/XyDomain.cs` 星尘纯函数（已存在，权威口径，摘录）**：

```csharp
/// <summary>
/// 星尘积分与连续训练衰减策略。纯函数：只根据训练日期、历史完成日期和规则参数生成结算决策，不读写数据库。
/// </summary>
public static class XyStardustPolicy
{
    public const string DailyTrainingRuleCode = "DailyTraining";
    public const string StardustDecayRuleCode = "StardustDecay";
    public const string TrainingSessionSourceType = "TrainingSession";
    public const string StardustDecaySourceType = "StardustDecay";
    public const int DefaultDailyTrainingPoints = 10;
    public const int DefaultDailyTrainingLimit = 10;
    public const int DefaultDecayPerMissedDay = 2;
    public const int DefaultMaxDecayPoints = 10;

    /// <summary>一次训练完成的结算决策（不可变值对象）。DecayPoints 为负数或 0；NetPoints 为净变动。</summary>
    public sealed record TrainingRewardDecision(int RewardPoints, int DecayPoints, int MissedDays, int StreakDays, string Summary)
    {
        public int NetPoints => RewardPoints + DecayPoints;
    }

    /// <summary>根据一次训练完成事件生成星尘奖励与漏训衰减决策。</summary>
    public static TrainingRewardDecision DecideTrainingCompletionReward(
        DateOnly completionDate,
        IReadOnlyCollection<DateOnly> previousFinishedDates,
        int pointsAwardedToday,
        int baseRewardPoints,
        int dailyLimit,
        int decayPerMissedDay,
        int maxDecayPoints)
    {
        if (baseRewardPoints < 0) throw new ArgumentOutOfRangeException(nameof(baseRewardPoints), "基础奖励不能为负数");
        if (dailyLimit < 0) throw new ArgumentOutOfRangeException(nameof(dailyLimit), "每日上限不能为负数");
        if (decayPerMissedDay < 0) throw new ArgumentOutOfRangeException(nameof(decayPerMissedDay), "漏训扣减不能为负数");
        if (maxDecayPoints < 0) throw new ArgumentOutOfRangeException(nameof(maxDecayPoints), "最大扣减不能为负数");
        if (pointsAwardedToday < 0) throw new ArgumentOutOfRangeException(nameof(pointsAwardedToday), "当天已发放奖励不能为负数");

        var dates = NormalizePreviousDates(previousFinishedDates, completionDate);
        var remainingDailyLimit = Math.Max(0, dailyLimit - pointsAwardedToday);
        var rewardPoints = Math.Min(baseRewardPoints, remainingDailyLimit);
        if (rewardPoints == 0)
            return new TrainingRewardDecision(0, 0, 0, CountCurrentStreak(dates, completionDate), "今日训练星尘已达上限");

        var lastFinishedDate = dates.LastOrDefault();
        var missedDays = lastFinishedDate == default
            ? 0
            : Math.Max(0, completionDate.DayNumber - lastFinishedDate.DayNumber - 1);
        // 当日已发过奖励(pointsAwardedToday>0)则不再衰减；衰减只在“恢复训练”首次结算
        var decayPoints = missedDays == 0 || pointsAwardedToday > 0
            ? 0
            : -Math.Min(maxDecayPoints, missedDays * decayPerMissedDay);
        var streakDays = CountCompletionStreak(dates, completionDate);
        var summary = decayPoints < 0
            ? $"完成训练奖励 {rewardPoints}，连续中断 {missedDays} 天，星尘衰减 {Math.Abs(decayPoints)}。"
            : $"完成训练奖励 {rewardPoints}，连续训练 {streakDays} 天。";
        return new TrainingRewardDecision(rewardPoints, decayPoints, missedDays, streakDays, summary);
    }

    /// <summary>计算截至参考日的当前连续训练天数（今天未训但昨天训过仍保留连续态）。</summary>
    public static int CountCurrentStreak(IReadOnlyCollection<DateOnly> finishedDates, DateOnly referenceDate)
    {
        var dates = finishedDates?.Distinct().OrderBy(u => u).ToList() ?? new List<DateOnly>();
        if (dates.Count == 0) return 0;
        var cursor = dates.Contains(referenceDate)
            ? referenceDate
            : dates.Contains(referenceDate.AddDays(-1)) ? referenceDate.AddDays(-1) : default;
        if (cursor == default) return 0;
        var streak = 0;
        while (dates.Contains(cursor)) { streak++; cursor = cursor.AddDays(-1); }
        return streak;
    }

    private static int CountCompletionStreak(IReadOnlyCollection<DateOnly> previousFinishedDates, DateOnly completionDate)
        => CountCurrentStreak(previousFinishedDates.Concat(new[] { completionDate }).Distinct().OrderBy(u => u).ToList(), completionDate);

    private static List<DateOnly> NormalizePreviousDates(IReadOnlyCollection<DateOnly> previousFinishedDates, DateOnly completionDate)
        => previousFinishedDates?.Where(u => u < completionDate).Distinct().OrderBy(u => u).ToList() ?? new List<DateOnly>();
}
```

**后端代码 2 —— `ClientAppService.AwardTrainingStardust` 命令式外壳（已存在，摘录）**：

```csharp
/// <summary>训练完成后的星尘结算：正向奖励与漏训衰减都落入积分流水，规则由 xy_point_rule 承载。</summary>
private async Task AwardTrainingStardust(XyParticipant participant, XyTrainingSession session)
{
    // 幂等：同一 Session 已结算过奖励则直接返回，杜绝重复发放/重复衰减
    var hasRewardLedger = await _pointLedgerRep.IsAnyAsync(u =>
        u.ParticipantId == participant.Id &&
        u.SourceType == XyStardustPolicy.TrainingSessionSourceType &&
        u.SourceId == session.Id);
    if (hasRewardLedger) return;

    var completionDate = DateOnly.FromDateTime(session.EndTime ?? DateTime.Now);
    var dayStart = completionDate.ToDateTime(TimeOnly.MinValue);
    var nextDay = dayStart.AddDays(1);

    // 副作用：查当天已发放正向星尘（幂等 + 每日上限口径）
    var pointsAwardedToday = await _pointLedgerRep.AsQueryable()
        .Where(u => u.ParticipantId == participant.Id &&
                    u.SourceType == XyStardustPolicy.TrainingSessionSourceType &&
                    u.CreateTime >= dayStart && u.CreateTime < nextDay)
        .SumAsync(u => u.Points);

    // 副作用：查历史已完成训练日期集合（供纯函数计算连续/漏训）
    var previousFinishedDates = (await _sessionRep.AsQueryable()
            .Where(u => u.ParticipantId == participant.Id && u.Status == XySessionStatusEnum.Finished && u.Id != session.Id)
            .Select(u => u.EndTime).ToListAsync())
        .Where(u => u.HasValue).Select(u => DateOnly.FromDateTime(u.Value)).Distinct().ToList();

    // 副作用：读表驱动规则参数（xy_point_rule）
    var rules = await _pointRuleRep.AsQueryable()
        .Where(u => u.Code == XyStardustPolicy.DailyTrainingRuleCode || u.Code == XyStardustPolicy.StardustDecayRuleCode)
        .ToListAsync();
    var dailyRule = rules.FirstOrDefault(u => u.Code == XyStardustPolicy.DailyTrainingRuleCode);
    var decayRule = rules.FirstOrDefault(u => u.Code == XyStardustPolicy.StardustDecayRuleCode);
    var dailyPoints = ResolveRulePoints(dailyRule, XyStardustPolicy.DefaultDailyTrainingPoints);
    var dailyLimit = ResolveRuleLimit(dailyRule, XyStardustPolicy.DefaultDailyTrainingLimit);
    var decayPerMissedDay = ResolveRulePoints(decayRule, XyStardustPolicy.DefaultDecayPerMissedDay);
    var maxDecayPoints = ResolveRuleLimit(decayRule, XyStardustPolicy.DefaultMaxDecayPoints);

    // 纯函数决策（Functional Core）
    var decision = XyStardustPolicy.DecideTrainingCompletionReward(
        completionDate, previousFinishedDates, Math.Max(0, pointsAwardedToday),
        dailyPoints, dailyLimit, decayPerMissedDay, maxDecayPoints);

    // 副作用：奖励与衰减分别落流水（正/负两条），保留可审计的来源类型
    if (decision.RewardPoints > 0)
        await _pointLedgerRep.InsertAsync(new XyPointLedger { ParticipantId = participant.Id, Points = decision.RewardPoints, SourceType = XyStardustPolicy.TrainingSessionSourceType, SourceId = session.Id });
    if (decision.DecayPoints < 0)
    {
        await _pointLedgerRep.InsertAsync(new XyPointLedger { ParticipantId = participant.Id, Points = decision.DecayPoints, SourceType = XyStardustPolicy.StardustDecaySourceType, SourceId = session.Id });
        // 衰减时发非诊断化站内通知（关怀语气，不指责）
        await PublishStardustDecayNotice(participant, decision);
    }
}
```

> **SDT 演进钩子（`BLUE.MD` 10B.7-H，P1）**：`decision.Summary` 已是“成长语气”文案；后续把 C 端弹窗从“+N 星尘”改为展示“连续天数/稳定性曲线”，并在 RCT 结束后由 `xy_point_rule` 开关把衰减规则值置 0 即可一键切换“弱外部奖赏”模式，无需改代码。

### 3.6A.3【G2】HRV 选配子研究模块（WEB 手工填入优先，对应 `BLUE.MD` 10A）

**需求描述**：申报书 WP3 需对抽样被试采集 HRV。**当前无法设备直连**，故接入以 **WEB 手工填入为唯一首期通道**：研究员在科研端① 直接粘贴 RR 间期序列（后端纯函数复算指标，可审计），或② 仅录入外部已算好的四项时域指标（应急）。指标计算前后端同构，后端为归档权威口径。

**注意点**：① HRV 是敏感生理数据——学生端仅见“已记录/未记录”，教师端不可见，科研端脱敏见指标、原始 RR 仅 `RawResearchData` 角色可导出；② 需 HRV 附加知情同意；③ 锁库后不得新增；④ **新增表 `xy_hrv_record` 属数据库结构变更，按 `AGENTS.md` 需先获批**——本节给出实体/DDL/DTO/服务/前端全套代码，落地前须确认表结构评审通过。

**后端代码 1 —— `XinYi/Domain/XyHrvMetrics.cs`（纯函数核心，新增，权威口径）**：

```csharp
namespace Admin.NET.Application;

/// <summary>
/// HRV 时域指标计算的函数式核心（BLUE.MD 10A.2）。
/// 输入 RR 间期序列（毫秒），先剔除伪迹再计算 MeanHR/SDNN/RMSSD/pNN50 与伪迹剔除率。
/// 纯函数：无副作用、确定性、可单测；前端 training-engine/core/hrv-metrics.ts 同构（以本类为归档权威）。
/// </summary>
public static class XyHrvMetrics
{
    /// <summary>生理合理 RR 下限（毫秒），约对应 200bpm</summary>
    public const double MinValidRrMs = 300.0;
    /// <summary>生理合理 RR 上限（毫秒），约对应 30bpm</summary>
    public const double MaxValidRrMs = 2000.0;
    /// <summary>相邻 RR 相对差阈值，超过视为伪迹</summary>
    public const double MaxAdjacentDeltaRatio = 0.2;
    /// <summary>可计算指标所需最少有效样本</summary>
    public const int MinSampleCount = 5;

    /// <summary>HRV 时域计算结果（不可变值对象）。</summary>
    public sealed record HrvResult(
        double MeanHr, double Sdnn, double Rmssd, double Pnn50,
        int SampleCount, int AcceptedCount, double ArtifactRatio);

    /// <summary>空结果（无有效样本）。</summary>
    public static HrvResult Empty { get; } = new(0, 0, 0, 0, 0, 0, 0);

    /// <summary>
    /// 解析文本 RR 序列：允许逗号/空格/分号/换行/制表符/中文逗号顿号混合分隔；忽略非数值 token。
    /// 单位统一为毫秒（由录入端保证，不在此换算）。纯函数。
    /// </summary>
    public static IReadOnlyList<double> ParseRrText(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return Array.Empty<double>();
        var separators = new[] { ',', ' ', ';', '\n', '\r', '\t', '，', '、', '；' };
        var list = new List<double>();
        foreach (var token in text.Split(separators, StringSplitOptions.RemoveEmptyEntries))
            if (double.TryParse(token.Trim(), out var v) && v > 0) list.Add(v);
        return list;
    }

    /// <summary>
    /// 伪迹剔除：剔除 RR &lt; 300ms 或 &gt; 2000ms，或与前一个“已接受” RR 相对差 &gt; 20% 的样本。
    /// 返回被接受的 RR 子序列（保持时间顺序）。纯函数。
    /// </summary>
    public static IReadOnlyList<double> RejectArtifacts(IReadOnlyList<double> rr)
    {
        var accepted = new List<double>(rr.Count);
        double? prev = null;
        foreach (var v in rr)
        {
            if (v < MinValidRrMs || v > MaxValidRrMs) continue;
            if (prev is > 0 && Math.Abs(v - prev.Value) / prev.Value > MaxAdjacentDeltaRatio) continue;
            accepted.Add(v);
            prev = v;
        }
        return accepted;
    }

    /// <summary>由原始 RR 序列计算时域 HRV 指标（先剔除伪迹再计算）。纯函数。</summary>
    public static HrvResult Compute(IReadOnlyList<double> rawRr)
    {
        if (rawRr == null || rawRr.Count == 0) return Empty;
        var accepted = RejectArtifacts(rawRr);
        var n = accepted.Count;
        var artifactRatio = (double)(rawRr.Count - n) / rawRr.Count;
        if (n == 0) return Empty with { SampleCount = rawRr.Count, ArtifactRatio = Math.Round(artifactRatio, 4) };

        var mean = accepted.Average();
        var meanHr = mean > 0 ? 60000.0 / mean : 0;

        // SDNN：NN 间期标准差（总体标准差口径）
        var variance = accepted.Sum(x => (x - mean) * (x - mean)) / n;
        var sdnn = Math.Sqrt(variance);

        // RMSSD / pNN50：相邻差（successive differences）
        double sumSqDiff = 0;
        var nn50 = 0;
        for (var i = 1; i < n; i++)
        {
            var diff = accepted[i] - accepted[i - 1];
            sumSqDiff += diff * diff;
            if (Math.Abs(diff) > 50) nn50++;
        }
        var rmssd = n > 1 ? Math.Sqrt(sumSqDiff / (n - 1)) : 0;
        var pnn50 = n > 1 ? (double)nn50 / (n - 1) * 100.0 : 0;

        return new HrvResult(
            Math.Round(meanHr, 2), Math.Round(sdnn, 2), Math.Round(rmssd, 2), Math.Round(pnn50, 2),
            rawRr.Count, n, Math.Round(artifactRatio, 4));
    }

    /// <summary>文本入口：解析 + 计算一步到位。</summary>
    public static HrvResult ComputeFromText(string rrText) => Compute(ParseRrText(rrText));
}
```

**前端代码 —— `Web/src/training-engine/core/hrv-metrics.ts`（同构预览，新增）**：

```typescript
// HRV 时域指标计算（前端录入即时预览用，与后端 Domain/XyHrvMetrics.cs 同构；归档以后端为权威）。BLUE.MD 10A.2。
export const MIN_VALID_RR_MS = 300;
export const MAX_VALID_RR_MS = 2000;
export const MAX_ADJACENT_DELTA_RATIO = 0.2;
export const MIN_SAMPLE_COUNT = 5;

export interface HrvResult {
	meanHr: number;
	sdnn: number;
	rmssd: number;
	pnn50: number;
	sampleCount: number;
	acceptedCount: number;
	artifactRatio: number;
}

export const parseRrText = (text: string): number[] =>
	!text ? [] : text.split(/[\s,;，、；]+/).map((t) => Number(t.trim())).filter((v) => Number.isFinite(v) && v > 0);

export const rejectArtifacts = (rr: number[]): number[] => {
	const accepted: number[] = [];
	let prev: number | null = null;
	for (const v of rr) {
		if (v < MIN_VALID_RR_MS || v > MAX_VALID_RR_MS) continue;
		if (prev !== null && prev > 0 && Math.abs(v - prev) / prev > MAX_ADJACENT_DELTA_RATIO) continue;
		accepted.push(v);
		prev = v;
	}
	return accepted;
};

const round = (v: number, d = 2) => { const p = 10 ** d; return Math.round(v * p) / p; };

export const computeHrv = (rawRr: number[]): HrvResult => {
	if (!rawRr.length) return { meanHr: 0, sdnn: 0, rmssd: 0, pnn50: 0, sampleCount: 0, acceptedCount: 0, artifactRatio: 0 };
	const accepted = rejectArtifacts(rawRr);
	const n = accepted.length;
	const artifactRatio = (rawRr.length - n) / rawRr.length;
	if (!n) return { meanHr: 0, sdnn: 0, rmssd: 0, pnn50: 0, sampleCount: rawRr.length, acceptedCount: 0, artifactRatio: round(artifactRatio, 4) };
	const mean = accepted.reduce((a, b) => a + b, 0) / n;
	const meanHr = mean > 0 ? 60000 / mean : 0;
	const variance = accepted.reduce((a, b) => a + (b - mean) ** 2, 0) / n;
	const sdnn = Math.sqrt(variance);
	let sumSqDiff = 0;
	let nn50 = 0;
	for (let i = 1; i < n; i++) {
		const diff = accepted[i] - accepted[i - 1];
		sumSqDiff += diff * diff;
		if (Math.abs(diff) > 50) nn50++;
	}
	const rmssd = n > 1 ? Math.sqrt(sumSqDiff / (n - 1)) : 0;
	const pnn50 = n > 1 ? (nn50 / (n - 1)) * 100 : 0;
	return { meanHr: round(meanHr), sdnn: round(sdnn), rmssd: round(rmssd), pnn50: round(pnn50), sampleCount: rawRr.length, acceptedCount: n, artifactRatio: round(artifactRatio, 4) };
};

export const computeHrvFromText = (text: string): HrvResult => computeHrv(parseRrText(text));
```

**后端代码 2 —— `XinYi/Contexts/ParticipantManagement/Entities/HrvEntities.cs`（实体，新增；需先获批表结构）**：

```csharp
using Admin.NET.Core;
using SqlSugar;
using System.ComponentModel.DataAnnotations;

namespace Admin.NET.Application;

/// <summary>
/// 心忆轻训 HRV 生理记录（追加型 EntityBaseId，不软删/不物理删）。BLUE.MD 10A.3。
/// 采集以 WEB 手工填入为主（manual_rr / manual_metric），设备直连为远期。
/// </summary>
[SugarTable("xy_hrv_record", "心忆轻训HRV生理记录表")]
[SugarIndex("idx_xy_hrv_participant", nameof(ParticipantId), OrderByType.Asc)]
public class XyHrvRecord : EntityBaseId
{
    [SugarColumn(ColumnDescription = "被试Id")]
    public long ParticipantId { get; set; }

    [SugarColumn(ColumnDescription = "项目Id")]
    public long ProjectId { get; set; }

    /// <summary>关联训练SessionId，可空（静息基线为空）</summary>
    [SugarColumn(ColumnDescription = "SessionId", IsNullable = true)]
    public long? SessionId { get; set; }

    /// <summary>采集阶段：rest（静息基线）/ training（训练中）</summary>
    [SugarColumn(ColumnDescription = "采集阶段", Length = 16)]
    [MaxLength(16)]
    public string Phase { get; set; }

    /// <summary>原始 RR 间期序列 JSON（毫秒），仅 manual_rr/import 通道有值</summary>
    [SugarColumn(ColumnDescription = "RR间期JSON", ColumnDataType = "text", IsNullable = true)]
    public string RrIntervalsJson { get; set; }

    [SugarColumn(ColumnDescription = "平均心率")]
    public decimal MeanHr { get; set; }

    [SugarColumn(ColumnDescription = "SDNN")]
    public decimal Sdnn { get; set; }

    [SugarColumn(ColumnDescription = "RMSSD")]
    public decimal Rmssd { get; set; }

    [SugarColumn(ColumnDescription = "pNN50")]
    public decimal Pnn50 { get; set; }

    /// <summary>伪迹剔除率，仅有原始 RR 时有值</summary>
    [SugarColumn(ColumnDescription = "伪迹剔除率", IsNullable = true)]
    public decimal? ArtifactRatio { get; set; }

    [SugarColumn(ColumnDescription = "有效样本数")]
    public int SampleCount { get; set; }

    /// <summary>采集来源：manual_rr / manual_metric / import / bluetooth</summary>
    [SugarColumn(ColumnDescription = "采集来源", Length = 32)]
    [MaxLength(32)]
    public string CaptureSource { get; set; }

    [SugarColumn(ColumnDescription = "设备型号", Length = 64, IsNullable = true)]
    [MaxLength(64)]
    public string DeviceModel { get; set; }

    [SugarColumn(ColumnDescription = "采集时间")]
    public DateTime CaptureTime { get; set; } = DateTime.Now;

    [SugarColumn(ColumnDescription = "录入人UserId")]
    public long EnteredByUserId { get; set; }

    [SugarColumn(ColumnDescription = "备注", Length = 256, IsNullable = true)]
    [MaxLength(256)]
    public string Note { get; set; }
}
```

对应 DDL（追加到 `docs/xinyi/sql/xinyi_postgresql_schema.sql`，获批后执行）：

```sql
CREATE TABLE IF NOT EXISTS xy_hrv_record (
    id                 BIGINT PRIMARY KEY,
    participant_id     BIGINT NOT NULL,
    project_id         BIGINT NOT NULL,
    session_id         BIGINT NULL,
    phase              VARCHAR(16) NOT NULL,
    rr_intervals_json  TEXT NULL,
    mean_hr            NUMERIC(10,2) NOT NULL DEFAULT 0,
    sdnn               NUMERIC(10,2) NOT NULL DEFAULT 0,
    rmssd              NUMERIC(10,2) NOT NULL DEFAULT 0,
    pnn50              NUMERIC(10,2) NOT NULL DEFAULT 0,
    artifact_ratio     NUMERIC(6,4) NULL,
    sample_count       INT NOT NULL DEFAULT 0,
    capture_source     VARCHAR(32) NOT NULL,
    device_model       VARCHAR(64) NULL,
    capture_time       TIMESTAMP NOT NULL,
    entered_by_user_id BIGINT NOT NULL,
    note               VARCHAR(256) NULL,
    create_time        TIMESTAMP NULL
);
CREATE INDEX IF NOT EXISTS idx_xy_hrv_participant ON xy_hrv_record (participant_id);
COMMENT ON TABLE xy_hrv_record IS '心忆轻训HRV生理记录表（追加型）';
```

**后端代码 3 —— DTO（追加到 `XinYi/Contexts/ParticipantManagement/Dtos/`）**：

```csharp
using System.ComponentModel.DataAnnotations;

namespace Admin.NET.Application;

/// <summary>HRV 手工录入输入（科研端）。二选一：RrText（原始序列，推荐）或四项指标（应急）。</summary>
public sealed record XyHrvManualInput
{
    [Required] public long ParticipantId { get; init; }
    public long? SessionId { get; init; }
    /// <summary>采集阶段 rest/training</summary>
    [Required, MaxLength(16)] public string Phase { get; init; } = "rest";
    /// <summary>原始 RR 间期文本（毫秒，逗号/空格/换行分隔）。填写则由后端纯函数复算指标。</summary>
    public string RrText { get; init; }
    /// <summary>仅指标录入（RrText 为空时启用）：外部已算好的时域指标</summary>
    public decimal? MeanHr { get; init; }
    public decimal? Sdnn { get; init; }
    public decimal? Rmssd { get; init; }
    public decimal? Pnn50 { get; init; }
    [MaxLength(64)] public string DeviceModel { get; init; }
    [MaxLength(256)] public string Note { get; init; }
}

/// <summary>HRV 记录输出（科研端脱敏；仅暴露被试编号，不带真实姓名/主键关联）。</summary>
public sealed record XyHrvRecordOutput
{
    public long Id { get; init; }
    public string ParticipantNo { get; init; }
    public string Phase { get; init; }
    public decimal MeanHr { get; init; }
    public decimal Sdnn { get; init; }
    public decimal Rmssd { get; init; }
    public decimal Pnn50 { get; init; }
    public decimal? ArtifactRatio { get; init; }
    public int SampleCount { get; init; }
    public string CaptureSource { get; init; }
    public DateTime CaptureTime { get; init; }
    public bool IsMasked { get; init; } = true;
}
```

**后端代码 4 —— `ResearchAppService` 新增端点（科研端，AOP 角色准入）**：

```csharp
// 构造注入：private readonly SqlSugarRepository<XyHrvRecord> _hrvRep;

/// <summary>
/// HRV 手工录入（WEB 首期唯一通道）。RrText 优先→后端纯函数复算（可审计）；否则走仅指标录入。
/// </summary>
[HttpPost("hrv/manual-entry"), DisplayName("心忆轻训HRV手工录入")]
[XyAuthorize(XyRole.ResearchManager)]
public async Task<long> EnterHrvManually(XyHrvManualInput input)
{
    var participant = await _participantRep.GetByIdAsync(input.ParticipantId) ?? throw Oops.Oh("被试不存在");
    // 数据范围校验（显式可读，保留在业务方法中）
    EnsureResearchProjectAccess(participant.ProjectId);
    // 锁库保护：锁库后不得新增原始生理数据
    await EnsureProjectWritable(participant.ProjectId);
    // HRV 附加知情同意校验（BLUE.MD 10A.3）
    var hasHrvConsent = await _consentRep.IsAnyAsync(u =>
        u.ParticipantId == participant.Id && u.Scope == "HRV" && u.Status == XyConsentStatusEnum.Signed);
    if (!hasHrvConsent) throw Oops.Oh("该被试未签署 HRV 附加知情同意，不能录入生理数据。");

    var entity = new XyHrvRecord
    {
        ParticipantId = participant.Id,
        ProjectId = participant.ProjectId,
        SessionId = input.SessionId,
        Phase = string.IsNullOrWhiteSpace(input.Phase) ? "rest" : input.Phase.Trim(),
        DeviceModel = input.DeviceModel,
        Note = input.Note,
        CaptureTime = DateTime.Now,
        EnteredByUserId = _userManager.UserId
    };

    if (!string.IsNullOrWhiteSpace(input.RrText))
    {
        // 通道一：原始 RR 序列 → 纯函数复算（归档权威口径）
        var rr = XyHrvMetrics.ParseRrText(input.RrText);
        var m = XyHrvMetrics.Compute(rr);
        if (m.AcceptedCount < XyHrvMetrics.MinSampleCount)
            throw Oops.Oh($"有效 RR 间期样本过少（{m.AcceptedCount}<{XyHrvMetrics.MinSampleCount}），请检查录入数据。");
        entity.RrIntervalsJson = System.Text.Json.JsonSerializer.Serialize(rr);
        entity.MeanHr = (decimal)m.MeanHr;
        entity.Sdnn = (decimal)m.Sdnn;
        entity.Rmssd = (decimal)m.Rmssd;
        entity.Pnn50 = (decimal)m.Pnn50;
        entity.ArtifactRatio = (decimal)m.ArtifactRatio;
        entity.SampleCount = m.AcceptedCount;
        entity.CaptureSource = "manual_rr";
    }
    else
    {
        // 通道二：仅指标（应急，外部已算好，不可复算）
        if (input.MeanHr is null || input.Sdnn is null || input.Rmssd is null || input.Pnn50 is null)
            throw Oops.Oh("未提供 RR 序列时，MeanHR/SDNN/RMSSD/pNN50 必须全部填写。");
        entity.MeanHr = input.MeanHr.Value;
        entity.Sdnn = input.Sdnn.Value;
        entity.Rmssd = input.Rmssd.Value;
        entity.Pnn50 = input.Pnn50.Value;
        entity.ArtifactRatio = null;
        entity.SampleCount = 0;
        entity.CaptureSource = "manual_metric";
    }

    var saved = await _hrvRep.AsInsertable(entity).ExecuteReturnEntityAsync();

    // 审计（追加型，脱敏编号）
    await _auditRep.InsertAsync(new XyAuditEvent
    {
        UserId = _userManager.UserId,
        ParticipantId = participant.Id,
        ProjectId = participant.ProjectId,
        Action = "HrvRecordEntered",
        Summary = $"HRV 手工录入（{entity.CaptureSource}），被试 {participant.ParticipantNo}",
        EventTime = DateTime.Now
    });
    return saved.Id;
}

/// <summary>HRV 记录分页（科研端脱敏可见指标；原始 RR 仅 RawResearchData 角色导出）。</summary>
[HttpGet("hrv/page"), DisplayName("心忆轻训HRV记录分页")]
[XyAuthorize(XyRole.Research)]
public async Task<SqlSugarPagedList<XyHrvRecordOutput>> HrvPage([FromQuery] XyPageInput input)
{
    return await _hrvRep.AsQueryable()
        .LeftJoin<XyParticipant>((h, p) => h.ParticipantId == p.Id)
        .OrderBy(h => h.CreateTime, OrderByType.Desc)
        .Select((h, p) => new XyHrvRecordOutput
        {
            Id = h.Id,
            ParticipantNo = p.ParticipantNo,   // 仅脱敏编号，不 Join SysUser 拉真实姓名
            Phase = h.Phase,
            MeanHr = h.MeanHr,
            Sdnn = h.Sdnn,
            Rmssd = h.Rmssd,
            Pnn50 = h.Pnn50,
            ArtifactRatio = h.ArtifactRatio,
            SampleCount = h.SampleCount,
            CaptureSource = h.CaptureSource,
            CaptureTime = h.CaptureTime,
            IsMasked = true
        })
        .ToPagedListAsync(input.Page, input.PageSize);
}
```

> `EnsureResearchProjectAccess` / `EnsureProjectWritable` / `_consentRep` / `XyRole` / `_auditRep` 均为既有基础设施；`XyConsent.Scope` 若无 HRV 附加范围字段，可在同意模板加 `HRV` 版本条款（复用 `xy_consent` 现有结构，见 `BLUE.MD` 10A.3）。

**前端代码 —— `Web/src/views/xinyi-research/hrv/index.vue`（科研端录入页，新增，含即时预览）**：

```vue
<template>
	<XinyiSection title="HRV 生理记录" subtitle="WEB 手工填入（当前无法设备直连）。优先粘贴 RR 间期序列，系统即时复算指标。">
		<el-alert type="info" :closable="false" show-icon title="HRV 仅供研究分析，非诊断依据；录入前须确认被试已签署 HRV 附加知情同意。" style="margin-bottom: 12px" />
		<el-form :model="form" label-width="120px" style="max-width: 720px">
			<el-form-item label="被试">
				<el-select v-model="form.participantId" filterable placeholder="选择被试编号" style="width: 100%">
					<el-option v-for="p in participants" :key="p.id" :label="p.participantNo" :value="p.id" />
				</el-select>
			</el-form-item>
			<el-form-item label="采集阶段">
				<el-radio-group v-model="form.phase">
					<el-radio label="rest">静息基线</el-radio>
					<el-radio label="training">训练中</el-radio>
				</el-radio-group>
			</el-form-item>
			<el-form-item label="RR 间期(ms)">
				<el-input v-model="form.rrText" type="textarea" :rows="4" placeholder="粘贴 RR 间期序列，毫秒，逗号/空格/换行分隔，如：820, 812, 835, 800 ..." @input="preview" />
				<div class="xy-hrv-preview" v-if="form.rrText">
					<el-tag>MeanHR {{ metrics.meanHr }} bpm</el-tag>
					<el-tag type="success">SDNN {{ metrics.sdnn }} ms</el-tag>
					<el-tag type="success">RMSSD {{ metrics.rmssd }} ms</el-tag>
					<el-tag type="success">pNN50 {{ metrics.pnn50 }} %</el-tag>
					<el-tag type="warning">有效 {{ metrics.acceptedCount }}/{{ metrics.sampleCount }}，伪迹率 {{ (metrics.artifactRatio * 100).toFixed(1) }}%</el-tag>
				</div>
			</el-form-item>
			<el-divider>或：无 RR 序列时，仅录入外部已算好的指标</el-divider>
			<el-form-item label="MeanHR / SDNN">
				<el-input-number v-model="form.meanHr" :min="0" :precision="2" :disabled="!!form.rrText" />
				<el-input-number v-model="form.sdnn" :min="0" :precision="2" :disabled="!!form.rrText" style="margin-left: 8px" />
			</el-form-item>
			<el-form-item label="RMSSD / pNN50">
				<el-input-number v-model="form.rmssd" :min="0" :precision="2" :disabled="!!form.rrText" />
				<el-input-number v-model="form.pnn50" :min="0" :max="100" :precision="2" :disabled="!!form.rrText" style="margin-left: 8px" />
			</el-form-item>
			<el-form-item label="设备型号 / 备注">
				<el-input v-model="form.deviceModel" placeholder="如 Polar H10（可选）" style="width: 200px" />
				<el-input v-model="form.note" placeholder="备注（可选）" style="width: 260px; margin-left: 8px" />
			</el-form-item>
			<el-form-item>
				<el-button type="primary" :loading="saving" @click="submit">保存 HRV 记录</el-button>
			</el-form-item>
		</el-form>
	</XinyiSection>
</template>

<script setup lang="ts" name="xinyiResearchHrv">
import { onMounted, reactive, ref } from 'vue';
import { ElMessage } from 'element-plus';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import { xinyiApi } from '/@/api/xinyi';
import { computeHrvFromText, type HrvResult } from '/@/training-engine/core/hrv-metrics';

const participants = ref<any[]>([]);
const saving = ref(false);
const metrics = ref<HrvResult>({ meanHr: 0, sdnn: 0, rmssd: 0, pnn50: 0, sampleCount: 0, acceptedCount: 0, artifactRatio: 0 });
const form = reactive<any>({ participantId: undefined, phase: 'rest', rrText: '', meanHr: 0, sdnn: 0, rmssd: 0, pnn50: 0, deviceModel: '', note: '' });

// 前端即时预览（与后端同构口径；最终以后端复算入库为准）
const preview = () => { metrics.value = computeHrvFromText(form.rrText); };

const submit = async () => {
	if (!form.participantId) return ElMessage.warning('请先选择被试');
	if (!form.rrText && !(form.meanHr && form.sdnn && form.rmssd)) return ElMessage.warning('请粘贴 RR 序列，或完整填写四项指标');
	saving.value = true;
	try {
		await xinyiApi.hrvManualEntry(form);
		ElMessage.success('HRV 记录已保存');
		form.rrText = '';
		metrics.value = computeHrvFromText('');
	} finally {
		saving.value = false;
	}
};

onMounted(async () => {
	participants.value = (await xinyiApi.researchParticipantPage({ page: 1, pageSize: 200 }))?.items ?? [];
});
</script>

<style scoped>
.xy-hrv-preview { margin-top: 8px; display: flex; flex-wrap: wrap; gap: 8px; }
</style>
```

> **API 封装（`Web/src/api/xinyi/modules/research.ts` 追加）**：`hrvManualEntry: (data) => xinyiApi.post('/api/xinyi/research/hrv/manual-entry', data)`、`hrvPage: (params) => xinyiApi.get('/api/xinyi/research/hrv/page', { params })`。学生端仅在 `today`/个人报告展示“HRV 已记录/未记录”布尔态，不展示任何数值（非诊断化红线 10A.4）。

### 3.6A.4【G3】自适应引擎后端接线：`session/start` 下发难度推荐（对应 `BLUE.MD` 11.1）

**需求描述**：`XyNBackAdaptive`/`XyEmotionSafetyValve`/`XySpatialSpanAdaptive`/`XyDigitBackwardAdaptive` 已存在于 `Domain/` 且有单测，但**服务层零调用**（前端 `core/adaptive.ts` 自行算）。正式版必须由**后端在 `session/start` 下发难度推荐**，保证难度决策集中、可审计、可复现，前端只消费。

**注意点**：难度决策是纯函数（Functional Core）；服务层只查历史（副作用）再喂给纯函数；情绪安全阀在“当日压力显著高于近 7 日基线”时关怀降级；高风险自动切 Stroop 中性词。

**后端代码 1 —— 四类自适应算法纯函数（已存在于 `XinYi/Domain/XyAdaptiveEngine.cs`，权威口径，摘录）**：

```csharp
/// <summary>N-back 自适应难度阶梯：连续 5 次正确率≥80% 则 n+1，连续 3 次≤50% 则 n-1（profession.md 2.1）。</summary>
public static class XyNBackAdaptive
{
    public const int MinN = 1;
    public const int MaxN = 3;                 // MVP 上限 3-back
    public const int UpStreakThreshold = 5;
    public const double UpAccuracyThreshold = 0.80;
    public const int DownStreakThreshold = 3;
    public const double DownAccuracyThreshold = 0.50;

    public static int AdjustDifficulty(int currentN, IReadOnlyList<double> recentAccuracyRates)
    {
        if (recentAccuracyRates.Count == 0) return currentN;
        var upStreak = CountTrailingStreak(recentAccuracyRates, r => r >= UpAccuracyThreshold);
        if (upStreak >= UpStreakThreshold && currentN < MaxN) return currentN + 1;
        var downStreak = CountTrailingStreak(recentAccuracyRates, r => r <= DownAccuracyThreshold);
        if (downStreak >= DownStreakThreshold && currentN > MinN) return currentN - 1;
        return currentN;
    }

    private static int CountTrailingStreak(IReadOnlyList<double> values, Func<double, bool> predicate)
    {
        var count = 0;
        for (var i = values.Count - 1; i >= 0; i--) { if (predicate(values[i])) count++; else break; }
        return count;
    }

    public static string FormatLevel(int n) => $"{n}-back";
}

/// <summary>情绪安全阀：当日压力高于近 7 日基线 1 个标准差则关怀降级（profession.md 4.2）。</summary>
public static class XyEmotionSafetyValve
{
    public static bool ShouldTriggerCareDegradation(double todayStress, IReadOnlyList<double> recent7DayStresses)
    {
        if (recent7DayStresses.Count < 3) return false;
        var mean = recent7DayStresses.Average();
        var stdDev = Math.Sqrt(recent7DayStresses.Select(s => Math.Pow(s - mean, 2)).Average());
        return stdDev < 0.01 ? todayStress > mean + 1.0 : todayStress > mean + stdDev;
    }

    public static int ApplyCareDegradation(int baseN, bool triggered)
        => triggered ? Math.Max(baseN - 1, XyNBackAdaptive.MinN) : baseN;

    public static bool ShouldUseNeutralStroop(XyRiskLevelEnum riskLevel, bool emotionValveTriggered)
        => riskLevel >= XyRiskLevelEnum.Orange || emotionValveTriggered;

    public static bool ShouldInsertBreak(int consecutiveFailures, int threshold = 5) => consecutiveFailures >= threshold;
}

/// <summary>空间导航：连续 3 正确 +1，连续 2 错误 -1，范围 3~8。</summary>
public static class XySpatialSpanAdaptive
{
    public const int MinPathLength = 3;
    public const int MaxPathLength = 8;
    public const int UpStreak = 3;
    public const int DownStreak = 2;

    public static int AdjustPathLength(int currentLength, IReadOnlyList<bool> recentResults)
    {
        if (recentResults.Count == 0) return currentLength;
        var correctStreak = 0;
        for (var i = recentResults.Count - 1; i >= 0; i--) { if (recentResults[i]) correctStreak++; else break; }
        if (correctStreak >= UpStreak && currentLength < MaxPathLength) return currentLength + 1;
        var errorStreak = 0;
        for (var i = recentResults.Count - 1; i >= 0; i--) { if (!recentResults[i]) errorStreak++; else break; }
        if (errorStreak >= DownStreak && currentLength > MinPathLength) return currentLength - 1;
        return currentLength;
    }
}

/// <summary>数字倒背：连续 2 正确 +1，一次错误 -1，范围 2~7。</summary>
public static class XyDigitBackwardAdaptive
{
    public const int MinLength = 2;
    public const int MaxLength = 7;

    public static int AdjustLength(int currentLength, bool lastCorrect, int consecutiveCorrect)
    {
        if (lastCorrect && consecutiveCorrect >= 2 && currentLength < MaxLength) return currentLength + 1;
        if (!lastCorrect && currentLength > MinLength) return currentLength - 1;
        return currentLength;
    }
}
```

**后端代码 2 —— `XinYi/Domain/XyDifficultyRecommender.cs`（难度推荐编排纯函数，新增）**：

```csharp
namespace Admin.NET.Application;

/// <summary>
/// 训练难度推荐编排（Functional Core）。组合既有自适应纯函数 + 情绪安全阀，
/// 产出 session/start 下发的难度推荐。纯函数：不查库，输入历史表现/压力/风险，输出推荐与理由。
/// </summary>
public static class XyDifficultyRecommender
{
    /// <summary>难度推荐结果（不可变值对象），序列化后由 session/start 下发前端消费。</summary>
    public sealed record Recommendation(
        int Level,              // N-back n / 空间路径长度 / 数字序列长度
        string LevelLabel,      // 展示标签，如 "2-back"
        bool CareDegraded,      // 是否触发情绪关怀降级
        bool UseNeutralStroop,  // Stroop 是否用中性词版本
        bool InsertBreak,       // 是否建议插入呼吸休息
        string Reason);         // 推荐理由（可审计、非诊断化）

    /// <summary>N-back：基础阶梯 + 情绪安全阀关怀降级。</summary>
    public static Recommendation ForNBack(int currentN, IReadOnlyList<double> recentAccuracyRates,
        double todayStress, IReadOnlyList<double> recent7DayStresses, int consecutiveFailures, XyRiskLevelEnum riskLevel)
    {
        var baseN = XyNBackAdaptive.AdjustDifficulty(currentN, recentAccuracyRates);
        var valve = XyEmotionSafetyValve.ShouldTriggerCareDegradation(todayStress, recent7DayStresses);
        var finalN = XyEmotionSafetyValve.ApplyCareDegradation(baseN, valve);
        var reason = valve
            ? $"基础难度 {XyNBackAdaptive.FormatLevel(baseN)}，因近期压力偏高关怀降级至 {XyNBackAdaptive.FormatLevel(finalN)}"
            : $"按最近表现推荐 {XyNBackAdaptive.FormatLevel(finalN)}";
        return new Recommendation(finalN, XyNBackAdaptive.FormatLevel(finalN), valve, false,
            XyEmotionSafetyValve.ShouldInsertBreak(consecutiveFailures), reason);
    }

    /// <summary>Stroop：无 n 阶梯（Level 恒 1），主要决定中性词版本与休息。</summary>
    public static Recommendation ForStroop(double todayStress, IReadOnlyList<double> recent7DayStresses,
        int consecutiveFailures, XyRiskLevelEnum riskLevel)
    {
        var valve = XyEmotionSafetyValve.ShouldTriggerCareDegradation(todayStress, recent7DayStresses);
        var neutral = XyEmotionSafetyValve.ShouldUseNeutralStroop(riskLevel, valve);
        return new Recommendation(1, "standard", valve, neutral,
            XyEmotionSafetyValve.ShouldInsertBreak(consecutiveFailures),
            neutral ? "为降低情绪负荷，本次使用中性词版本" : "使用标准情绪词版本");
    }

    /// <summary>空间导航：路径长度阶梯。</summary>
    public static Recommendation ForSpatialSpan(int currentLength, IReadOnlyList<bool> recentResults, int consecutiveFailures)
    {
        var len = XySpatialSpanAdaptive.AdjustPathLength(currentLength, recentResults);
        return new Recommendation(len, $"path-{len}", false, false,
            XyEmotionSafetyValve.ShouldInsertBreak(consecutiveFailures), $"路径长度推荐 {len}");
    }

    /// <summary>数字倒背：数字序列长度阶梯。</summary>
    public static Recommendation ForDigitBackward(int currentLength, bool lastCorrect, int consecutiveCorrect, int consecutiveFailures)
    {
        var len = XyDigitBackwardAdaptive.AdjustLength(currentLength, lastCorrect, consecutiveCorrect);
        return new Recommendation(len, $"digits-{len}", false, false,
            XyEmotionSafetyValve.ShouldInsertBreak(consecutiveFailures), $"数字序列长度推荐 {len}");
    }

    /// <summary>无自适应任务（情绪日志/对照阅读）的兜底推荐。</summary>
    public static Recommendation None(int level = 0)
        => new(level, "n/a", false, false, false, "该任务类型无自适应难度");
}
```

**后端代码 3 —— `ClientAppService.StartSession` 接线（Imperative Shell）**：

```csharp
// 1) DTO 增字段：XyStartSessionOutput 增加
//    public string DifficultyRecommendationJson { get; set; }

// 2) StartSession 内，构造 output 前计算并序列化推荐：
var recommendation = await BuildDifficultyRecommendation(participant, task);

return new XyStartSessionOutput
{
    SessionId = id,
    ParticipantId = participant.Id,
    TaskId = task.Id,
    TaskType = task.TaskType,
    TaskName = task.Name,
    ParamsJson = task.ParamsJson,
    DifficultyRuleJson = task.DifficultyRuleJson,
    DifficultyRecommendationJson = System.Text.Json.JsonSerializer.Serialize(recommendation), // 下发难度推荐
    StartTime = entity.StartTime
};

// 3) 编排：查历史（副作用）→ 纯函数决策
/// <summary>为本次 Session 计算难度推荐：查历史表现/压力/风险后调用 XyDifficultyRecommender 纯函数。</summary>
private async Task<XyDifficultyRecommender.Recommendation> BuildDifficultyRecommendation(XyParticipant participant, XyTrainingTask task)
{
    // 最近 6 个已完成同类型 Session（时间倒序取回后反转为正序）
    var recentSessions = await _sessionRep.AsQueryable()
        .Where(u => u.ParticipantId == participant.Id && u.TaskType == task.TaskType
                    && u.Status == XySessionStatusEnum.Finished && u.TotalTrialsCount > 0)
        .OrderBy(u => u.CreateTime, OrderByType.Desc).Take(6).ToListAsync();
    recentSessions.Reverse();

    var recentAccuracyRates = recentSessions
        .Select(u => (double)u.CorrectTrialsCount / u.TotalTrialsCount).ToList();
    // 每场是否达标（≥60%）供空间导航路径阶梯使用
    var recentResults = recentAccuracyRates.Select(r => r >= 0.6).ToList();

    var (todayStress, recent7DayStresses) = await LoadStressSeries(participant.Id);

    // 连续挫败：末场正确率≤降级阈值时，以默认休息阈值(5)表意“建议插入呼吸休息”
    //（保守口径；细粒度可基于 Trial 连续错误，见保留项 #12）。
    // 注意：真实 Domain 无 ShouldInsertBreakThreshold()，XyEmotionSafetyValve.ShouldInsertBreak(failures, threshold=5)。
    const int breakThreshold = 5; // 对应 XyEmotionSafetyValve.ShouldInsertBreak 默认阈值
    var consecutiveFailures = recentAccuracyRates.Count > 0
        && recentAccuracyRates[^1] <= XyNBackAdaptive.DownAccuracyThreshold ? breakThreshold : 0;

    // 当前难度起点：解析上次 Session 难度或任务默认
    var currentLevel = ResolveCurrentLevel(task);

    return task.TaskType switch
    {
        XyTaskTypeEnum.NBack => XyDifficultyRecommender.ForNBack(currentLevel, recentAccuracyRates, todayStress, recent7DayStresses, consecutiveFailures, participant.RiskLevel),
        XyTaskTypeEnum.EmotionalStroop => XyDifficultyRecommender.ForStroop(todayStress, recent7DayStresses, consecutiveFailures, participant.RiskLevel),
        XyTaskTypeEnum.SpatialSpan => XyDifficultyRecommender.ForSpatialSpan(currentLevel, recentResults, consecutiveFailures),
        XyTaskTypeEnum.DigitBackward => XyDifficultyRecommender.ForDigitBackward(currentLevel, recentAccuracyRates.Count > 0 && recentAccuracyRates[^1] >= 0.6, CountTrailingTrue(recentResults), consecutiveFailures),
        _ => XyDifficultyRecommender.None(currentLevel)
    };
}

/// <summary>读取当日与近 7 日情绪日志压力序列（无数据返回空，安全阀自然不触发）。</summary>
private async Task<(double TodayStress, List<double> Recent7Days)> LoadStressSeries(long participantId)
{
    var since = DateTime.Today.AddDays(-7);
    // 情绪日志压力值：此处以“情绪日志类 Session 的某遥测字段/量表分”为口径，按实际情绪日志存储调整
    var logs = await _sessionRep.AsQueryable()
        .Where(u => u.ParticipantId == participantId && u.TaskType == XyTaskTypeEnum.EmotionLog && u.CreateTime >= since)
        .OrderBy(u => u.CreateTime, OrderByType.Asc)
        .Select(u => new { u.CreateTime, u.AverageReactionTime }) // 示例字段，替换为真实压力评分来源
        .ToListAsync();
    var series = logs.Select(u => (double)u.AverageReactionTime).ToList();
    var today = logs.Where(u => u.CreateTime >= DateTime.Today).Select(u => (double)u.AverageReactionTime).LastOrDefault();
    return (today, series);
}

/// <summary>解析任务默认起点难度（从 DifficultyRuleJson 的 "start"/"initN"，缺省 N-back=2、空间=3、数字=3）。</summary>
private static int ResolveCurrentLevel(XyTrainingTask task)
{
    var fallback = task.TaskType switch
    {
        XyTaskTypeEnum.NBack => 2,
        XyTaskTypeEnum.SpatialSpan => XySpatialSpanAdaptive.MinPathLength,
        XyTaskTypeEnum.DigitBackward => 3,
        _ => 1
    };
    if (string.IsNullOrWhiteSpace(task.DifficultyRuleJson)) return fallback;
    try
    {
        using var doc = System.Text.Json.JsonDocument.Parse(task.DifficultyRuleJson);
        if (doc.RootElement.TryGetProperty("start", out var s) && s.TryGetInt32(out var v)) return v;
        if (doc.RootElement.TryGetProperty("initN", out var n) && n.TryGetInt32(out var vn)) return vn;
    }
    catch { /* 配置非法则用兜底，Fail Safe */ }
    return fallback;
}

private static int CountTrailingTrue(IReadOnlyList<bool> values)
{
    var c = 0;
    for (var i = values.Count - 1; i >= 0; i--) { if (values[i]) c++; else break; }
    return c;
}
```

> **口径说明**：真实 `XyEmotionSafetyValve` **无** `ShouldInsertBreakThreshold()` 方法，其休息判定为 `ShouldInsertBreak(int consecutiveFailures, int threshold = 5)`；因此本段直接用字面量常量 `breakThreshold = 5` 表意“越过默认阈值即建议休息”，不臆造不存在的 API。`LoadStressSeries` 的压力来源按真实“情绪日志”存储解析（当前情绪日志走 `taskType=5` Session，压力评分存于其 `XyTrainingTrial`；若情绪值改存量表或专用表，则改查对应表）。

**前端消费 —— `session.ts` 的 `TrainingSessionContext` 增字段并透传（要点）**：

```typescript
// TrainingSessionContext 增加：
//   difficultyRecommendation?: { level: number; levelLabel: string; careDegraded: boolean; useNeutralStroop: boolean; insertBreak: boolean; reason: string };
// startTrainingSession 中解析：
//   const rec = record.difficultyRecommendationJson ? JSON.parse(String(record.difficultyRecommendationJson)) : undefined;
// 各任务运行时以后端推荐为准初始化难度（前端 core/adaptive.ts 仅作 Session 内即时微调 fallback）。
```

### 3.6A.5【G4】端到端回归：新增纯函数单测 + 权限/锁库集成守卫（对应 `BLUE.MD` 22 / 17.5）

**需求描述**：为 3.6A 新增的纯函数补齐无人值守单测；为“越权 403 / 锁库拒写 / Demo 只见脱敏”补集成回归，防止工程化优化引入回归。测试须能在 `--filter` 下**跳过 Selenium/`Console.ReadLine()` 阻塞项**（`AGENTS.md` 测试项目陷阱）。

**测试代码 1 —— `Admin.NET.Test/XinYi/Domain/XyHrvMetricsTests.cs`（新增，纯函数）**：

```csharp
using Admin.NET.Application;
using Xunit;

namespace Admin.NET.Test;

public class XyHrvMetricsTests
{
    [Fact]
    public void ParseRrText_MixedSeparators_ParsesAllPositiveNumbers()
    {
        var rr = XyHrvMetrics.ParseRrText("820, 812\n835  800；-5 abc 0 790");
        Assert.Equal(new double[] { 820, 812, 835, 800, 790 }, rr);
    }

    [Fact]
    public void RejectArtifacts_DropsOutOfRangeAndBigJumps()
    {
        // 250(<300 剔) / 2500(>2000 剔) / 与前值差>20% 剔
        var accepted = XyHrvMetrics.RejectArtifacts(new double[] { 800, 250, 810, 2500, 815, 1200 });
        Assert.Equal(new double[] { 800, 810, 815 }, accepted); // 1200 相对 815 差 47%>20% 被剔
    }

    [Fact]
    public void Compute_StableSeries_ProducesReasonableMetrics()
    {
        var rr = new double[] { 800, 810, 805, 815, 800, 812, 808, 804 };
        var m = XyHrvMetrics.Compute(rr);
        Assert.Equal(8, m.AcceptedCount);
        Assert.Equal(0, m.ArtifactRatio);
        Assert.InRange(m.MeanHr, 73, 76);   // 60000/~807 ≈ 74.3 bpm
        Assert.True(m.Sdnn > 0 && m.Rmssd > 0);
        Assert.InRange(m.Pnn50, 0, 100);
    }

    [Fact]
    public void Compute_TooFewSamples_ReportsArtifactRatio()
    {
        var m = XyHrvMetrics.Compute(new double[] { 100, 100 }); // 均 <300 全剔
        Assert.Equal(0, m.AcceptedCount);
        Assert.Equal(1.0, m.ArtifactRatio);
    }
}
```

**测试代码 2 —— `Admin.NET.Test/XinYi/Domain/XyTrialIntegrityTests.cs`（新增，纯函数）**：

```csharp
using Admin.NET.Application;
using Xunit;

namespace Admin.NET.Test;

public class XyTrialIntegrityTests
{
    private static readonly XyTrialIntegrity.TrialDigest[] Trials =
    {
        new(0, 512.4, true), new(1, 640.0, false), new(2, 480.9, true)
    };

    [Fact]
    public void Canonicalize_IsOrderInsensitive_ByTrialIndex()
    {
        var a = XyTrialIntegrity.Canonicalize(9, 3, 2, Trials);
        var shuffled = new[] { Trials[2], Trials[0], Trials[1] };
        var b = XyTrialIntegrity.Canonicalize(9, 3, 2, shuffled);
        Assert.Equal(a, b);
        Assert.Equal("9|3|2|0:512:1;1:640:0;2:481:1", a); // rt 四舍五入取整
    }

    [Fact]
    public void Verify_MatchingSignature_ReturnsTrue()
    {
        const string token = "one-time-session-token";
        var sig = XyTrialIntegrity.ComputeSignature(token, 9, 3, 2, Trials);
        Assert.True(XyTrialIntegrity.Verify(token, 9, 3, 2, Trials, sig));
    }

    [Fact]
    public void Verify_TamperedTotals_ReturnsFalse()
    {
        const string token = "one-time-session-token";
        var sig = XyTrialIntegrity.ComputeSignature(token, 9, 3, 2, Trials);
        Assert.False(XyTrialIntegrity.Verify(token, 9, 3, 3, Trials, sig)); // 篡改正确数
        Assert.False(XyTrialIntegrity.Verify("wrong-token", 9, 3, 2, Trials, sig));
    }
}
```

**测试代码 3 —— `Admin.NET.Test/XinYi/Domain/XyDifficultyRecommenderTests.cs`（新增，纯函数）**：

```csharp
using Admin.NET.Application;
using Xunit;

namespace Admin.NET.Test;

public class XyDifficultyRecommenderTests
{
    [Fact]
    public void ForNBack_FiveHighAccuracy_LevelsUp()
    {
        var acc = new double[] { 0.85, 0.9, 0.82, 0.88, 0.95 }; // 连续 5 次 ≥80%
        var rec = XyDifficultyRecommender.ForNBack(2, acc, todayStress: 3, recent7DayStresses: new double[] { 3, 3, 3 }, consecutiveFailures: 0, XyRiskLevelEnum.Green);
        Assert.Equal(3, rec.Level);
        Assert.False(rec.CareDegraded);
    }

    [Fact]
    public void ForNBack_HighStress_TriggersCareDegradation()
    {
        var acc = new double[] { 0.85, 0.9, 0.82, 0.88, 0.95 };
        // 近 7 日基线均值≈3，今日 9 远高于 +1SD → 关怀降级
        var rec = XyDifficultyRecommender.ForNBack(2, acc, todayStress: 9, recent7DayStresses: new double[] { 3, 3, 3, 3 }, consecutiveFailures: 0, XyRiskLevelEnum.Green);
        Assert.True(rec.CareDegraded);
        Assert.Equal(2, rec.Level); // 升到 3 后关怀降级 -1 = 2
    }

    [Fact]
    public void ForStroop_OrangeRisk_UsesNeutralWords()
    {
        var rec = XyDifficultyRecommender.ForStroop(3, new double[] { 3, 3, 3 }, 0, XyRiskLevelEnum.Orange);
        Assert.True(rec.UseNeutralStroop);
    }

    [Fact]
    public void ForSpatialSpan_ThreeCorrect_LevelsUp()
    {
        var rec = XyDifficultyRecommender.ForSpatialSpan(3, new[] { true, true, true }, 0);
        Assert.Equal(4, rec.Level);
    }

    [Fact]
    public void ForDigitBackward_TwoConsecutiveCorrect_LevelsUp()
    {
        var rec = XyDifficultyRecommender.ForDigitBackward(3, lastCorrect: true, consecutiveCorrect: 2, consecutiveFailures: 0);
        Assert.Equal(4, rec.Level);
    }
}
```

**集成回归（权限/锁库，随 G4 落地）**：

```csharp
// Admin.NET.Test/XinYi/Integration/XyAccessAndLockTests.cs（骨架，依赖测试宿主/WebApplicationFactory）
// 1) 越权 403：以学生 token 调 research/hrv/manual-entry → 期望 403（[XyAuthorize(ResearchManager)] 拦截）。
// 2) 锁库拒写：项目锁库后调 client training/session/upload → 期望 Fail Fast 拒收 + xy_audit_event 落 DataLockWriteBlocked。
// 3) Demo 只见脱敏：demo token 调 research/hrv/page → IsMasked=true，且不含真实姓名字段。
// 4) HMAC 拒收：伪造 IntegritySignature 调 session/upload → 拒收 + TrialIntegrityViolation 审计。
```

**运行命令（跳过 Selenium/阻塞项）**：

```powershell
cd C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Admin.NET
& 'C:\Program Files\dotnet\dotnet.exe' test .\Admin.NET.Test\Admin.NET.Test.csproj -f net10.0 `
  --filter "FullyQualifiedName~XyHrvMetricsTests|FullyQualifiedName~XyTrialIntegrityTests|FullyQualifiedName~XyDifficultyRecommenderTests|FullyQualifiedName~XyDomainTests|FullyQualifiedName~XyAdaptiveEngineTests"
```

> 前端可选 vitest：`training-engine/core/calibration.ts`、`hrv-metrics.ts`、`object-pool.ts`、`runtime/integrity.ts`（与后端 `XyTrialIntegrity` 对拍同一 canonical 向量，确保签名跨端一致）。

---

## 3.6A.6 学术补丁完整可运行代码（对应 `BLUE.MD 10B` 补丁 A/E/F/G，P0/P1）

> 本节把 `BLUE.MD 10B.8` 落地映射表中标注“✅ 落代码”的 4 项 P0/P1 学术补丁，落成**完整、可直接复制运行的实际代码**（非伪代码）。严格遵循 Functional Core + Imperative Shell、非诊断化红线与“复用既有引擎、优先无新表”原则；字段名/枚举/仓储/前端接口**均以 `Admin.NET-v2` 现有代码事实为准**（`XyScale.Code/ScoringRuleJson`、`XyScaleQuestion.ScaleId/QuestionText/Dimension/IsReverseScored`、`XyScaleOption.QuestionId/OptionText/Score/SortNo`、`ISqlSugarEntitySeedData<T>`、`training-engine` 的 `buildXxxTrials` + `createSeededRandom` 约定）。
>
> **落地顺序建议**：3.6A.6.1（AR(1)，纯函数最独立）→ 3.6A.6.2（元认知，复用反馈器/量表引擎）→ 3.6A.6.4（CEQ，仅枚举 + 种子）→ 3.6A.6.3（ABM，前端新任务）。互不阻塞，可并行。

### 3.6A.6.1【补丁 F】AR(1) 情绪惯性 / EMA 时序动力学（P1）

**需求描述**：`RiskManagement` 从“分数>阈值”静态预警，**并联**升级为“个体基线偏移 + 情绪惯性(ρ) + 训练中断”分层预警（JITAI tailoring）。首期**不改** `XyRiskAssessment`（保持既有静态规则），新增 `XyAffectiveDynamics` 纯函数为并联增强项，与静态等级**取更高者**。

**应用场景**：被试情绪日志（`XyTrainingSession.TaskType=EmotionLog` + 其 `XyTrainingTrial` 压力评分）持续拖尾（高 ρ）或当日显著偏离个体基线时，即使绝对分未到红色阈值，也触发橙/黄分层关注。

**注意点**：① 纯函数不查库、不诊断；② AR(1) 指标仅内部分层与科研分析，**不下发学生**（`BLUE.MD 10B.6` 非诊断化红线）；③ 样本 <5 回退静态规则；④ 情绪日志压力序列复用 `3.6A.4` 的 `LoadStressSeries` 口径。

**后端代码 1 —— `XinYi/Domain/XyAffectiveDynamics.cs`（纯函数核心，新增）**：

```csharp
using System;
using System.Collections.Generic;
using System.Linq;

namespace Admin.NET.Application;

/// <summary>
/// 情绪时序动力学（EMA/JITAI，计算精神病学）的函数式核心。BLUE.MD 10B.6 补丁 F。
/// 输入个体情绪日志压力时间序列（按时间正序，末位为当日），输出：
///  - 情绪惯性 ρ：一阶自相关（AR(1)：Y_t = μ + ρ·Y_{t-1} + ε_t），ρ 趋近 1 表示负性情绪拖尾、难自愈；
///  - 情绪变异性：样本标准差（rolling SD）；
///  - 情绪不稳定性：RMSSD（相邻差方均根）；
///  - 个体内基线偏移：当日相对个体历史均值的 z 分（within-person baseline offset）。
/// 纯函数：无副作用、确定性、可单测；不查库、不诊断。副作用（查历史情绪日志、写预警）由 RiskManagement AppService 负责。
/// </summary>
public static class XyAffectiveDynamics
{
    /// <summary>产出动态指标所需最少样本数；不足则回退静态规则。</summary>
    public const int MinSampleCount = 5;

    /// <summary>高情绪惯性阈值（ρ ≥ 此值视为负性情绪拖尾）。</summary>
    public const double HighInertiaThreshold = 0.6;

    /// <summary>个体内基线显著偏移阈值（z 分）。</summary>
    public const double BaselineShiftZThreshold = 1.5;

    /// <summary>情绪动力学分析结果（不可变值对象）。</summary>
    public sealed record Dynamics(
        double Inertia,          // 一阶自相关 ρ ∈ [-1,1]
        double Variability,      // 样本标准差
        double Instability,      // RMSSD（相邻差方均根）
        double BaselineOffsetZ,  // 当日相对个体历史均值的 z 分
        int SampleCount,
        bool HasEnoughData);

    /// <summary>样本不足时的空结果。</summary>
    public static readonly Dynamics Insufficient = new(0, 0, 0, 0, 0, false);

    /// <summary>计算情绪时序动力学指标。stressSeries 按时间正序，末位为当日。</summary>
    public static Dynamics Analyze(IReadOnlyList<double> stressSeries)
    {
        if (stressSeries is null || stressSeries.Count < MinSampleCount)
            return Insufficient;

        var n = stressSeries.Count;
        var mean = stressSeries.Average();
        var variance = stressSeries.Sum(x => (x - mean) * (x - mean)) / n;
        var sd = Math.Sqrt(variance);

        // 一阶自相关 ρ（AR(1) 情绪惯性）；方差为 0 时惯性无定义，记 0
        var inertia = 0.0;
        if (variance > 1e-9)
        {
            var cov = 0.0;
            for (var i = 1; i < n; i++)
                cov += (stressSeries[i] - mean) * (stressSeries[i - 1] - mean);
            cov /= n; // 与总体方差同口径
            inertia = cov / variance;
        }

        // RMSSD：相邻差方均根（情绪不稳定性）
        var sumSqDiff = 0.0;
        for (var i = 1; i < n; i++)
        {
            var d = stressSeries[i] - stressSeries[i - 1];
            sumSqDiff += d * d;
        }
        var instability = n > 1 ? Math.Sqrt(sumSqDiff / (n - 1)) : 0;

        // 个体内基线偏移：当日相对历史（不含当日）均值的 z 分
        var today = stressSeries[^1];
        var history = stressSeries.Take(n - 1).ToList();
        var histMean = history.Average();
        var histSd = Math.Sqrt(history.Sum(x => (x - histMean) * (x - histMean)) / history.Count);
        var z = histSd > 1e-9
            ? (today - histMean) / histSd
            : (today > histMean ? BaselineShiftZThreshold : 0);

        return new Dynamics(
            Math.Round(inertia, 4), Math.Round(sd, 4), Math.Round(instability, 4),
            Math.Round(z, 4), n, true);
    }

    /// <summary>
    /// 依据动力学指标产出“动态并联预警等级”。与静态 XyRiskAssessment 并联，调用方取更高等级。
    /// 非诊断化：仅产出内部分层等级与理由（risk formulation：看组合而非单一分数），不生成任何面向学生的结论。
    /// </summary>
    /// <param name="d">动力学指标</param>
    /// <param name="trainingInterrupted">近期训练是否中断（漏训）</param>
    public static (XyRiskLevelEnum Level, string Reason) DeriveAlert(Dynamics d, bool trainingInterrupted)
    {
        if (!d.HasEnoughData)
            return (XyRiskLevelEnum.Green, "情绪日志样本不足，回退静态规则");

        var highInertia = d.Inertia >= HighInertiaThreshold;
        var baselineShift = d.BaselineOffsetZ >= BaselineShiftZThreshold;

        if (highInertia && baselineShift)
            return (XyRiskLevelEnum.Orange, $"情绪惯性偏高(ρ={d.Inertia})且当日显著高于个体基线(z={d.BaselineOffsetZ})");
        if (baselineShift || (highInertia && trainingInterrupted))
            return (XyRiskLevelEnum.Yellow, highInertia
                ? $"情绪惯性偏高(ρ={d.Inertia})且训练中断"
                : $"当日显著高于个体基线(z={d.BaselineOffsetZ})");
        return (XyRiskLevelEnum.Green, "情绪波动在个体常态范围内");
    }
}
```

**前端代码 —— `Web/src/training-engine/core/affective-dynamics.ts`（科研端预览同构，新增，可选）**：

```typescript
// 情绪时序动力学预览（科研端趋势图用，与后端 Domain/XyAffectiveDynamics.cs 同构；归档以后端为权威）。BLUE.MD 10B.6 补丁 F。
// 注意：前端仅用于科研端/教师端内部可视化，绝不向学生端展示 ρ/变异性数值或结论。
export const MIN_SAMPLE_COUNT = 5;
export const HIGH_INERTIA_THRESHOLD = 0.6;
export const BASELINE_SHIFT_Z_THRESHOLD = 1.5;

export interface AffectiveDynamics {
	inertia: number;
	variability: number;
	instability: number;
	baselineOffsetZ: number;
	sampleCount: number;
	hasEnoughData: boolean;
}

const round = (v: number, d = 4) => { const p = 10 ** d; return Math.round(v * p) / p; };

export const analyzeAffectiveDynamics = (stressSeries: number[]): AffectiveDynamics => {
	const n = stressSeries.length;
	if (n < MIN_SAMPLE_COUNT) {
		return { inertia: 0, variability: 0, instability: 0, baselineOffsetZ: 0, sampleCount: n, hasEnoughData: false };
	}
	const mean = stressSeries.reduce((a, b) => a + b, 0) / n;
	const variance = stressSeries.reduce((a, b) => a + (b - mean) ** 2, 0) / n;
	const sd = Math.sqrt(variance);

	let inertia = 0;
	if (variance > 1e-9) {
		let cov = 0;
		for (let i = 1; i < n; i++) cov += (stressSeries[i] - mean) * (stressSeries[i - 1] - mean);
		inertia = cov / n / variance;
	}

	let sumSqDiff = 0;
	for (let i = 1; i < n; i++) sumSqDiff += (stressSeries[i] - stressSeries[i - 1]) ** 2;
	const instability = n > 1 ? Math.sqrt(sumSqDiff / (n - 1)) : 0;

	const today = stressSeries[n - 1];
	const history = stressSeries.slice(0, n - 1);
	const histMean = history.reduce((a, b) => a + b, 0) / history.length;
	const histSd = Math.sqrt(history.reduce((a, b) => a + (b - histMean) ** 2, 0) / history.length);
	const z = histSd > 1e-9 ? (today - histMean) / histSd : (today > histMean ? BASELINE_SHIFT_Z_THRESHOLD : 0);

	return {
		inertia: round(inertia), variability: round(sd), instability: round(instability),
		baselineOffsetZ: round(z), sampleCount: n, hasEnoughData: true,
	};
};
```

**后端代码 2 —— `RiskManagement` 并联接线（Imperative Shell，写入 `RiskAppService` 或复用既有风险评估入口）**：

```csharp
// RiskManagement/Services/RiskAppService.cs（并联增强，命令式外壳）
// 在既有静态评估（XyRiskAssessment）之外，并联情绪动力学预警，取更高等级；仅内部可见，不下发学生。
private async Task<XyRiskLevelEnum> EvaluateWithAffectiveDynamics(XyParticipant participant, XyRiskLevelEnum staticLevel)
{
    // ① 副作用：查该被试近 14 日情绪日志压力序列（按时间正序，复用 3.6A.4 LoadStressSeries 口径）
    var stressSeries = await LoadStressSeries(participant.Id, days: 14);
    var trainingInterrupted = await HasRecentTrainingGap(participant.Id, gapDays: 2);

    // ② 纯函数：计算动力学 + 派生并联预警（无副作用、可复现、可审计）
    var dynamics = XyAffectiveDynamics.Analyze(stressSeries);
    var (dynamicLevel, reason) = XyAffectiveDynamics.DeriveAlert(dynamics, trainingInterrupted);

    // ③ 取更高等级（枚举值越大风险越高）
    var finalLevel = (XyRiskLevelEnum)Math.Max((int)staticLevel, (int)dynamicLevel);

    // ④ 仅在动态判据抬升等级时落审计（内部可见、脱敏、非诊断化，不生成学生端结论）
    if (dynamicLevel > staticLevel)
    {
        await _auditRep.InsertAsync(new XyAuditEvent
        {
            ProjectId = participant.ProjectId,
            Action = "AffectiveDynamicsAlert",
            Summary = $"情绪动力学并联预警：{reason}；被试={participant.ParticipantNo}",
            EventTime = DateTime.Now,
            UserId = _userManager.UserId
        });
    }
    return finalLevel;
}

// 情绪日志压力序列：情绪日志会话（TaskType=EmotionLog）的压力评分，按时间正序（末位当日）。
private async Task<List<double>> LoadStressSeries(long participantId, int days)
{
    var since = DateTime.Today.AddDays(-days);
    // 情绪日志压力评分存于 XyTrainingTrial（Payload/评分列），此处按业务实际字段解析；空值跳过。
    var sessions = await _sessionRep.AsQueryable()
        .Where(u => u.ParticipantId == participantId
                    && u.TaskType == XyTaskTypeEnum.EmotionLog
                    && u.CreateTime >= since)
        .OrderBy(u => u.CreateTime)
        .ToListAsync();
    var series = new List<double>();
    foreach (var s in sessions)
    {
        var stress = await ResolveSessionStress(s.Id); // 解析该情绪日志会话的“今日压力”评分（0~10）
        if (stress.HasValue) series.Add(stress.Value);
    }
    return series;
}
```

> **接线要点**：`LoadStressSeries`/`HasRecentTrainingGap`/`ResolveSessionStress` 为副作用查询（命令式外壳），归属 `RiskManagement` 服务。注意与 `3.6A.4`（Training 上下文 `ClientAppService`）的同名 `LoadStressSeries` **签名不同**——后者返回“今日 + 近 7 日”二元组供情绪安全阀用，本节这一版返回按时间正序的**完整压力序列** `List<double>` 供 AR(1) 用；二者“取压力评分”的解析口径一致，但分属不同上下文、各自实现，不共用方法。`XyAffectiveDynamics` 纯函数**零数据库依赖**。并联而非替换，保证既有静态规则回归不破。

**单元测试 —— `Admin.NET.Test/XinYi/XyAffectiveDynamicsTests.cs`（可 `--filter` 无人值守运行）**：

```csharp
using Admin.NET.Application;
using Xunit;

public class XyAffectiveDynamicsTests
{
    [Fact]
    public void Analyze_InsufficientSamples_ReturnsInsufficient()
    {
        var d = XyAffectiveDynamics.Analyze(new double[] { 3, 4, 5 });
        Assert.False(d.HasEnoughData);
        Assert.Equal(0, d.Inertia);
    }

    [Fact]
    public void Analyze_SmoothMonotonicSeries_HasHighInertia()
    {
        // 平滑单调序列 → 强正一阶自相关（惯性偏高）。
        // 手算校验：{2..10}(n=9) 的 lag-1 自相关 = (40/9)/(60/9) ≈ 0.667 > 0.6 阈值。
        // 注意：更短的 {2..8}(n=7) 因边缘效应仅 ≈0.571，不足以越阈，故用 n=9 序列。
        var d = XyAffectiveDynamics.Analyze(new double[] { 2, 3, 4, 5, 6, 7, 8, 9, 10 });
        Assert.True(d.HasEnoughData);
        Assert.True(d.Inertia > XyAffectiveDynamics.HighInertiaThreshold);
    }

    [Fact]
    public void DeriveAlert_TodayFarAbovePersonalBaseline_EscalatesAtLeastYellow()
    {
        // 长期低压力后当日骤升 → 个体内基线显著偏移
        var d = XyAffectiveDynamics.Analyze(new double[] { 2, 2, 2, 2, 2, 9 });
        var (level, _) = XyAffectiveDynamics.DeriveAlert(d, trainingInterrupted: false);
        Assert.True(level >= XyRiskLevelEnum.Yellow);
    }

    [Fact]
    public void DeriveAlert_StableSeries_StaysGreen()
    {
        var d = XyAffectiveDynamics.Analyze(new double[] { 4, 5, 4, 5, 4, 5 });
        var (level, _) = XyAffectiveDynamics.DeriveAlert(d, trainingInterrupted: false);
        Assert.Equal(XyRiskLevelEnum.Green, level);
    }
}
```

### 3.6A.6.2【补丁 A】元认知重构反馈 + MCQ-C 精简量表（P0）

**需求描述**：把假设链“工作记忆↑→元认知监控↑→焦虑↓”做实——① `XyFeedbackGenerator` 新增**纯函数** `MetacognitiveRestructuring(...)`，从元认知重构角度反馈（强调“识别并主动切换注意、放下无效担忧”的能力，而非“焦虑降低”）；② `ScaleAssessment` 复用既有量表引擎接入 MCQ-C 精简量表（**无新表**，仅追加量表种子）。

**注意点**：① 反馈文案**必然通过** `XyFeedbackGenerator.IsCompliant` 非诊断化校验（不含 `ForbiddenTerms`）；② MCQ-C 得分对外称“元认知信念倾向”，不向学生展示分数结论。

**后端代码 1 —— `XinYi/Domain/XyFeedbackGenerator.cs` 增量方法（在既有类内新增，纯函数）**：

```csharp
/// <summary>
/// 元认知重构反馈（S-REF/MCT，BLUE.MD 10B.2 补丁 A）。
/// 从“执行功能训练”过渡到“情绪调节效能”：强调“识别并主动切换注意、放下无效担忧”的能力，
/// 而非“焦虑降低/症状改善”。纯函数；输出必然通过 IsCompliant 非诊断化校验（不含 ForbiddenTerms）。
/// </summary>
/// <param name="distractorResistRate">对情绪性干扰的抗干扰正确率（0~1），越高表示越能主动放下反刍干扰</param>
/// <param name="attentionSwitchStable">注意切换稳定性是否较上次更稳定</param>
/// <returns>元认知重构文案（非诊断化）</returns>
public static string MetacognitiveRestructuring(double distractorResistRate, bool attentionSwitchStable)
{
    var core = distractorResistRate >= 0.8
        ? "这次你成功识别并放下了不少无意义的干扰，说明你完全有能力主动把注意力从担忧上收回来。"
        : distractorResistRate >= 0.5
            ? "这次你在有干扰的情况下坚持完成了任务，练习“识别干扰、再把注意力放回任务”本身就是进步。"
            : "有干扰时坚持完成并不容易，能开始练习“注意到担忧、再把注意力放回任务”，就已经是有效的一步。";
    var tail = attentionSwitchStable
        ? "你识别并切换注意的能力比上次更稳定了。"
        : "按自己的节奏继续练习，注意切换会越来越自然。";
    return core + tail;
}
```

> **合规自证**：上述所有分支均不含 `ForbiddenTerms`（“焦虑症/诊断/症状/患者/治疗/治愈”等），`XyFeedbackGenerator.IsCompliant(...)` 返回 `true`。可在 `3.6A.5` 回归中加一条 `Assert.True(XyFeedbackGenerator.IsCompliant(XyFeedbackGenerator.MetacognitiveRestructuring(0.9, true)))`。

**后端代码 2 —— MCQ-C 精简量表种子 `XinYi/SeedData/XyMcqcScaleSeedData.cs`（复用量表引擎，字段名与 `XyScale`/`XyScaleQuestion`/`XyScaleOption` 事实一致）**：

```csharp
using Admin.NET.Core;
using SqlSugar;

namespace Admin.NET.Application;

/// <summary>MCQ-C 元认知信念精简量表种子（补丁 A，复用量表引擎，无新表；固定 Id 幂等）。</summary>
public class XyMcqcScaleSeedData : ISqlSugarEntitySeedData<XyScale>
{
    private static readonly System.DateTime T = System.DateTime.Parse("2026-07-07 00:00:00");
    public IEnumerable<XyScale> HasData() => new[]
    {
        new XyScale
        {
            Id = 1320200000260,
            Name = "MCQ-C 元认知信念精简量表",
            Code = "MCQ-C-BRIEF",
            Version = "v1.0",
            // 两维度：积极元认知信念(担忧有用) / 消极元认知信念(担忧不可控且危险)；4 级李克特，维度求和
            ScoringRuleJson = """{"dimensions":["积极元认知信念","消极元认知信念"],"scoring":"sum","likert":4}""",
            IsEnabled = true,
            CreateTime = T,
            TenantId = SqlSugarConst.DefaultTenantId
        }
    };
}

/// <summary>MCQ-C 题目种子（6 题，两维度各 3 题；均正向计分示例）。</summary>
public class XyMcqcQuestionSeedData : ISqlSugarEntitySeedData<XyScaleQuestion>
{
    private static readonly System.DateTime T = System.DateTime.Parse("2026-07-07 00:00:00");
    public IEnumerable<XyScaleQuestion> HasData() => new[]
    {
        new XyScaleQuestion { Id = 1320200000261, ScaleId = 1320200000260, SortNo = 1, QuestionText = "提前担心可以帮助我更好地应对问题。", Dimension = "积极元认知信念", IsReverseScored = false, CreateTime = T, TenantId = SqlSugarConst.DefaultTenantId },
        new XyScaleQuestion { Id = 1320200000262, ScaleId = 1320200000260, SortNo = 2, QuestionText = "多想一想坏的可能，能让我更有准备。", Dimension = "积极元认知信念", IsReverseScored = false, CreateTime = T, TenantId = SqlSugarConst.DefaultTenantId },
        new XyScaleQuestion { Id = 1320200000263, ScaleId = 1320200000260, SortNo = 3, QuestionText = "反复思考问题有助于我把事情做对。", Dimension = "积极元认知信念", IsReverseScored = false, CreateTime = T, TenantId = SqlSugarConst.DefaultTenantId },
        new XyScaleQuestion { Id = 1320200000264, ScaleId = 1320200000260, SortNo = 4, QuestionText = "一旦开始担心，我就很难停下来。", Dimension = "消极元认知信念", IsReverseScored = false, CreateTime = T, TenantId = SqlSugarConst.DefaultTenantId },
        new XyScaleQuestion { Id = 1320200000265, ScaleId = 1320200000260, SortNo = 5, QuestionText = "我控制不住地去想那些让我不安的念头。", Dimension = "消极元认知信念", IsReverseScored = false, CreateTime = T, TenantId = SqlSugarConst.DefaultTenantId },
        new XyScaleQuestion { Id = 1320200000266, ScaleId = 1320200000260, SortNo = 6, QuestionText = "如果不去担心，我担心自己会失控。", Dimension = "消极元认知信念", IsReverseScored = false, CreateTime = T, TenantId = SqlSugarConst.DefaultTenantId }
    };
}

/// <summary>MCQ-C 选项种子（4 级李克特，每题共用同一套选项分值：0~3）。</summary>
public class XyMcqcOptionSeedData : ISqlSugarEntitySeedData<XyScaleOption>
{
    private static readonly System.DateTime T = System.DateTime.Parse("2026-07-07 00:00:00");
    private static readonly (string Text, decimal Score)[] Likert4 =
    {
        ("完全不符合", 0m), ("有点符合", 1m), ("比较符合", 2m), ("非常符合", 3m)
    };

    public IEnumerable<XyScaleOption> HasData()
    {
        var list = new List<XyScaleOption>();
        long optionId = 1320200000270;
        for (long questionId = 1320200000261; questionId <= 1320200000266; questionId++)
        {
            for (var i = 0; i < Likert4.Length; i++)
            {
                list.Add(new XyScaleOption
                {
                    Id = optionId++,
                    QuestionId = questionId,
                    OptionText = Likert4[i].Text,
                    Score = Likert4[i].Score,
                    SortNo = i + 1,
                    CreateTime = T,
                    TenantId = SqlSugarConst.DefaultTenantId
                });
            }
        }
        return list;
    }
}
```

> **落地说明**：MCQ-C 完全复用既有量表引擎（发放/作答/计分/时点调度），**不新增任何表或服务**；前端复用 `xinyi-client` 测评页，仅新增该量表种子即可配置发放。得分只写入科研/教师内部视图，学生端仅提示“已完成本次测评”（`XyFeedbackGenerator.ScaleFeedback` 既有非诊断化文案）。

### 3.6A.6.3【补丁 E】ABM 点探测（Dot-Probe）前端任务骨架（P1）

**需求描述**：把改良 Dot-Probe 作为 `taskType=7` 引入干预矩阵，训练“从威胁刺激主动脱离”。复用既有 `training-engine` 的 `buildXxxTrials` + `createSeededRandom` 约定与上报/质控管线，**无新表**（Trial 附加 `probe_congruent` 进 `ExtJson`）。**定位为“与 WMT 联合靶向、待 RCT 验证的认知偏向干预模块”**，不写“必然有效”。

**注意点**：① 训练版探针偏向“中性词一侧”（不一致试次占多数）以训练威胁脱离；评估版 `congruentRatio=0.5`；② 注意偏向分数仅科研分析用，不下发学生；③ 需在 `types/task.ts` 的 `XyTaskKind` 增加 `'dot-probe'`。

**前端代码 —— `Web/src/training-engine/tasks/dot-probe/index.ts`（新增，与 `emotional-stroop/index.ts` 同构）**：

```typescript
import { createSeededRandom, pick, type RandomGenerator, type RandomSeed } from '../../core/randomizer';

// ABM 点探测（Dot-Probe）：威胁词/中性词成对呈现后，探针出现在某一侧，被试判断探针位置（左 KeyF / 右 KeyJ）。
// 训练版：探针更多出现在“中性词一侧”（不一致试次），训练“从威胁刺激主动脱离”（MacLeod ABM）。BLUE.MD 10B.6 补丁 E。
export const dotProbeThreatWords = ['考试', '失败', '否定', '孤立', '落后', '批评'];
export const dotProbeNeutralWords = ['桌子', '窗帘', '钥匙', '树木', '街道', '水杯'];

export type ProbeSide = 'left' | 'right';

export interface DotProbeTrial {
	threatWord: string;
	neutralWord: string;
	threatSide: ProbeSide;   // 威胁词所在侧
	probeSide: ProbeSide;    // 探针出现侧
	congruent: boolean;      // 探针是否与威胁词同侧（一致试次）
	correctCode: string;     // 期望按键：左 KeyF / 右 KeyJ
}

// total 试次数；congruentRatio 一致试次占比（训练版 0.2 偏向不一致，评估版 0.5）。
export const buildDotProbeTrials = (
	total = 32,
	congruentRatio = 0.2,
	random?: RandomGenerator | RandomSeed,
): DotProbeTrial[] => {
	const rng = typeof random === 'function' ? random : createSeededRandom(random ?? `dot-probe:${total}:${congruentRatio}`);
	return Array.from({ length: total }, () => {
		const threatWord = pick(dotProbeThreatWords, rng);
		const neutralWord = pick(dotProbeNeutralWords, rng);
		const threatSide: ProbeSide = rng() < 0.5 ? 'left' : 'right';
		const congruent = rng() < congruentRatio;
		const probeSide: ProbeSide = congruent ? threatSide : threatSide === 'left' ? 'right' : 'left';
		return {
			threatWord,
			neutralWord,
			threatSide,
			probeSide,
			congruent,
			correctCode: probeSide === 'left' ? 'KeyF' : 'KeyJ',
		};
	});
};

// 注意偏向分数（ABI，仅科研分析用，不下发学生）：不一致试次 RT 均值 − 一致试次 RT 均值。
// 正值表示对威胁刺激存在注意偏向（脱离困难）。纯函数。
export const attentionBiasIndex = (
	trials: { congruent: boolean; reactionTimeMs: number; correct: boolean }[],
): number => {
	const valid = trials.filter((t) => t.correct && t.reactionTimeMs > 0);
	const incongruent = valid.filter((t) => !t.congruent).map((t) => t.reactionTimeMs);
	const congruent = valid.filter((t) => t.congruent).map((t) => t.reactionTimeMs);
	if (!incongruent.length || !congruent.length) return 0;
	const mean = (xs: number[]) => xs.reduce((a, b) => a + b, 0) / xs.length;
	return Math.round((mean(incongruent) - mean(congruent)) * 100) / 100;
};
```

> **接入说明**：后端复用 `xy_training_task`（新增一条 `TaskType=7 DotProbe` 任务，`ParamsJson` 携带 `total`/`congruentRatio`）；`XyTaskTypeEnum` 需新增 `DotProbe = 7`（枚举扩展，属结构性变更，按 `AGENTS.md` 先获批）。Trial 上报走既有 `session/upload` 管线，`probe_congruent` 写入 `XyTrainingTrial.ExtJson`，不新增列。菜单/路由参照既有训练任务页新增一页。

### 3.6A.6.4【补丁 G】CEQ 期望等效：T0_5 时点 + 量表种子（P1）

**需求描述**：在干预第一周末（`T0_5`）对干预组与对照组同发 CEQ（治疗可信度/改善期望问卷），分析时作协变量（ANCOVA/LMM）剔除安慰剂效应。复用量表引擎，仅新增枚举值与量表种子，**不改现有时点调度语义**。

**注意点**：① `T0_5` 仅新增枚举，既有 T0/Weekly/T1/T2/T3/Feedback 调度不变；② CEQ 属研究测量，**不向学生反馈任何结论**；③ 依赖 `#9 ControlReading` 全栈进入 pilot（`BLUE.MD 27A-G6`）。

**后端代码 1 —— `XinYi/Shared/Enums.cs` 时点枚举扩展（新增枚举值）**：

```csharp
// XyScaleTimePointEnum 现有值：T0=0, Weekly=1, T1=2, T2=3, T3=4, Feedback=5。
// 新增 T0.5（干预第一周末）时点，取下一个未占用序号 6，绝不复用 5（=Feedback），避免枚举值冲突：
[Description("干预第一周末(CEQ)")]
T0_5 = 6,   // 追加在既有值之后，既有 T0/Weekly/T1/T2/T3/Feedback 序号与调度完全不变
```

**后端代码 2 —— CEQ 量表种子 `XinYi/SeedData/XyCeqScaleSeedData.cs`（复用量表引擎）**：

```csharp
using Admin.NET.Core;
using SqlSugar;

namespace Admin.NET.Application;

/// <summary>CEQ 治疗可信度/改善期望问卷种子（补丁 G，复用量表引擎，无新表；固定 Id 幂等）。</summary>
public class XyCeqScaleSeedData : ISqlSugarEntitySeedData<XyScale>
{
    private static readonly System.DateTime T = System.DateTime.Parse("2026-07-07 00:00:00");
    public IEnumerable<XyScale> HasData() => new[]
    {
        new XyScale
        {
            Id = 1320200000280,
            Name = "CEQ 治疗可信度与期望问卷",
            Code = "CEQ-BRIEF",
            Version = "v1.0",
            // 两维度：可信度(credibility) / 改善期望(expectancy)；9 级评分（CEQ 经典 1~9），维度求和
            ScoringRuleJson = """{"dimensions":["可信度","改善期望"],"scoring":"sum","likert":9}""",
            IsEnabled = true,
            CreateTime = T,
            TenantId = SqlSugarConst.DefaultTenantId
        }
    };
}

/// <summary>CEQ 题目种子（6 题：可信度 3 + 改善期望 3）。</summary>
public class XyCeqQuestionSeedData : ISqlSugarEntitySeedData<XyScaleQuestion>
{
    private static readonly System.DateTime T = System.DateTime.Parse("2026-07-07 00:00:00");
    public IEnumerable<XyScaleQuestion> HasData() => new[]
    {
        new XyScaleQuestion { Id = 1320200000281, ScaleId = 1320200000280, SortNo = 1, QuestionText = "你认为现在这种训练对改善状态有多合理可信？", Dimension = "可信度", IsReverseScored = false, CreateTime = T, TenantId = SqlSugarConst.DefaultTenantId },
        new XyScaleQuestion { Id = 1320200000282, ScaleId = 1320200000280, SortNo = 2, QuestionText = "你有多愿意把这种训练推荐给有类似困扰的同学？", Dimension = "可信度", IsReverseScored = false, CreateTime = T, TenantId = SqlSugarConst.DefaultTenantId },
        new XyScaleQuestion { Id = 1320200000283, ScaleId = 1320200000280, SortNo = 3, QuestionText = "你认为这种训练在逻辑上有多说得通？", Dimension = "可信度", IsReverseScored = false, CreateTime = T, TenantId = SqlSugarConst.DefaultTenantId },
        new XyScaleQuestion { Id = 1320200000284, ScaleId = 1320200000280, SortNo = 4, QuestionText = "你预期训练结束时自己的状态会改善多少？", Dimension = "改善期望", IsReverseScored = false, CreateTime = T, TenantId = SqlSugarConst.DefaultTenantId },
        new XyScaleQuestion { Id = 1320200000285, ScaleId = 1320200000280, SortNo = 5, QuestionText = "你有多大把握这种训练会对你有帮助？", Dimension = "改善期望", IsReverseScored = false, CreateTime = T, TenantId = SqlSugarConst.DefaultTenantId },
        new XyScaleQuestion { Id = 1320200000286, ScaleId = 1320200000280, SortNo = 6, QuestionText = "你此刻感觉这种训练对你有多大帮助？", Dimension = "改善期望", IsReverseScored = false, CreateTime = T, TenantId = SqlSugarConst.DefaultTenantId }
    };
}

/// <summary>CEQ 选项种子（9 级评分：1~9 分，共用于每题）。</summary>
public class XyCeqOptionSeedData : ISqlSugarEntitySeedData<XyScaleOption>
{
    private static readonly System.DateTime T = System.DateTime.Parse("2026-07-07 00:00:00");
    public IEnumerable<XyScaleOption> HasData()
    {
        var list = new List<XyScaleOption>();
        long optionId = 1320200000290;
        for (long questionId = 1320200000281; questionId <= 1320200000286; questionId++)
        {
            for (var score = 1; score <= 9; score++)
            {
                list.Add(new XyScaleOption
                {
                    Id = optionId++,
                    QuestionId = questionId,
                    OptionText = $"{score} 分",
                    Score = score,
                    SortNo = score,
                    CreateTime = T,
                    TenantId = SqlSugarConst.DefaultTenantId
                });
            }
        }
        return list;
    }
}
```

> **落地说明**：CEQ 与 MCQ-C 一样纯量表引擎复用，**不新增表/服务**；`T0_5` 时点由科研端在训练计划第一周末推送，两组同发；导出宽表把 CEQ 维度分作为协变量列输出，供 R/SPSS 侧 ANCOVA/LMM 剔除期望效应。学生端仅提示“已完成”，不反馈可信度/期望分。

> **3.6A.6 交付边界（YAGNI）**：本节仅落 `BLUE.MD 10B.8` 中标注“✅ 落代码”的 A/E/F/G；补丁 B/C/D 复用既有地基（对照组语义/导出宽表/风险分层 + 非诊断化扫描），H/I 属配置与呈现层迭代，J/K/L 为文档与科研产物，**均不在本节铺代码**。任何提前实现均须先回写 `BLUE.MD 10B.8` 评审。

---

## 3.6B 工程化优化：应用服务文件分层重构（对应 `BLUE.MD` 5.4.1 单文件红线）

### 3.6B.1 代码事实与问题定位（第一性原理，从代码事实出发）

**扫描命令与结果（2026-07，PowerShell 7 `Measure-Object -Line`）**：

| 文件 | 行数 | 是否越红线（>1000） |
| --- | --- | --- |
| `ParticipantManagement/Services/ResearchAppService.cs` | **~1456 → partial 拆分（2026-07-09）** | ✅ 门面 ~160 行 + Project/Rct/Data/Export，单文件均低于硬阈值 |
| `Training/Services/ClientAppService.cs` | **已 partial 拆分** | ✅ 门面 + Account/Consent/Device/Session/Scale |
| `SchoolManagement/Services/SchoolAppService.cs` | 906 | ⚠️ 逼近 |
| `Training/Services/TeacherAppService.cs` | 553 | 达标 |
| `Compliance/Services/ComplianceAppService.cs` | 483 | 达标 |
| `ParticipantManagement/Services/ParticipantAppService.cs` | 414 | 达标 |
| `Operation/Services/OperationAppService.cs` | 247 | 达标 |

> **DTO/Entity 现状复核（重要，避免无谓改造）**：`Dtos/` 已是**一文件一类型**（60+ 个独立 DTO 文件，`XyStartSessionInput.cs`/`XyStartSessionOutput.cs`/… 各自独立；`TrainingDtos.cs`=8 行、`ParticipantDtos.cs`=24 行仅作命名空间占位）；`Entities/` 已是**一文件一实体**（`XyParticipant.cs`/`XyTrainingTrial.cs`/…）。**二者均已符合 DRY + SOLID，本轮不改造**，仅在新增时坚持约定。真正违规的只有 `ResearchAppService`（1282）与 `ClientAppService`（1202）两个巨型应用服务。

**根因**：物理拆分只做到"按限界上下文分文件"，未约束"单上下文内应用服务的用例聚集度"。`ClientAppService` 集中了 `账户/今日待办 + 知情同意 + 设备检测 + 训练会话 + 量表测评 + 成长报告` 六类能力；`ResearchAppService` 集中了 `项目/成员 + 分层随机 + 被试数据检索 + 长表导出 + HRV 手工录入` 五类能力。单类职责过载。

### 3.6B.2 重构策略选型（KISS + 低风险优先）

| 方案 | 做法 | 优点 | 风险 | 取舍 |
| --- | --- | --- | --- | --- |
| **A. `partial class` 按能力切文件（推荐）** | 同一个类拆到多个 `*.cs`，DI 字段/构造在主文件声明一次，各 partial 共享 | 类名/路由/端点/DI **完全不变**，无需重新生成 API，评审 diff 清晰，纯机械搬迁 | 低（仅"同类多文件"，编译等价） | **采用** |
| B. 拆成多个协作者 AppService | 按能力拆成 `TrainingSessionAppService` 等独立服务，各自路由 | SRP 更彻底 | 端点分组/路由变化 → 违反"删除/重命名端点须审批"、需重跑 `build-api-ps`、前端 barrel 变更 | 暂缓（超出本轮范围） |
| C. 抽 `internal` 领域/编排协作者 | 把纯计算/多步编排下沉为 `internal` 类，AppService 变薄门面 | 领域纯度高 | 需甄别哪些可下沉，改动面略大 | 与 A 组合使用（仅下沉确定性逻辑） |

**决策**：以 **A 为主 + C 为辅**——`partial class` 机械切分保证零行为变化、零 API 变更；同时把 3.6A 新增的确定性逻辑（`BuildDifficultyRecommendation` 的纯决策部分）继续保持在 `Domain/`（已是 `XyDifficultyRecommender`），AppService 侧只留"查库→调纯函数→写库"。

### 3.6B.3 `ClientAppService` partial 拆分方案（1202 行 → 6 个聚焦文件）

```text
Training/Services/
├── ClientAppService.cs            # 门面：特性/路由/DI 字段/构造/共享私有守卫（GetCurrentParticipant 等），约 160 行
├── ClientAppService.Account.cs    # Me / Today / TodayPlan / GrowthSummary / MyReport
├── ClientAppService.Consent.cs    # CurrentConsent / SignConsent
├── ClientAppService.Device.cs     # DeviceCheckConfig / DeviceCheckResult
├── ClientAppService.Session.cs    # TrainingTask / StartSession / UploadSession / FinishSession + BuildDifficultyRecommendation/LoadStressSeries/ResolveCurrentLevel（3.6A.4）
└── ClientAppService.Scale.cs      # ScaleTodo / ScaleDetail / SubmitScale
```

**门面文件（`ClientAppService.cs`）—— 保留类声明、特性、DI、共享私有守卫，其余方法移出到 partial**：

```csharp
using Admin.NET.Core;
using Furion.DependencyInjection;
using Furion.DynamicApiController;
using Microsoft.AspNetCore.Authorization;
using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 心忆轻训学生端应用服务（门面）。
/// 按业务能力拆分为多个 partial：Account/Consent/Device/Session/Scale。
/// 本文件仅承载：路由与鉴权特性、依赖注入字段与构造、跨能力共享的私有守卫方法。
/// 拆分不改变类名、路由、端点与 DI，行为与拆分前完全等价（BLUE.MD 5.4.1）。
/// </summary>
[ApiDescriptionSettings("心忆轻训学生端", Name = "XyClient", Order = 101)]
[Route("api/xinyi/client")]
[Authorize]
[XyAuthorize(XyRole.Student)]
public partial class ClientAppService : IDynamicApiController, ITransient
{
    private readonly UserManager _userManager;
    private readonly SqlSugarRepository<XyParticipant> _participantRep;
    private readonly SqlSugarRepository<XyConsentTemplate> _consentTemplateRep;
    private readonly SqlSugarRepository<XyTrainingTask> _taskRep;
    private readonly SqlSugarRepository<XyTrainingSession> _sessionRep;
    private readonly SqlSugarRepository<XyTrainingTrial> _trialRep;
    private readonly SqlSugarRepository<XyScale> _scaleRep;
    private readonly SqlSugarRepository<XyScaleResponse> _scaleResponseRep;
    private readonly SqlSugarRepository<XyAuditEvent> _auditRep;
    private readonly SqlSugarRepository<XyPointLedger> _pointLedgerRep;
    private readonly SqlSugarRepository<XyPointRule> _pointRuleRep;
    // …其余仓储字段保持原样（字段名与真实 ClientAppService 一致）…

    /// <summary>初始化学生端服务，由依赖注入自动装配仓储组件。</summary>
    public ClientAppService(
        UserManager userManager,
        SqlSugarRepository<XyParticipant> participantRep,
        SqlSugarRepository<XyConsentTemplate> consentTemplateRep,
        SqlSugarRepository<XyTrainingTask> taskRep,
        SqlSugarRepository<XyTrainingSession> sessionRep,
        SqlSugarRepository<XyTrainingTrial> trialRep,
        SqlSugarRepository<XyScale> scaleRep,
        SqlSugarRepository<XyScaleResponse> scaleResponseRep,
        SqlSugarRepository<XyAuditEvent> auditRep,
        SqlSugarRepository<XyPointLedger> pointLedgerRep,
        SqlSugarRepository<XyPointRule> pointRuleRep)
    {
        _userManager = userManager;
        _participantRep = participantRep;
        _consentTemplateRep = consentTemplateRep;
        _taskRep = taskRep;
        _sessionRep = sessionRep;
        _trialRep = trialRep;
        _scaleRep = scaleRep;
        _scaleResponseRep = scaleResponseRep;
        _auditRep = auditRep;
        _pointLedgerRep = pointLedgerRep;
        _pointRuleRep = pointRuleRep;
    }

    // ---- 跨能力共享的私有守卫（被多个 partial 复用，放门面文件避免重复）----

    /// <summary>获取当前登录学生对应的被试档案，未关联则 Fail Fast。</summary>
    private async Task<XyParticipant> GetCurrentParticipant()
    {
        var userId = _userManager.UserId;
        return await _participantRep.AsQueryable().FirstAsync(u => u.UserId == userId)
            ?? throw Oops.Oh("当前账号未关联被试档案");
    }

    /// <summary>要求被试已签署知情同意（未成年需监护人授权），否则阻断。</summary>
    private async Task<XyParticipant> RequireSignedParticipant()
    {
        var participant = await GetCurrentParticipant();
        // 复用 Domain 纯函数门控（真实签名：XyConsentGating.IsConsentPassed(consent, guardianConsent, isMinor) 返回 bool）
        if (!XyConsentGating.IsConsentPassed(participant.ConsentStatus, participant.GuardianConsentStatus, participant.IsMinor))
            throw Oops.Oh("请先完成知情同意（未成年人需监护人授权）后再进行训练");
        return participant;
    }
}
```

**能力 partial（`ClientAppService.Session.cs`）—— 训练会话 + 3.6A.4 难度推荐编排全部归此**：

```csharp
using Admin.NET.Core;
using Microsoft.AspNetCore.Mvc;
using SqlSugar;
using System.ComponentModel;

namespace Admin.NET.Application;

/// <summary>ClientAppService — 训练会话能力分部：任务配置 / 会话启动（含难度推荐）/ 上传 / 完成。</summary>
public partial class ClientAppService
{
    /// <summary>获取指定训练任务的前端控制参数与难度规则。</summary>
    [HttpGet("training/task/{id:long}"), DisplayName("心忆轻训训练任务配置")]
    public async Task<XyTrainingTaskOutput> TrainingTask(long id)
    {
        await RequireSignedParticipant();
        var task = await _taskRep.GetByIdAsync(id) ?? throw Oops.Oh("训练任务不存在");
        return new XyTrainingTaskOutput { /* …原映射保持不变… */ };
    }

    /// <summary>启动训练 Session，并下发后端难度推荐（3.6A.4）。</summary>
    [HttpPost("training/session/start"), DisplayName("心忆轻训开始训练Session")]
    public async Task<XyStartSessionOutput> StartSession(XyStartSessionInput input)
    {
        var participant = await RequireSignedParticipant();
        var task = await _taskRep.GetByIdAsync(input.TaskId) ?? throw Oops.Oh("训练任务不存在");
        // …原有 Session 落库逻辑保持不变…
        var recommendation = await BuildDifficultyRecommendation(participant, task); // 编排：查库→纯函数
        return new XyStartSessionOutput
        {
            // …原字段…
            DifficultyRecommendationJson = System.Text.Json.JsonSerializer.Serialize(recommendation)
        };
    }

    [HttpPost("training/session/upload"), DisplayName("心忆轻训上传训练Session")]
    [UnitOfWork]
    public async Task UploadSession(XyTrainingSessionUploadInput input) { /* …保持不变（含 HMAC 验签 3.6A.1）… */ }

    [HttpPost("training/session/finish"), DisplayName("心忆轻训完成训练Session")]
    [UnitOfWork]
    public async Task FinishSession(XyIdInput input) { /* …保持不变（星尘结算 3.6A.2）… */ }

    // ---- 3.6A.4 难度推荐编排（Imperative Shell，仅本能力使用，放本 partial）----
    private async Task<XyDifficultyRecommender.Recommendation> BuildDifficultyRecommendation(XyParticipant participant, XyTrainingTask task) { /* 见 3.6A.4 */ }
    private async Task<(double TodayStress, List<double> Recent7Days)> LoadStressSeries(long participantId) { /* 见 3.6A.4 */ }
    private static int ResolveCurrentLevel(XyTrainingTask task) { /* 见 3.6A.4 */ }
    private static int CountTrailingTrue(IReadOnlyList<bool> values) { /* 见 3.6A.4 */ }
}
```

> **关键点**：`partial class` 的字段/构造只在门面文件声明一次，所有 partial 文件同属一个类，可直接访问 `_sessionRep`、`RequireSignedParticipant()` 等成员，**无需传参、无需再注入**。`using` 按各文件实际用到的类型引入即可（重复 `using` 无害）。

### 3.6B.4 `ResearchAppService` partial 拆分方案（1282 行 → 5 个聚焦文件）

```text
ParticipantManagement/Services/
├── ResearchAppService.cs          # 门面：特性/路由/DI/共享数据范围守卫（EnsureResearchProjectAccess 等）✅ 已落地
├── ResearchAppService.Project.cs  # 项目 CRUD / 成员管理 ✅ 已落地 2026-07-09
├── ResearchAppService.Rct.cs      # 分层随机 / 组别分配 / 平衡报告 ✅ 已落地
├── ResearchAppService.Data.cs     # 被试/完整率/锁库/Session/Trial/量表 ✅ 已落地
├── ResearchAppService.Export.cs   # 导出申请 / 分页 / 下载审计 / 受控下载 ✅ 已落地
└── ResearchAppService.Hrv.cs      # HRV 手工录入（G2 未接线时暂不建空文件，YAGNI）
```

> **2026-07-09 落地**：`partial class` 机械搬迁，类名/`api/xinyi/research/**` 路由/DI **零变化**；`dotnet build -f net10.0` 0 error。门面保留 `GetAuthorizedProjectIds` / `EnsureResearchProjectAccess` / `EnsureProjectWritable` / `CanViewRawResearchData` / `WriteAudit`（显式可读，不藏扩展方法）。HRV 端点待 G2 接线时再增 `ResearchAppService.Hrv.cs`。

### 3.6B.5 迁移步骤与验证清单（机械搬迁，零行为变化）

1. 在类声明加 `partial` 关键字（门面文件），新建各能力 partial 文件，`namespace` 与命名空间保持一致。
2. 将对应方法**整体剪切**到目标 partial（含 `[HttpXxx]`/`[DisplayName]`/`[UnitOfWork]` 特性与 XML 注释），不改任何方法体。
3. 私有 helper 按"被谁使用"归位：跨能力共享 → 门面；单能力专用 → 该能力 partial。
4. **构建验证**：`dotnet build Admin.NET\Admin.NET.Application\Admin.NET.Application.csproj -f net10.0`，确认 0 error。
5. **路由不变验证**：拆分前后 Swagger 端点数一致（`ClientAppService` 端点数不变，路由 `api/xinyi/client/**` 不变）；**无需** `build-api-ps`（签名未变）。
6. **回归**：跑 3.6A.5 单测 + 权限/锁库集成守卫，确认绿。

> **风险**：`partial class` 拆分是编译等价变换，最大风险仅为"漏搬 `using` 或私有字段引用错文件"，构建即可暴露，Fail Fast。**不涉及**数据库、端点、权限模型变更，属"Always"安全区（`AGENTS.md` Boundaries）。

---

## 3.7 数据库迁移与种子数据脚本

### 3.7.1 DDL 增量变更（建议）

> 现有 40 表已就绪，仅建议补少量科研长表导出相关索引。SqlSugar `CodeFirst` 会按实体 `[SugarIndex]` 自动建索引；若走纯 SQL，可执行：

```sql
-- 科研 Trial 长表导出加速（按被试 + 时间），IF NOT EXISTS 保证可重复执行
CREATE INDEX IF NOT EXISTS idx_xy_trial_participant_id ON xy_training_trial (participant_id, id);
-- 量表响应按被试 + 时点查询加速
CREATE INDEX IF NOT EXISTS idx_xy_scale_response_pt ON xy_scale_response (participant_id, time_point);
-- 审计事件按项目 + 时间检索
CREATE INDEX IF NOT EXISTS idx_xy_audit_project_time ON xy_audit_event (project_id, event_time);
```

**回滚方案**：`DROP INDEX IF EXISTS idx_xy_trial_participant_id;` 等；索引变更不影响数据，风险低。

### 3.7.2 试点种子数据（P0-3，C# 幂等 SeedData）

> 复用 Admin.NET `ISqlSugarEntitySeedData<T>` 机制（与现有 `XySysRoleSeedData` 一致），**固定 Id 保证可重复执行不重复插入**。新增 `XinYi/SeedData/XyPilotSeedData.cs`：

```csharp
using Admin.NET.Core;
using SqlSugar;

namespace Admin.NET.Application;

/// <summary>心忆轻训试点学校种子（幂等：固定 Id）。</summary>
public class XyPilotSchoolSeedData : ISqlSugarEntitySeedData<XySchool>
{
    private static readonly DateTime T = DateTime.Parse("2026-06-24 00:00:00");
    public IEnumerable<XySchool> HasData() => new[]
    {
        // 固定 Id：重复执行时按主键 Upsert，不产生重复行
        new XySchool { Id = 1320200000001, Name = "心忆示范中学", Code = "XY-DEMO-001",
            ContactName = "示范联系人", ContactPhone = "0531-00000000", Remark = "试点演示学校",
            CreateTime = T, TenantId = SqlSugarConst.DefaultTenantId },
    };
}

/// <summary>心忆轻训试点班级种子。</summary>
public class XyPilotClassSeedData : ISqlSugarEntitySeedData<XyClass>
{
    private static readonly DateTime T = DateTime.Parse("2026-06-24 00:00:00");
    public IEnumerable<XyClass> HasData() => new[]
    {
        new XyClass { Id = 1320200000101, SchoolId = 1320200000001, Name = "示范一班",
            CreateTime = T, TenantId = SqlSugarConst.DefaultTenantId },
    };
}

/// <summary>心忆轻训试点项目 + 量表 + 任务 + 风险规则种子（同模式，固定 Id）。</summary>
public class XyPilotProjectSeedData : ISqlSugarEntitySeedData<XyProject>
{
    private static readonly DateTime T = DateTime.Parse("2026-06-24 00:00:00");
    public IEnumerable<XyProject> HasData() => new[]
    {
        new XyProject { Id = 1320200000201, ProjectName = "心忆轻训试点研究", ProjectCode = "XY-RCT-2026",
            SampleTarget = 60, Status = XyReviewStatusEnum.Processing,
            StartDate = T, CreateTime = T, TenantId = SqlSugarConst.DefaultTenantId },
    };
}
```

> 同理追加 `XyTrainingTask`（N-back/Stroop 各一条，带 `ParamsJson`）、`XyScale`（SAI-C 一条 + 题目/选项）、`XyRiskRule`（`{"minScore":15}` 触发黄色）、`XyRctGroup`（训练组/对照组各一）、`XyConsentTemplate`（v1.0）等种子类。学生账号**不建议种子化**（应走管理端 `account/create` 真实流程，触发 `SysUser` + `XyParticipant` 联动与密码生成）。

**幂等性保障**：
1. 所有种子使用**固定 Id**（`1320200000xxx` 段，避开系统种子与角色种子 `1320101xxx` 段）。
2. Admin.NET 启动时按主键合并（不重复插入）。
3. 学生账号、训练 Session、Trial 等**业务数据不入种子**，避免污染统计。

### 3.7.3 端到端试点数据准备顺序

```mermaid
flowchart LR
    S1[1.学校/班级种子] --> S2[2.项目/RCT组种子]
    S2 --> S3[3.量表/题目/选项种子]
    S3 --> S4[4.训练任务/计划/刺激种子]
    S4 --> S5[5.知情同意模板/风险规则种子]
    S5 --> S6[6.管理端真实创建学生账号]
    S6 --> S7[7.学生登录走完整闭环]
```

---

## 3.8 验证计划

### 3.8.1 后端构建（强制 SDK `10.0.303`，明确 `-f net10.0`）

```powershell
cd C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Admin.NET
& 'C:\Program Files\dotnet\dotnet.exe' --version
& 'C:\Program Files\dotnet\dotnet.exe' build .\Admin.NET.sln -f net10.0
# 纯逻辑单测（函数式核心）
& 'C:\Program Files\dotnet\dotnet.exe' test .\Admin.NET.Test\Admin.NET.Test.csproj -f net10.0
```

验收要求：`--version` 必须输出根目录 `global.json` 锁定的 `10.0.303`。如果输出不是 `10.0.303`，必须停止并报告 SDK 版本不一致，不得用 SDK `10.0.302`、`8.0.423`、`6.0.428` 或其他版本替代。

### 3.8.2 前端构建

```powershell
cd C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Web
C:\D\WORK\environment\nvm\nvm\v24.14.1\pnpm.cmd install
C:\D\WORK\environment\nvm\nvm\v24.14.1\pnpm.cmd run build
# 只读检查（不要用写入型 lint-fix/format 替代）
C:\D\WORK\environment\nvm\nvm\v24.14.1\pnpm.cmd exec eslint src/views/xinyi-admin
C:\D\WORK\environment\nvm\nvm\v24.14.1\pnpm.cmd exec prettier --check src/views/xinyi-admin
```

### 3.8.3 核心流程人工测试用例（学生端全闭环）

| 步骤 | 操作 | 预期 |
| --: | --- | --- |
| 1 | 管理端创建学生账号（关联校/班/项目） | 返回账号 + 被试编号 + 初始密码 |
| 2 | 学生登录 | 进入学生端，无注册/绑定入口 |
| 3 | 今日任务 | `gatingStep=consent`，仅显示知情同意 |
| 4 | 签署知情同意 | 未成年人 → `gatingStep=guardian`（需家长授权）；成年 → `device_check` |
| 5 | 管理端录入家长授权 | 学生端 `gatingStep` 推进到 `device_check` |
| 6 | 设备检测提交 | `gatingStep=baseline` |
| 7 | 完成 T0 基线测评（逐题作答） | `gatingStep=training`，被试 → `Training` |
| 8 | 完成 N-back 训练并上传 Session/Trial | 返回非诊断化反馈，星尘增长 |
| 9 | 查看成长/个人报告 | 展示训练趋势，无诊断化措辞 |
| 10 | 提交数据导出/删除/退出申请 | 合规端可见待审批 |

### 3.8.4 权限隔离测试用例

| 角色 | 用例 | 预期 |
| --- | --- | --- |
| `xinyi_student` | 访问教师端/科研端接口 | 403 拒绝；菜单不可见 |
| `xinyi_student` | 查询他人被试数据 | 仅能取本人（`DataScope=Self`） |
| `xinyi_teacher` | 查询非授权班级 | 仅授权学校/班级（`Define`） |
| `xinyi_data_analyst` | 拉取 Trial/被试 | 默认脱敏（`IsMasked=true`，无刺激载荷/按键） |
| `xinyi_demo_viewer` | 访问真实数据 | 仅脱敏演示数据（P1-6 需补后端强约束） |
| 任意 | 锁库后上传 Session | Fail Fast 拒绝（P1-2） |
| 任意 | 未审批直接导出下载 | 拒绝；下载须落 `xy_export_download_log` |

### 3.8.5 函数式核心单元测试（示例，可直接加入 `Admin.NET.Test`）

```csharp
using Admin.NET.Application;
using Xunit;

public class XyDomainTests
{
    [Theory]
    [InlineData(50.0, false, false, false, false, false, true)]   // 正常 → 有效
    [InlineData(50.0, true, false, false, false, false, false)]   // 超时 → 无效
    [InlineData(80.0, false, false, true, false, false, false)]   // 切屏 → 无效
    [InlineData(30.0, false, false, false, false, false, false)]  // RT<100ms → 无效（疑似作弊）
    public void TrialValidity_Evaluate(double rt, bool to, bool fl, bool vh, bool fe, bool lf, bool expected)
    {
        var (isValid, _) = XyTrialValidity.Evaluate(rt, to, fl, vh, fe, lf);
        Assert.Equal(expected, isValid);
    }

    [Fact]
    public void Gating_MinorWithoutGuardian_ReturnsGuardian()
    {
        var step = XyConsentGating.ResolveGatingStep(
            XyParticipantStatusEnum.PendingBaseline, XyConsentStatusEnum.Signed,
            XyConsentStatusEnum.GuardianPending, isMinor: true,
            XyRiskLevelEnum.Green, deviceChecked: true, hasT0ScaleTodo: true, todayTrainingFinished: false);
        Assert.Equal("guardian", step);
    }

    [Fact]
    public void DataLockGuard_Locked_ForbidsWrite()
        => Assert.True(XyDataLockGuard.IsWriteForbidden(hasActiveLock: true));

    [Fact]
    public void DeterministicSeed_SameInput_SameSeed()
        => Assert.Equal(XyHash.DeterministicSeed("seed-1"), XyHash.DeterministicSeed("seed-1"));
}
```

### 3.8.6 非诊断化文案静态检查

```powershell
# 扫描禁用诊断词（应为 0 命中）
cd C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Web\src\views
Select-String -Path .\xinyi-*\* -Pattern '焦虑症','心理疾病','诊断','治愈','必须治疗' -Recurse
```

### 3.8.7 环境配置与部署状态

#### 配置文件位置

后端入口 `Admin.NET/Admin.NET.Web.Entry/appsettings.json` 与 `appsettings.Development.json` 仅声明：

```json
{
  "ConfigurationScanDirectories": [ "Configuration", "" ]
}
```

真实运行配置由 Furion 扫描 `Configuration/` 目录合并；当前开发入口为
`Admin.NET-v2/Admin.NET/Admin.NET.Web.Entry/Configuration/`。连接串、缓存口令、
对象存储密钥等仅允许通过受控配置或密钥管理系统交付，计划文档不得保存真实凭据。

#### 配置与环境验收边界

| 目标 | 当前事实 | 正式验收要求 |
| --- | --- | --- |
| PostgreSQL / Redis | 仓库存在测试环境配置；本轮未建立连接 | 使用脱敏探针验证连通、权限、迁移版本与真实读写，不在日志/文档输出连接串 |
| Kafka / MinIO | 有配置痕迹；本轮未验证运行态 | 分别验证生产者/消费者、私有桶、过期清理与鉴权下载 |
| 前端 API | 由环境配置注入 | HTTPS 同源/可信跨域，Web Crypto 可用，禁止将密钥打包进前端 |
| Docker | 历史配置与当前目标框架不一致 | 按仓库契约继续忽略；未经单独批准不得作为本轮发布证据或擅自修复 |

> **当前环境状态（2026-08-19）**：SDK 基线经用户授权调整为 `10.0.303`，根目录与后端子目录 `global.json`、CI 和执行契约同步收口；
> 本地后端构建、XinYi/数据库安全测试及前端静态与生产构建门禁已重新执行并通过。后端启动、数据库/Redis/Kafka/MinIO 连通与真实业务写入不在本轮授权范围。
> 更早文档中的“服务器已提供/后端可正常启动”属于历史描述，不能视为当前确认。

---

## 3.9 风险与依赖

| 风险 | 现状 | 影响 | 处置建议 |
| --- | --- | --- | --- |
| SDK 基线切换 | ✅ `10.0.303` 已在根目录、后端子目录与 CI 同步并重验 | 任一入口残留旧版本都会造成不可复现 | CI 同时校验两处精确版本；任何变更触发专项工作流 |
| ~~前端缺 lock 文件~~ | ✅ `Web/pnpm-lock.yaml` 已存在，`pnpm install --frozen-lockfile` 通过 | 依赖可复现 | CI 固定 pnpm `11.5.0` 并继续使用 frozen lock |
| **Docker 历史不一致** | compose 挂 `net9.0`、Dockerfile aspnet 6.0、端口 5050/5005 混用 | 容器部署可能失败 | 仅记录，忽略Docker，**不擅自改 Docker**，部署前复核 |
| **后端依赖告警** | `Admin.NET.Core` 直接依赖 `SSH.NET 2025.1.0`，NuGet 审计报告 High 漏洞并传递至 Web/测试/插件 | 正式发布安全门未通过 | 在依赖变更审批后升级/替换并重新运行全解决方案漏洞审计、构建与回归；未关闭前保持 No-Go |
| **前端生产依赖漏洞** | npm 官方审计 49 项：2 critical / 21 high / 22 moderate / 4 low；critical 均经 `vue-plugin-hiprint → jspdf` 传递 | 本地生产构建可完成，但供应链安全门未通过 | 依赖变更审批后优先消除 critical/high，复跑官方 audit、生产构建、打印链路与 CSP 回归；未关闭前保持 No-Go |
| **前端构建告警** | MQTT ESM 导入已于 2026-07-28 修复；仍有第三方 `hiprint`/`vform3` direct eval 与大 chunk | CSP/首屏性能仍需治理 | 不擅自升级依赖；先做 CSP 影响评估与真实首屏性能基线 |
| ~~锁库写保护未落地~~ | ✅ 已落地：写入端调用 `XyDataLockGuard` 并落审计 | — | 仅需补回归测试 |
| ~~导出仅状态占位~~ | ✅ 已落地：`XyExportJobWorker` 生成 CSV 并写回 `FileUrl` | — | 可迭代接私有 OSS |
| ~~演示账号未强约束~~ | ✅ 已落地：Demo 不进入 `CanViewRawResearchData`，默认脱敏 | — | 仅需补回归测试 |
| **自动化回归仍未覆盖运行态** | 已有 XinYi Domain/Contract tests 与专项 CI 骨架；本轮因 SDK 门禁未运行后端测试 | 数据库事务、并发重放、Live 401/403 与浏览器角色矩阵仍无本轮证据 | 精确 SDK 下先跑现有测试，再补数据库集成与 Playwright E2E |

---

## 3.11 附录

### 3.11.1 代码文件清单

**已存在（核心，无需重建）**：

| 层 | 文件（重构后真实路径） | 说明 |
| --- | --- | --- |
| 实体 | `XinYi/Contexts/*/Entities/*.cs` + `XinYi/Shared/Entities/*.cs` | 41 个活动实体（按上下文） |
| 枚举 | `XinYi/Shared/Enums.cs` | 20 个枚举 / 96 个数值对 |
| DTO | `XinYi/Contexts/*/Dtos/*.cs` + `XinYi/Shared/SharedDtos.cs` | Input/Output 全集 |
| 服务 | `XinYi/Contexts/*/Services/*.cs`（7 AppService）+ `XinYi/Shared/XyAccessGuard.cs` + `DataMasker.cs` | 144 个 HTTP 方法特性 + Guard + Masker；唯一路由以 OpenAPI 为准 |
| 领域 | `XinYi/Domain/*.cs` | 23 个活动 C# 文件；函数式核心 |
| 任务 | `XinYi/Job/XyExportJobWorker.cs` | 导出 CSV 生成 |
| 种子 | `XinYi/SeedData/SysMenuSeedData.cs`、`XySysRoleSeedData.cs`、`XySysRoleMenuSeedData.cs`、`XyPilotSeedData.cs` | 菜单/角色/权限/试点 |
| 冻结 | `XinYi/{Entity,Dto,Enum,Service}/*.legacy.cs` | `#if false` 原始快照 |
| 前端 | `Web/src/api/xinyi/{index.ts,modules/*.ts}`、`Web/src/views/xinyi-*/**`、`Web/src/stores/xinyi*.ts`、`Web/src/training-engine/**` | 58 个 Vue 页面 / 7 个 store / 42 个训练引擎文件；模块化 API |
| DDL | `docs/xinyi/sql/xinyi_postgresql_schema.sql` + 四份字典/映射/迁移 md | 数据库 |

**落地状态（原"待新增"清单）**：

| 优先级 | 文件 | 内容 | 状态 |
| --- | --- | --- | --- |
| P0 | `Web/src/views/xinyi-admin/{school,grade-class,task,scale}/index.vue` | 改写为完整 CRUD | ✅ 已完成 |
| P0 | `XinYi/SeedData/XyPilotSeedData.cs` | 试点种子 | ✅ 已完成 |
| P1 | `XinYi/Domain/XyDomain.cs`（`XyDataLockGuard`/`XyStratify`/`XyRiskRuleEngine`） | 锁库守卫/分层随机/风险规则纯函数 | ✅ 已完成 |
| P1 | `XinYi/Job/XyExportJobWorker.cs` | 导出 CSV 生成任务 | ✅ 已完成 |
| P1 | `Web/src/layouts/TrainingLayout.vue` | 沉浸式布局 | ✅ 已完成 |
| P1 | `Admin.NET.Test/XinYi/Domain/XyDomainTests.cs` | 函数式核心单测 | ✅ 已存在；当前 XinYi 过滤测试总计 506 passed / 3 Live skipped |

**当前后续重点**：先消除 NuGet/npm High/Critical 供应链阻断；随后在受控环境补齐 3 个 Live HTTP、端到端权限/锁库、真实数据库/Redis、浏览器训练、并发重放与恢复证据。既有函数式核心测试不得被旧“待做”表述覆盖。

### 3.11.2 API HTTP 方法特性汇总（144 个，2026-08-19 静态扫描）

> 数字按活动 AppService 文件中的 `[HttpGet]/[HttpPost]/...` 特性计数；别名、重复模板与最终唯一 OpenAPI operation 必须由 API 生成/键检查另行验证，不能仅凭该表宣称 144 条唯一外部路由。

| 组 | 路由前缀 | HTTP 特性数 | AppService | 代表端点 |
| --- | --- | ---: | --- | --- |
| 管理端 | `/api/xinyi/admin` | 60 | School + Participant | `school/page`、`account/import`、`account/reset-password`、`task`、`scale`、`audit/page` |
| 学生端 | `/api/xinyi/client` | 23 | Client | `today`、`consent/sign`、`device/check-result`、`training/session/upload`、`scale/submit`、`report/my` |
| 教师端 | `/api/xinyi/teacher` | 13 | Teacher | `dashboard`、`class/{id}/risk-list`、`risk/handle`、`referral/create`、`recheck-reminders` |
| 科研端 | `/api/xinyi/research` | 30 | Research | `project`、`participant/status`、`rct/randomize`、`rct/lock`、`data-integrity`、`data-lock`、`export/apply` |
| 运营端 | `/api/xinyi/operation` | 6 | Operation | `dashboard`、`retention`、`badge`、`ranking`、`growth` |
| 合规端 | `/api/xinyi/compliance` | 12 | Compliance | `data-request/approve`、`export/approve`、`download-log`、`audit/page`、`data-lock/page` |

### 3.11.3 数据库关系图（ERD 摘要）

```mermaid
erDiagram
    SYS_USER ||--|| XY_PARTICIPANT : "user_id 逻辑关联"
    XY_SCHOOL ||--o{ XY_GRADE : has
    XY_SCHOOL ||--o{ XY_CLASS : has
    XY_CLASS ||--o{ XY_PARTICIPANT : contains
    XY_PROJECT ||--o{ XY_PARTICIPANT : enrolls
    XY_PROJECT ||--o{ XY_PROJECT_MEMBER : staffed_by
    XY_PROJECT ||--o{ XY_RCT_GROUP : defines
    XY_PROJECT ||--o{ XY_DATA_LOCK : locks
    XY_RCT_GROUP ||--o{ XY_RANDOMIZATION_RECORD : assigned
    XY_PARTICIPANT ||--o{ XY_CONSENT_RECORD : signs
    XY_PARTICIPANT ||--o{ XY_GUARDIAN_CONSENT : guarded_by
    XY_PARTICIPANT ||--o{ XY_SCALE_RESPONSE : completes
    XY_SCALE_RESPONSE ||--o{ XY_SCALE_ANSWER : details
    XY_SCALE ||--o{ XY_SCALE_QUESTION : has
    XY_SCALE_QUESTION ||--o{ XY_SCALE_OPTION : has
    XY_PARTICIPANT ||--o{ XY_TRAINING_SESSION : performs
    XY_TRAINING_SESSION ||--o{ XY_TRAINING_TRIAL : contains
    XY_TRAINING_SESSION ||--o{ XY_TRAINING_QUALITY_EVENT : telemetry
    XY_TRAINING_TASK ||--o{ XY_STIMULUS_MATERIAL : uses
    XY_PARTICIPANT ||--o{ XY_RISK_ALERT : triggers
    XY_RISK_ALERT ||--o{ XY_FOLLOWUP_RECORD : handled_by
    XY_RISK_ALERT ||--o{ XY_REFERRAL_RECORD : referred_by
    XY_PARTICIPANT ||--o{ XY_DATA_REQUEST : requests
    XY_PROJECT ||--o{ XY_EXPORT_JOB : exports
    XY_EXPORT_JOB ||--o{ XY_EXPORT_DOWNLOAD_LOG : downloaded
```

---

## 3.12 保留项与后续演进

以下问题/改进项源于历次审阅。多数仍属于架构治理、体验优化或运行验收，不应无授权扩张范围；但 **#8 供应链漏洞已由 2026-08-19 官方审计升级为正式发布 G0 硬阻断**，不得继续按“低风险保留项”处理。状态以文首 v2.17 与 `docs/CURRENT-STATUS.md` 为准。



| # | 保留项 | 类型 | 不强行修复理由 | 建议后续处理时机 | 风险等级 |
|---|---|---|---|---|---|
| 1 | `SchoolAppService` 大拆分 | 架构治理 | **ResearchAppService / ClientAppService 已用 partial 解除单文件红线（2026-07-09）**；SchoolAppService(~906) 仍可用同法拆分，不改路由前缀 | 试点稳定后 partial 切 SchoolAppService | 低 |
| 2 | `ScaleAssessment` / `RiskManagement` 单独 AppService | 架构治理 | 当前量表提交与学生状态流转、风险处理与教师班级访问强耦合；独立需新增路由、前端模块、权限码，并引入跨上下文事务 | 出现独立量表分析引擎或风控规则引擎需求时（如支持第三方量表接入） | 低 |
| 3 | 训练引擎对象池 Zero Allocation | ◐ 性能优化（v2.6 部分解除） | **键任务**（nback/stroop/dot-probe）已接 `TrialPool` + 批量 `setTrials`；**单试次** digit/spatial 用会话级质控+setTrials（无需池）。长帧 rAF/监听 dispose/上传 `__uploadDone` 已齐 | 真人音频素材 + 可选刺激 DOM 直写再测抖动 | 低 |
| 4 | 账号页面 ID 选择器 | ✅ 已落地 2026-07-10 | 单建、候选关联、批量行与被试查询均改为 form-init 返回的项目/学校/班级真实选择器；学校变化联动过滤班级 | 后续仅观察超大组织选项的分页需求 | 低 |
| 5 | `XyAccessGuard.StudentRoleId` 硬编码 | ✅ 已落地 2026-07-24 | 开户路径 Code 动态解析；常量已 `[Obsolete]` 禁止新代码使用；`.legacy.cs` 仍可查阅 | 无（除非删种子 Id 兼容） | 低 |
| 6 | 数字倒背真人音频素材 | ◐ 资产已入库 / 浏览器待验 | `public/xinyi/audio/digits/0.wav`~`9.wav` 与回退链已存在；当前仅确认文件事实，未在目标浏览器逐个验证解码、音量、授权和缓存行为 | 在受控浏览器 E2E 中验证 10 个文件及 TTS/visual 降级，并留存素材授权 | 中（验收前） |
| 7 | Docker 历史配置不一致 | 明确排除 | Docker 目标框架、镜像和端口与当前工程不一致；仓库执行契约要求忽略，不能作为验收路径 | 不修复、不运行现有 Docker；正式部署方案另立受控任务并经授权选择部署制品 | 不纳入当前验收 |
| 8 | 依赖升级治理（NuGet/npm 漏洞） | ❌ G0 发布硬阻断 | 2026-08-19：NuGet `SSH.NET 2025.1.0` High；npm production 49 项（2 Critical / 21 High / 22 Moderate / 4 Low），两类严格门均失败 | 取得依赖变更授权后升级/替换/移除，High/Critical=0，并复跑全量门禁 | **阻断** |
| 9 | **ControlReading（taskType=6）全栈** | ✅ 已落地 2026-07-09 | 前端页 + task 模块 + 菜单/角色菜单 + 任务/对照文种子 + Start 注入内容 + Finish 允许 0 Trial | 运行库需补种菜单/任务/对照文 | 低 |
| 10 | **Weekly/Feedback 周计划时点调度** | ✅ 已落地 2026-07-24 | `XyScaleScheduler` + `ParseFromJson(TimePointConfigJson)` 已接线 `ScaleTodo`/`SubmitScale`；周测可重复、阶段时点按训练周；项目 JSON 可覆盖默认矩阵 | 运营观察项目级 JSON 配置与手测周测节奏 | 低 |
| 11 | **导出合规链剩余项** | ◐ 大部分落地 | 私有目录+鉴权下载+加密写盘+清理 Worker+`#` 水印（含 ProjectId/LockVersion/SHA256）已落地；CSV 再加密层可选 | 对外导出前人工验收水印行 | 低 |
| 12 | **训练 Session 生命周期与 RCT 可信** | ✅ 静态/单测闭环 / ◐待运行验收 | 2026-07-28 补齐状态机、并发幂等闸门、严格 HMAC 与独立审计；2026-07-29 修复 Int64 主键在浏览器链路的精度截断 | 受控测试库执行丢响应重放、并发 Upload/Finish、令牌失效、锁库与审计场景；评审完整 Trial 签名协议 | 中（验收前） |
| 13 | **批量开户导入元数据** | ◐ 部分解除 | 每行开户已进入独立事务并复用统一层级/角色校验，候选账号另有显式关联入口；批次元数据仍取 First 行，跨项目批次语义尚未重构 | 若生产允许单批跨项目导入，再明确拆批或批次主从模型 | 低 |
| 14 | **个人数据导出工单流** | ✅ 已落地（代码事实） | 学生提交 → 合规审批 → `PersonalData:{participantId}` ExportJob → Worker 生成；C 端表单已 Fail Fast 校验 | 运行库手测审批→下载链 | 低 |
| 15 | **域函数未全面接线** | ◐ 部分解除 | `XyDifficultyRecommender`/`XyNBackAdaptive`/`XyEmotionSafetyValve`/`XyAffectiveDynamics`/`XyTrialIntegrity` 已接线；`XyFeedbackGenerator` 元认知话术待产品化 | 反馈文案产品化时 | 低 |
| 16 | **菜单 Permission 与 API 守卫双轨** | 权限治理 | `SysMenuSeedData` 的 `Permission` 与 Furion 动态 API **无编译期绑定**；`v-auth` 仅 UI 显隐（报告附录 C/G） | V0.5 权限治理专项；宜做守卫/菜单对照表或 codegen | 中 |
| 17 | **C 端显式 `RequireStudentAccess`** | ✅ 已落地 | 类级 `[XyAuthorize(Student)]` + `ClientGateService.RequireStudentAccess`/`RequireSignedParticipant` 业务入口全覆盖 | 渗透测试抽检 | 低 |
| 18 | **C 端报告页排行榜权限边界** | ✅ 已落地 | `GET /api/xinyi/client/ranking` + 前端 `clientApi.ranking`；同班/同项目匿名榜 | 手测学生报告页 | 低 |
| 19 | **心忆专项 CI / E2E** | ◐ CI 已跟踪 / E2E 未闭环 | `.github/workflows/xinyi-ci.yml` 已受 Git 跟踪，本地证明非安全门可通过且供应链门会拒绝；尚无目标托管分支 CI 运行、Live API 或浏览器角色矩阵证据 | 在依赖治理后运行托管 CI，再补 401/403、重复/并发提交、事务回滚与全角色浏览器冒烟 | 中 |
| 20 | **全局前端错误边界** | ◐ 账号域解除 | 账号关联页面使用强类型 API、`el-form.validate` 与全局 Axios 拦截器，不再重复吞错；其他 `xinyi-*` 页面仍需逐域收敛 | 按页面族继续迁移，不做一次性全仓重写 | 低 |
| 21 | **导出 Worker 可观测性（M7）** | ✅ 已落地 2026-07-24 | ExportJobWorker + CleanupWorker 均有 ILogger + 脱敏 Detail/MessageHash；清理后清空 FileUrl | 运维观察失败审计 | 低 |
| 22 | **已有库种子补全** | ◐ 手册已安全化 / 数据操作未授权 | 补种、SQL 验收与手测清单已落 `docs/xinyi/ops/*`；仓库配置保持空连接串和初始化全关，当前未连接或写入目标库 | 取得独立数据库授权、备份与一次性安全配置后按手册执行并立即撤销权限 | 中（执行前） |

### 3.12.3 产品确认门（决定是否从保留项升级为 Sprint）

| 若 pilot 包含… | 应优先解除的保留项 |
|---|---|
| RCT **主动对照组** | #9 ControlReading |
| **每周监测 / 体验反馈** 按时点验收 | #10 ✅ 代码已接；运行库配置 TimePointConfigJson 后手测 |
| 对外 **科研数据导出** 合规验收 | #11 导出加密/清理/水印 |
| **批量开户 + 数据可携权** | #13 部分；#14 ✅ 代码已接，手测审批链 |
| 正式 **生产部署** | #7 Docker、#8 依赖升级、#22 种子补全 |

### 3.12.4 v2.1 增量：保留项解除/接线状态（本轮 3.6A / 3.6B 覆盖）

> 本轮按 `BLUE.MD` v2.1 提供了 3.6A（V1.1 重难点完整可运行代码）与 3.6B（应用服务文件分层重构），对以下保留项给出**可执行方案**（代码已就位于计划，落地后即可从保留项摘除）：

| 原保留项 | 本轮处置 | 落地锚点 |
|---|---|---|
| #1 `SchoolAppService` 大拆分 | **改用 `partial class` 按能力切文件**（零路由/端点/DI 变化，替代原"新增路由前缀"高风险方案）；`SchoolAppService` 906 行建议同法拆分 | 3.6B.2 方案 A、`BLUE.MD` 5.4.1 |
| #3 训练引擎对象池 Zero Allocation | **v2.6 已接线键任务**；digit/spatial/control-reading 稳定性同构加固 | 3.6A.1.4 + 训练页 |
| #6 数字倒背真人音频 | Web Audio `AudioBuffer` 精确播放通道已就位，可无缝切换真人素材（保留 TTS 回退） | 3.6A.1.2 |
| #12 训练 Session 生命周期 / 自适应未接入 | **自适应难度已由后端 `session/start` 下发**；孤儿补偿、严格验签、Upload/Finish 原子状态闸门与幂等副作用已落代码，待真实数据库并发验收 | 3.6A.4 + 历史 v2.12；当前门见 v2.17 |
| #15 域函数未全面接线 | `XyAdaptiveEngine` + 情绪安全阀已接线至 `ClientAppService.Session`；`XyFeedbackGenerator` 待反馈产品化 | 3.6A.4 |
| #19 心忆专项 CI / E2E | 新增 `XyHrvMetricsTests`/`XyTrialIntegrityTests`/`XyDifficultyRecommenderTests` 无人值守单测 + 权限/锁库集成守卫骨架 + `--filter` 运行命令 | 3.6A.5 |
| （新增）HRV 接入 | **WEB 手工填入优先**（`XyHrvMetrics` 纯函数 + `xy_hrv_record` + `ResearchAppService.Hrv` + Vue 录入页）；设备直连 P3 延后 | 3.6A.3、`BLUE.MD` 10A |
| （新增）单文件体量红线 | **ClientAppService partial 已落地；ResearchAppService partial 已落地（2026-07-09）** | 3.6B、`BLUE.MD` 5.4.1 |

### 3.12.5 学术深化路线（对应 `BLUE.MD` 10B，YAGNI 分期）

> 源自 `docs/profession-2.md` / `docs/profession-3.md`，作为**规范级演进方向**登记为保留项，按试点与科研需求分期解除，避免过早引入复杂度：

| 优先级 | 学术补丁 | 触发条件 | 本项目落点（不改现有 pilot 边界） | 状态 |
|---|---|---|---|---|
| **P0** | 非诊断化分级关怀 + 心理测量学口径（信度/效度/变化可信度）落到量表报告 | 科研数据对外/论文口径验收 | `XyPsychometrics`：α / RCI / MCID；科研 DTO + 导出宽表标注（不进学生端） | ✅ 2026-07-10 |
| **P0** | 报告学规范（CONSORT-EHEALTH / TIDieR）字段补齐 | RCT 结果对外披露 | `XyInterventionReportMeta` 配置驱动 + 导出水印元数据行（不改表结构主体） | ✅ 2026-07-10 |
| **P1** | S-REF/MCT、注意偏向（ABM）范式的可选任务化 | 产品确认引入元认知/注意偏向训练 | MCQ-C 种子 + DotProbe `taskType=7` 已落地；元认知话术产品化仍可迭代 | ✅ 代码骨架 / 话术 P2 |
| **P1** | EMA/JITAI 即时评估与适应性干预 | 需要日内多次微评估驱动难度 | AR(1) `XyAffectiveDynamics` 已并联；日内多次 EMA 扩展仍由产品门触发 | ◐ 核心已接 / 扩展 YAGNI |
| **P2** | WMT 远迁移效应审慎口径 + sham 对照 | 需要严格效应量论证 | 报告文案与实验设计规范约束（规范层，不新增代码） | 📋 规范 |
| **P2** | 计算精神病学指标（漂移扩散等）探索 | 具备足够 trial 级数据后 | 独立离线分析，不进入在线 pilot 路径 | 📋 规范 |

> **YAGNI 边界（更新 2026-07-10）**：原「均不强制落地」的 **P0 两项已落代码**（纯函数 + 科研/导出接线，不扩学生端）。其余 P1 扩展与 P2 仍由"产品确认门 + 科研需求"触发。


----

> 本文档为 `BLUE.MD` v2.6 与 `docs/plan/00~18` v1.2 的技术计划输出物（SDD：规范 → 计划 → 任务 → 实现）。全程严格遵循“HRV 手工优先、非诊断化文案、权限隔离、审计留痕、锁库写保护、种子幂等、不擅自升级依赖/改系统表/改端点”等约束；一切代码变更须经根目录 `global.json` 锁定的精确 SDK `10.0.303` 执行 `dotnet build -f net10.0` 与 3.6A.5 回归验证，无证据不声称成功。当前发布状态只认 [`docs/CURRENT-STATUS.md`](docs/CURRENT-STATUS.md)。




> **v2.11 正式运营工程收口（2026-07-24）**：以代码事实对账 §3.12 保留项与训练闭环——**业务强制路径再解耦 6 项**：
> 1. **#10 周/阶段时点调度**：`XyScaleScheduleConfig.ParseFromJson` + `ClientScaleService` 读取项目 `TimePointConfigJson` 注入 Domain 调度器（不再写死默认周次）。
> 2. **G1 Trial HMAC 前后端同构**：前端 `integrity.ts` 升级 `xy-trial-hmac-v2`（质控标记+难度+SanitizeDifficulty 折叠）；`ClientSessionService` 验签摘要补齐全字段；修复 `SanitizeDifficulty` 尾部分隔符漂移。
> 3. **EscapeCsvFragment 公开**：导出水印转义与单测对齐，解除测试工程编译阻断。
> 4. **#21 导出清理可观测性**：`XyExportCleanupWorker` 补 ILogger + MessageHash，清理后置空 FileUrl。
> 5. **#5 StudentRoleId**：`XyAccessGuard.StudentRoleId` 标 `[Obsolete]`，开户路径继续 Code 动态解析。
> 6. **#14/#18 C 端合规与排行**：数据申请页 `el-form.validate` Fail Fast；报告页类型对齐 `client/ranking`。
>
> **历史诊断记录（不可作为当前验收）**：曾在 `dotnet 10.0.302` 下得到 build/test 结果；当时仓库仍强制 `10.0.301`，故该旧结果不能复用。2026-07-28 经明确授权将基线调整为 `10.0.302` 后，已按新契约重新执行验证，结果见下表。
> **仍依赖 ops 的闭环**：测试 PostgreSQL 可达性、运行库补种（知情同意模板/训练计划/EnableInitSeed）、Live 403（`XINYI_HTTP_IT=1`）；Docker/依赖 major 升级按 AGENTS 忽略或不擅自升级。
> **正式运营口径（已被 v2.12 收紧）**：代码具备不等于可发布；只有精确构建/测试、运行库与浏览器证据全部闭合后才能给出 Go。

### v2.12 训练闭环与工程门禁复核（2026-07-28，历史快照）

> 本节及后续按日期排列的旧验证表仅用于审计追溯；SDK、测试数字、依赖审计与发布判断已由文首 v2.17 覆盖。

#### 本轮已落代码

1. `XySessionLifecycle` 增加 Upload/Finish 纯状态决策：只允许
   `Started → Uploaded → Finished`，重复命令幂等，`Interrupted` 与逆向覆盖拒绝。
2. `ClientSessionService.UploadSession` 在写入前校验汇总/明细一致性，使用条件更新争抢
   `Started → Uploaded`；重复 Upload 验签后直接返回，不再删除重写既有 Trial。
3. `FinishSession` 使用条件更新争抢 `Uploaded → Finished`，只有获胜请求执行星尘、
   风险与通知副作用，消除重复完成和并发重复通知。
4. Trial 完整性改为 Strict：缺签、令牌缺失/过期、签名不匹配全部拒收；违规审计使用
   独立数据库连接提交，避免外层 UnitOfWork 抛错回滚证据。
5. Session Token TTL 对齐“2h 有效训练 + 24h IndexedDB 补传 + 1h 余量”；
   前端在创建 Session 前检查 Web Crypto，签名失败不再降级为空签名。
6. IndexedDB 重试按真实阶段保存 `__uploadDone`，保留重试期间新增项，并合并同页并发重试。
7. MQTT 5 浏览器 ESM 改用 default 导入，消除生产包中 `connect` 恒为 `undefined` 的运行时缺陷。
8. XinYi CI 固定精确工具链，前端 lint 取消软失败并加入生产构建。
9. 仓库根目录新增 `global.json`，以 `rollForward=disable` 锁定 .NET SDK `10.0.302`；
   `AGENTS.md`、`CLAUDE.md`、`BLUE.MD`、`规范.md`、操作手册和 CI 同步为单一基线。

#### 本轮验证证据

| 门禁 | 结果 | 证据/边界 |
| --- | --- | --- |
| 前端全量 ESLint 错误门禁 | ✅ | `pnpm exec eslint src/ --ext .vue,.ts,.tsx --quiet`，退出码 0、无 error |
| 前端生产构建 | ✅ | Vite 8.0.16，退出码 0，`5443 modules transformed`；MQTT `connect` 恒未定义告警已消失 |
| 本轮触达文件 Prettier | ⚠️ | 只读检查发现 10 个整文件格式差异；文件混有既有未提交改动，未执行 `--write` 覆盖，列为非阻断工程债 |
| 后端 SDK 前置检查 | ✅ | 根目录与 `Admin.NET-v2/Admin.NET` 均输出 `10.0.302`；`global.json` 禁止 patch 漂移 |
| 后端 Application build | ✅ | `Admin.NET.Application.csproj -f net10.0`：0 error / 785 warnings |
| 后端全解决方案 build | ✅ | `Admin.NET.sln -f net10.0 --no-restore -m:1 -p:UseSharedCompilation=false`：0 error / 102 warnings |
| 后端 Release 测试项目 build | ✅ | `Admin.NET.Test.csproj -f net10.0 -c Release -p:WebDriverPlatform=win32`：0 error / 814 warnings |
| XinYi Domain/Contract tests | ✅ | Release `net10.0`：357 passed / 0 failed / 3 skipped；跳过项为需真实 HTTP 环境的骨架测试 |
| PostgreSQL/Redis/Kafka/MinIO | 未执行 | 未建立本轮运行连接 |
| 浏览器全角色 E2E / 并发重放 | 未执行 | 需后端门禁与测试库就绪后执行 |

#### 当时记录的正式发布剩余门（历史，按顺序）

1. 评审并纳管工作区已有的 `docs/plan/00~18`、`global.json` 与专项 CI；在进入版本控制前，不得把它们当作已生效的发布资产。
2. 当时快照曾记录 NuGet 告警清零；该结论已失效。2026-08-19 当前审计存在 `SSH.NET 2025.1.0` High，且 npm 生产依赖存在 2 Critical / 21 High，必须按现行硬门禁治理后重审。
3. 在受控测试库执行迁移/种子只读核对与必要补种，验证锁库、HMAC 拒收审计、
   丢响应重放、并发 Upload/Finish、导出审批/下载/清理、个人数据请求。
4. 运行学生/教师/科研/合规/运营/管理员浏览器矩阵和 401/403 越权矩阵，
   保存请求、数据库、审计和截图证据。
5. 先在 SDD 层明确 Trial HMAC 的签名字段全集与兼容迁移策略，再决定沿用 v2 或新增协议版本；不得让缓存中的旧报文静默失效。
6. 经依赖变更审批后引入独立 Vue 类型检查门禁；当前仓库未安装 `vue-tsc`，已有 `tsc` 全量检查又被生成 API/插件目录的既有错误阻断，Vite 构建不能替代完整类型检查。
7. 只有上述门禁全部通过，才将发布判定从 **No-Go** 改为 **Go**。

### v2.13 无损 Int64 全模块前端边界与发布门校准（2026-07-29，历史快照）

#### 本轮修复

1. 新增共享 L1 纯函数 `Web/src/utils/xinyi-id.ts` 与 `XinyiIdInput.vue`：只接受 `1..Int64.MaxValue` 的正十进制字符串或 JS 安全整数；非法、科学计数法、超出 Int64、已丢精度值 Fail Fast，禁止静默裁剪成另一主键。
2. `XinyiId` 收紧为 `LosslessXinyiId | 0`（0 仅作既有协议哨兵），集中修正各领域 API 模块与 Pinia 契约；管理、科研、合规、教师、学生页面中的主键输入统一使用字符串组件，所有真正数值型输入保持原状。
3. `session.ts` 不再对 `sessionId`、`participantId`、`taskId` 调用 `Number(...)`；7 个训练入口、Trial 类型、HMAC HKDF salt/canonical payload、上传/完成 API、IndexedDB keyPath 与 Pinia 状态统一携带同一无损 ID。
4. 账号 Excel/JSON 导入在解析与提交两层拒绝“不安全 number”主键，JSON 提示明确要求带引号的十进制字符串；跨项目/学校/班级/候选账号比较统一先做无损归一化。
5. 刺激材料、量表、Trial 查询、科研导出、RCT、被试状态、数据锁库/解锁、风险处理/转介等副作用入口在调用 API 前显式校验主键，缺失或非法时给出受控提示并停止。
6. 离线缓存兼容遵循“不猜测损坏数据”：旧缓存中的安全整数可归一化为字符串；已经丢精度的旧 number 阻断回传并保留失败待办，最多按既有 24h TTL 清理。
7. 本轮不改变后端端点、JSON 字段名、数据库结构、权限模型或业务状态规则。

#### 本轮验证证据

| 门禁 | 结果 | 证据/边界 |
| --- | --- | --- |
| SDK | ✅ | `dotnet --version` = `10.0.302` |
| 后端 Application build | ✅ | `net10.0`，0 warning / 0 error |
| 后端全解决方案 build | ✅ | `Admin.NET.sln -f net10.0 --no-restore -m:1 -p:UseSharedCompilation=false`，0 warning / 0 error |
| XinYi Domain/Contract tests | ✅ | 357 passed / 0 failed / 3 skipped |
| 全前端 ESLint | ✅ | `pnpm exec eslint src/ --ext .vue,.ts,.tsx`，退出码 0，0 error / 688 个既有 warning |
| 无损 ID 静态契约扫描 | ✅ | 心忆范围内无 `Number(id)` / `parseInt(id)` / `String(id)` 洗白 / `id: number` / 非零数字 ID 占位；剩余 `el-input-number` 仅用于分值、指标、比例等真实数值 |
| 前端生产构建 | ✅ | ID 输入边界复验后的最终代码状态：Vite 8.0.16，退出码 0，`5446 modules transformed`，`built in 57.23s`；仍有既有 `~@/assets/logo.png` 运行时解析、`sm-crypto-v2` 浏览器端 `crypto` externalized、第三方 PURE/direct-eval 告警 |
| NuGet 漏洞审计 | ✅ | 解决方案 11 个项目均返回 `has no vulnerable packages` |
| TypeScript 独立类型检查 | ⚠️ 基线阻断 | `tsc --noEmit --ignoreDeprecations 6.0` 退出码 2、306 行既有诊断，集中在生成的 `api-services` / `api-plugins` 等目录；本轮 XinYi 路径匹配诊断为 0。`vue-tsc` 未安装，未越权新增依赖 |
| 前端无损 ID 工具断言 | ✅ 临时断言 / 无持久测试套件 | Node 24 原生 TypeScript strip 执行 10 个断言全部通过，覆盖 Int64.MaxValue 接受、MaxValue+1/超长值拒绝、安全整数、可选值、比较、溢出 number、科学计数法与前导零拒绝；`package.json` 仍没有前端 test 脚本/测试框架，未越权新增依赖或测试基础设施 |
| 数据库/Redis/浏览器 E2E | 未执行 | 共享配置启用自动建表/种子；需批准受控写入窗口后执行 |

#### 规范对齐与未决协议

- 无损 Int64 修复不改变 `BLUE.MD` 业务规则、API 字段或权限边界，不需要修改战略规范；本轮只更新获授权的技术计划。
- `BLUE.MD` §10.7.3 要求对 `trials` 载荷做 HMAC；当前 `xy-trial-hmac-v2` 只覆盖索引、RT、正确性、质控标记、有效性和难度，尚未覆盖刺激、按键/响应、时间戳及 `invalidReason`。这是规范到协议的含义缺口，必须先确定字段全集和 24h 离线缓存兼容策略，再修改前后端算法与固定向量测试。
- 当前发布判定保持 **No-Go**；完成版本控制纳管、受控运行库验证、全角色浏览器矩阵和 HMAC 协议评审后再申请 Go。
