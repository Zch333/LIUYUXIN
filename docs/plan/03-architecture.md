# 03 总体架构与工程约束

> 规范来源：`BLUE.MD` §5 总体架构 / §5.4 推荐代码组织 / §5.4.1 单文件红线；工程约束同步自 `AGENTS.md`、`规范.md`。

## 1. 技术栈冻结

- **前端**：Vue 3.5 + Vite 8 + TypeScript + Element Plus 2 + Pinia + Vue Router + Axios + ECharts；pnpm 11 / Node ≥ 22；路径别名 `/@` → `Web/src/`。
- **后端**：.NET 10 + Furion 4.9.x + SqlSugarCore 5.1.x + JWT + RBAC + 数据权限 + Sundial 任务调度 + SignalR 通知。
- **SDK 锁定**：根目录 `global.json` 强制 `10.0.302`（`rollForward=disable`）；一切构建/测试显式 `-f net10.0`，禁止用 8.0.x/6.0.x 作为验收依据。
- **数据库**：默认 PostgreSQL（DDL：`docs/xinyi/sql/xinyi_postgresql_schema.sql`）；缓存 Redis；文件 本地/MinIO/OSS。
- **部署形态**：Nginx + 前端静态资源 + 后端 API + DB + Redis + 文件服务。**Docker 配置存在历史不一致，当前忽略 Docker**（保留项 #7）。

## 2. 后端架构范式（已落地，战术约束）

**DDD 限界上下文 + Functional Core / Imperative Shell**：

```text
Admin.NET.Application/XinYi/
├── Shared/      共享内核：Enums、XyRole、XyAuthorizeAttribute、DataMasker、XyAccessGuard、CrossCuttingEntities
├── Domain/      函数式核心（纯函数、无副作用、可单测）：
│                状态机/门控/Trial 有效性/风险/哈希/锁库守卫/星尘策略/分层随机/风险规则引擎/
│                自适应引擎/情绪安全阀/情绪风险词/反馈生成器/心理测量/报告元数据/HRV/AR(1)/调度
├── Contexts/    7 个限界上下文：SchoolManagement / ParticipantManagement / Training /
│                ScaleAssessment / RiskManagement / Compliance / Operation
│                每个上下文：Entities/ + Dtos/ + Services/(AppService)
├── Job/         Sundial 异步任务（导出 CSV、清理）
└── SeedData/    菜单/角色/权限/试点种子（幂等）
```

- **Domain 纯函数红线**：禁止包含 DB 读写、HTTP、Redis、文件 IO 等副作用；副作用仅在 AppService（命令式外壳）。
- **不暴露原始 Entity**：AppService 返回 DTO，Controller 不直接序列化 SqlSugar 实体。
- **分层职责**：表现层仅路由 + 权限特性 → AppService 编排用例/事务/副作用 → Domain 纯函数 → SqlSugar 仓储。
- **安全冻结**：`.legacy.cs` + `#if false` 文件不参与编译，可查阅不可改。

## 3. 权限横切范式（AOP，已落地）

- RBAC 角色准入：`[XyAuthorize(XyRole.Xxx)]`（`IAsyncAuthorizationFilter`）在授权阶段统一拦截。
- 类级标注用于单一角色域服务；混合角色服务（`ResearchAppService`）**只用方法级**标注，禁止类级 + 方法级叠加（Filter 累积为 AND 语义）。
- 超级管理员在 `XyAccessGuard.HasAnyRole` 内直接放行。
- 数据范围/ABAC 校验（`EnsureTeacherClassAccess` / `EnsureResearchProjectAccess` / `EnsureProjectWritable`）保留在业务方法中**显式可读**，禁止藏进扩展方法。

## 4. 单文件红线（BLUE §5.4.1，DoD 级）

1. AppService 单文件 ≤ 600 行（软阈值），> 1000 行必须拆（硬阈值）；拆分用 `partial class` 按业务能力切文件，类名/DI/路由/端点不变。
2. 确定性规则下沉 Domain 纯函数或 internal 协作者，AppService 只保留"查库→调纯函数→写库"。
3. DTO 一文件一类型；Entity 一文件一聚合根。
4. 现状：`ClientAppService`、`ResearchAppService` 已 partial 拆分；`SchoolAppService`（~906 行）为保留项 #1，试点稳定后同法拆分。

## 5. 前端组织（多 Layout 单工程）

```text
Web/src/
├── layouts/        ClientLayout / TrainingLayout / TeacherLayout / ResearchLayout / AdminLayout
├── views/          xinyi-client / xinyi-training / xinyi-teacher / xinyi-research / xinyi-admin /
│                   xinyi-compliance / xinyi-operation / system（保留原系统管理）
├── training-engine/  PC Web 训练引擎（见 08-training-engine.md）
├── stores/         xinyi*.ts（Pinia）
└── api/xinyi/      modules/*.ts + barrel（xinyiApi 兼容层）
```

## 6. 异常与配置约定

- **Fail Fast & Let it Crash**：业务层异常直接抛出，由顶层全局异常处理器拦截脱敏，禁止防守型 catch 吞没、禁止泄露内部细节。
- **配置表驱动**：训练难度规则、积分规则、风险阈值、量表题目均由数据库配置表驱动，禁止硬编码状态流转。
- 运行配置位于入口项目 `Configuration/` 目录（Furion 自动合并）；测试服务器地址见 BLUE §5.3（PostgreSQL/Redis/Kafka/MinIO）。
