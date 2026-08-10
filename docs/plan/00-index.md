# 心忆轻训战术规范索引

> 版本：v1.0  
> 最后更新：2026-08-10  
> 上游规范：`BLUE.MD` v2.4  
> 发布状态：No-Go，直到 `18-deployment-operations.md` 的全部运行门通过。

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

- SDK 基线为 .NET `10.0.302`；Node 为 `24.14.1`。
- 当前本机 pnpm 为 `10.33.2`，与声明的 `11.5.0` 不一致，不能作为严格发布证据。
- 2026-08-10 隔离构建为 0 error、790 warnings；XinYi 测试 495 passed、3 skipped。
- 数据库连接串必须由安全配置源注入，schema/seed 初始化默认关闭。
- 共享数据库、Redis、Kafka、MinIO、真实浏览器和三项 Live 权限测试尚未完成，因此保持 No-Go。
