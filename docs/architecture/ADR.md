# 心忆轻训（XinYi）架构决策记录（ADR）

## ADR-001：彻底清除 `#if false` 遗留影子文件（Deletion over Accumulation）
- **背景**：`XinYi/{Dto,Entity,Enum,Service}/Xy*.legacy.cs` 共 7,865 行已全部被 `#if false` 禁用，但仍留在源码树中干扰全文搜索、代码审查与 AI Agent 上下文读取。
- **决策**：确认零代码与 `.csproj` 引用后彻底删除 4 个文件及空目录，并在架构检查脚本中禁止重新引入 `*.legacy.cs`。
- **后果**：代码库信噪比显著提升；历史代码如需溯源，由 Git 历史保留。

## ADR-002：前端 API 彻底退役扁平聚合对象 `xinyiApi`，强制按限界上下文调用
- **背景**：早期扁平聚合对象 `xinyiApi` 存在 9 组跨限界上下文同名键冲突（如 `auditPage`、`dashboard`、`ranking`、`participantPage`），曾导致管理端静默错调合规端端点（FE-05）。
- **决策**：将剩余全部 22 个前端调用方迁移至 `clientApi`、`adminApi`、`teacherApi`、`researchApi`、`complianceApi`、`operationApi`；从 `src/api/xinyi/index.ts` 删除 `xinyiApi`、`compatibilityAliases`、`legacyFlatKeyCollisions` 与 `mergeApiModules`；将 `check-xinyi-api-keys.mjs` 升级为零依赖防线，禁止任何 `xinyiApi` 引用或模块内重名键。
- **后果**：跨上下文静默覆盖风险彻底归零；Tree-shaking 与调用归属完全清晰。

## ADR-003：抽取 `XyExportDownloadService` 作为合规/科研受控导出下载的唯一深模块
- **背景**：`ComplianceAppService.DownloadExport` 与 `ResearchAppService.Export.DownloadExport` 复制了完全相同的 120 行导出下载状态校验、XYENC3/XYENC2 验签流式解密、Started/Completed/Aborted 追踪日志与异常回滚逻辑（含 4 组同名私有辅助方法）。
- **决策**：抽取 `XinYi/Shared/XyExportDownloadService.cs`（`ITransient`）封装完整下载生命周期，两端仅保留各自的权限域校验与通道前置规则（如科研通道的 `XyExportPurposeGuard`）。
- **后果**：导出下载安全与审计不变量拥有单一事实源，任何加密格式或追踪流演进只需修改一处。

## ADR-004：抽取 `XyAuditWriter` 统一审计事件构造、写入与 `SafeAuditValue` 清洗
- **背景**：多个服务（`ParticipantAppService`、`SchoolAppService`、`StudentAccountProvisioningService`、`ResearchAppService`、`ComplianceAppService`）与后台任务（`XyExportCleanupWorker`、`XyExportJobWorker`）各自维护了重复的 `WriteAudit`/`WriteAdminAudit`/`SafeAuditValue` 私有实现。
- **决策**：在 `XinYi/Shared/XyAuditWriter.cs` 建立唯一权威实现（提供 DI 注入的 `WriteAsync` 及静态 `CreateEvent` / `SafeAuditValue`），迁移全部 7 处调用方并删除重复副本。
- **后果**：审计时间戳、序列化格式与摘要字符白名单清洗规则完全一致。

## ADR-005：统一风险预警双通道推送（`ClientRiskAlertPublisher`）与账号开通输出映射
- **背景**：`ClientScaleService` 与 `ClientSessionService` 各自维护完全相同的 `PublishRiskAlert` 私有方法；`ParticipantAppService` 复制了 `StudentAccountProvisioningService.ToProvisionOutput`。
- **决策**：抽取 `ClientRiskAlertPublisher` 承担教师收件人解析、脱敏文案、站内通知落库与系统消息推送；将 `StudentAccountProvisioningService.ToProvisionOutput` 开放为 `internal static` 供 `ParticipantAppService` 直接复用。
- **后果**：风险预警脱敏红线与通知通道策略集中于单点；消除两处服务的冗余构造函数依赖。

## ADR-006：建立零依赖可执行架构守卫并接入 GitHub Actions CI
- **背景**：仅靠人工 Review 难以防止新提交重新引入遗留模式、重复实现或越界调用。
- **决策**：新增 `scripts/check-xinyi-architecture.mjs` 并接入 `.github/workflows/xinyi-ci.yml` 的 `architecture-guard` 独立任务，与 `Admin.NET-v2/Web/scripts/check-xinyi-api-keys.mjs` 共同构成秒级自动化防回归门禁。
- **后果**：所有已治理的架构约束转化为机器可执行检查，适合多 Agent 并行开发持续演进。
