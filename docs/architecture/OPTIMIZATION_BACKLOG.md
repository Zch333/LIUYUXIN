# 心忆轻训（XinYi）后续优化任务池与待确认决策清单

## 一、可安全推进的中长期优化任务池（按收益/风险排序）

| 优先级 | 领域 | 优化项 | 预期收益 |
| :--- | :--- | :--- | :--- |
| P1 | 后端大文件治理 | 拆分 `Job/XyExportJobWorker.cs`（1,069 行）：按数据集导出构建器（Session/Trial/Scale/HRV/PersonalData）拆分为独立策略类 | 降低单文件认知负荷，支持多 Agent 并行维护各数据集导出逻辑 |
| P1 | 后端大文件治理 | 拆分 `Contexts/Training/Services/Internal/ClientSessionService.cs`（994 行）：将积分/徽章结算、自适应难度推荐与会话落库解耦 | 提升内聚性，缩短核心训练提交流程阅读路径 |
| P1 | 后端时间规范 | 将 XinYi 业务层 `DateTime.Now`（63 处）与 `DateTime.Today`（19 处）逐步收口到 `TimeProvider`（.NET 8+/10 原生抽象） | 支持确定性单元测试与跨时区一致性 |
| P2 | 前端状态命名规范 | 统一 Pinia Store 导出命名风格（当前混用 `useXinyiAdminStore` 与 `useXinyiClient` / `useXinyiTeacher` / `useXinyiResearch` / `useXinyiTraining`，且混用 Composition Store 与 Options Store） | 降低新开发者与 Agent 的记忆负担 |
| P2 | 前端错误处理归一 | 将 `src/composables/useXinyiErrorBoundary.ts` 归位至 `src/composables/xinyi/` 并评估与 `src/api/xinyi/modules/base.ts` 统一 `unwrap` 弹窗的边界 | 消除根目录零散 composable，避免重复错误提示 |
| P2 | 前端训练视图去重 | 评估 7 个 `src/views/xinyi-training/*/index.vue` 中重复的会话启动、练习/正式模式切换与 `TrainingShell` 接线逻辑，抽取共享 `useTrainingTaskRunner` composable | 降低新增认知训练范式的样板代码 |
| P3 | 后端上下文归属 | 评估 `TeacherAppService.cs` 当前位于 `Contexts/Training/Services/` 而其 DTO 位于 `Contexts/RiskManagement/Dtos/` 的目录归属 | 使物理目录与 DDD 限界上下文 100% 对齐 |

## 二、待产品/架构确认事项（涉及对外契约或破坏性变更，本轮未擅自改动）

1. **后端命名空间细化**：当前 `XinYi/` 下所有 C# 文件均共享单一命名空间 `Admin.NET.Application`。若按限界上下文拆分为 `Admin.NET.Application.XinYi.{Training,Research,Compliance,...}`，将影响现有测试与外部程序集引用，需团队确认后统一迁移。
2. **管理员与合规端共用视图评估**：`views/xinyi-admin/audit` vs `views/xinyi-compliance/audit`、`views/xinyi-admin/risk-rule` vs `views/xinyi-compliance/risk-rule` 分属不同权限域与 API 端点，是否合并为共享展示组件需结合后续两角色字段演进方向确认。
3. **CI 与本地验证环境**：本离线沙箱未安装 `.NET SDK 10.0.302` 与 `pnpm/node_modules`，所有 C# 编译/单元测试与前端 `tsc`/`vite build` 需在具备 SDK 10.0.302 与 Node 24 / pnpm 11.5 的本地或 GitHub Actions 环境跑通最终验证。
