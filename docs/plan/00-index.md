# 心忆轻训战术规范索引

> 版本：v1.2
>
> 最后更新：2026-08-19
>
> 上游规范：`BLUE.MD` v2.6
>
> 发布状态：No-Go，直到 `18-deployment-operations.md` 的全部运行门通过。

当前构建、测试、供应链审计与未覆盖项统一见 [`../CURRENT-STATUS.md`](../CURRENT-STATUS.md)；本目录只定义战术不变量和验收要求。

## 文档地图

| Spec | 主题 | 主要 BLUE 章节 |
| --- | --- | --- |
| XY-01 | [产品范围](01-product-scope.md) | 1~3 |
| XY-02 | [角色与数据范围](02-roles-access.md) | 4、22 |
| XY-03 | [账号与知情同意](03-account-consent.md) | 6、8 |
| XY-04 | [训练引擎](04-training-engine.md) | 9~10A |
| XY-05 | [训练任务](05-training-tasks.md) | 11 |
| XY-06 | [量表测评](06-scale-assessment.md) | 12 |
| XY-07 | [风险与转介](07-risk-referral.md) | 19 |
| XY-08 | [学校与教师](08-school-teacher.md) | 16、18 |
| XY-09 | [科研与 RCT](09-research-rct.md) | 17 |
| XY-10 | [运营与激励](10-operation-incentive.md) | 13、24 |
| XY-11 | [数据模型与锁库](11-data-model-lock.md) | 20 |
| XY-12 | [API 契约](12-api-contracts.md) | 21 |
| XY-13 | [安全与完整性](13-security-integrity.md) | 22、23.4 |
| XY-14 | [导出与合规](14-export-compliance.md) | 15、23 |
| XY-15 | [前端体验](15-frontend-ux.md) | 7、14 |
| XY-16 | [性能与可观测性](16-observability-performance.md) | 5、25 |
| XY-17 | [测试与证据](17-testing-verification.md) | 26、27A |
| XY-18 | [部署与运营](18-deployment-operations.md) | 5.3、27A |

## 变更规则

业务规则、API、权限、数据结构或文案红线变更时，先修改 `BLUE.MD` 或本目录对应 Spec，再更新 `xinyi_implementation_plan.md`，最后修改代码。历史结果不得覆盖当前证据；静态、集成、浏览器、数据库与部署证据分别记录。

## 当前事实

- SDK 基线经用户授权调整为 .NET `10.0.303`，根目录与后端子目录必须精确一致；Node 为 `24.14.1`。
- 在 `Admin.NET-v2/Web` 工作目录使用项目规定的绝对路径时，pnpm 精确解析为 `11.5.0`；Node 为 `24.14.1`，与声明工具链一致。
- 2026-08-19 已在根目录与后端子目录分别确认 SDK `10.0.303`；`net10.0` 全解决方案构建 0 error，XinYi 测试 506 passed / 3 Live skipped，数据库启动与配置安全测试 6 passed。
- 前端 Node `24.14.1` / pnpm `11.5.0` 下，XinYi TypeScript、ESLint、作用域 Prettier、138 个 API 键完整性检查及生产构建通过；作用域 Prettier 已固化进专项 CI。
- 数据模型静态对账已确认 DDL、数据字典、实体映射与活动实体均为 41 项且集合一致；20 个枚举的 96 个数值对与代码一致。该结果不替代真实库 schema drift 验证。
- 2026-08-10 的 SDK `10.0.302` 隔离构建与测试仅保留为历史证据，禁止沿用为当前结果。
- 数据库连接串必须由安全配置源注入，schema/seed 初始化默认关闭。
- NuGet 官方漏洞审计确认 `Admin.NET.Core` 直接依赖 `SSH.NET 2025.1.0` 存在 High 漏洞；npm 官方生产依赖审计发现 49 项（2 critical / 21 high / 22 moderate / 4 low），其中 `vue-plugin-hiprint → jspdf` 命中 2 项 critical。High/Critical 必须阻断专项 CI；共享数据库、Redis、Kafka、MinIO、真实浏览器和三项 Live 权限测试也尚未完成，因此保持 No-Go。
