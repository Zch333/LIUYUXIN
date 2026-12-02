# 心忆轻训（XinYi）架构降熵与工程治理进度报告

> 分支：`refactor/arch-governance`（基于基线提交 `zch333/liuyuxin @ 32002ce`）

## 一、系统架构地图与模块边界

### 1. 后端分层与限界上下文（`Admin.NET-v2/Admin.NET/Admin.NET.Application/XinYi/`）

```
XinYi/
├── Domain/                    # 纯函数领域核心（无 DB/HTTP 依赖，可独立单测）
│   ├── XyAdaptiveEngine.cs    # 自适应难度算法
│   ├── XyAffectiveDynamics.cs # 情绪动力学指标
│   ├── XyExportCrypto.cs / XyExportFieldPolicy.cs / XyExportPurposeGuard.cs
│   ├── XyPsychometrics.cs / XyHrvMetrics.cs / XyScaleScheduler.cs / XyTrialIntegrity.cs
│   └── ... (22 个纯领域模块)
├── Shared/                    # 跨上下文权威基础设施（Single Source of Truth）
│   ├── XyAccessGuard.cs               # ABAC/RBAC 统一权限守卫
│   ├── XyAuditWriter.cs               # [新增] 审计事件统一写入与 SafeAuditValue 清洗
│   ├── XyExportDownloadService.cs     # [新增] 合规/科研受控导出下载权威深模块
│   ├── XyExportFileStore.cs / XyExportKeyRing.cs / XyExportStreamCipher.cs
│   ├── XyExportDownloadTrackingStream.cs
│   ├── DataMasker.cs / XyPermissionCodes.cs / Enums.cs
│   └── Entities/ (XyConsentRecord, XyConsentTemplate, XyGuardianConsent, XyReport)
├── Contexts/                  # 六大 DDD 限界上下文
│   ├── Training/              # 学生端训练/测评/设备/同意 + 教师端驾驶舱 (ClientAppService, TeacherAppService, ClientRiskAlertPublisher)
│   ├── ParticipantManagement/ # 被试账号开通与科研中台 (ParticipantAppService, ResearchAppService.*)
│   ├── SchoolManagement/      # 学校/班级/任务/量表/同意模板管理 (SchoolAppService.*)
│   ├── Compliance/            # 合规审批、数据锁、导出下载审计 (ComplianceAppService)
│   ├── Operation/             # 积分/徽章/留存/排行榜运营 (OperationAppService)
│   ├── RiskManagement/        # 风险预警/随访/转介实体与 DTO
│   └── ScaleAssessment/       # 量表定义与答卷实体与 DTO
├── Job/                       # 后台任务（XyExportJobWorker, XyExportCleanupWorker, XySessionOrphanWorker）
└── SeedData/                  # 幂等初始化种子数据
```

### 2. 前端架构与状态所有权地图（`Admin.NET-v2/Web/src/`）

| 层次 | 路径 | 职责与所有权 |
| :--- | :--- | :--- |
| API 契约层 | `src/api/xinyi/modules/{client,admin,teacher,research,compliance,operation}.ts` + `index.ts` | 唯一后端端点真源；按 6 个限界上下文模块显式导出，零扁平聚合 |
| 状态层（Pinia） | `src/stores/xinyi{Admin,Client,Compliance,Operation,Research,Teacher,Training}.ts` | 各业务域跨页共享状态（学校/用户选项、学生档案、教师数据范围、科研项目与盲法映射、训练运行时） |
| 布局壳 | `src/layouts/{ClientLayout,ResearchLayout,TeacherLayout,TrainingLayout,XinyiConsoleLayout}.vue` | 统一水印与页面框架封装 |
| 训练引擎 | `src/training-engine/{core,runtime,tasks,components,types}/` | 纯计算引擎 + 浏览器运行时（键盘/指针/音频/离线缓存/签名完整性/防切屏） |
| 业务视图 | `src/views/xinyi-{admin,client,compliance,operation,research,teacher,training}/` | 按角色域隔离的页面视图 |

## 二、已完成治理批次流水（每批独立闭环 Commit）

| 批次 | 目标 | 关键变更 | 净影响 |
| :--- | :--- | :--- | :--- |
| **Batch 1** | 删除死代码积累（ADR-001） | 删除 4 个 `#if false` 遗留影子文件（`XyDtos/XyEntities/XyEnums/XyServices.legacy.cs`）及空目录 | `-7,865` 行 |
| **Batch 2** | 前端 API 限界上下文归一（ADR-002） | 22 个调用文件全部从废弃 `xinyiApi` 迁移至模块级 API；删除 `xinyiApi`、`compatibilityAliases`、`legacyFlatKeyCollisions`、`mergeApiModules`；升级 `check-xinyi-api-keys.mjs` 为零依赖构建期防线 | 25 文件，`-168` 净行，0 扁平引用 |
| **Batch 3** | 后端导出下载深模块归一（ADR-003） | 抽取 `XinYi/Shared/XyExportDownloadService.cs`，迁移 `ComplianceAppService` 与 `ResearchAppService.Export`，删除 8 个重复私有辅助方法并精简构造函数依赖 | 4 文件，`-81` 净行 |
| **Batch 4** | 后端审计写入与清洗归一（ADR-004） | 抽取 `XinYi/Shared/XyAuditWriter.cs`（统一 `CreateEvent`/`WriteAsync`/`SafeAuditValue`），迁移 5 个业务服务与 2 个后台任务 | 8 文件，`-11` 净行，消除 7 处重复实现 |
| **Batch 5** | 风险预警推送与账号映射归一（ADR-005） | 抽取 `ClientRiskAlertPublisher` 消除 `ClientScaleService`/`ClientSessionService` 重复推送；复用 `StudentAccountProvisioningService.ToProvisionOutput` 消除 `ParticipantAppService` 重复映射 | 5 文件，`-28` 净行 |
| **Batch 6** | 可执行架构防线与 CI 集成（ADR-006） | 新增 `scripts/check-xinyi-architecture.mjs` 并接入 `.github/workflows/xinyi-ci.yml`；沉淀架构进度、ADR 与优化任务池 | CI 自动门禁生效 |
| **Batch 7** | 后端学校删除引用保护（规范 1.3） | `SchoolAppService.DeleteSchool` 增加班级与被试关联检查，防止删除学校导致子表孤儿数据 | 1 文件 |
| **Batch 8** | 前端合规盲水印、表格主键隐藏与闭环打通（规范 2.1/2.3/3.2） | 为 `trial-data`/`control-content` 补齐 `ResearchLayout` 盲水印；打通 `training-data` → `trial-data` 一键钻取闭环；隐藏 3 处列表原始主键 `prop="id"`；移除 `referral-record` 重复错误弹窗；归位 `useXinyiErrorBoundary.ts`；架构守卫新增规则 8–10 | 8 文件，100% 盲水印覆盖 |
