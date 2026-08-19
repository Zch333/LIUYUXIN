# 心忆轻训 PostgreSQL 迁移说明

> **执行边界（2026-08-19）**：本文件是迁移设计说明，不构成数据库变更授权。仓库连接串为空且危险初始化默认全部关闭；当前没有真实数据库迁移证据，正式发布为 **No-Go**。统一状态见 [`docs/CURRENT-STATUS.md`](../../../../docs/CURRENT-STATUS.md)。

## 当前版本

- 目标数据库：PostgreSQL。
- 业务表前缀：`xy_`。
- 主键：`bigint`，兼容 Admin.NET 雪花 ID。
- 时间字段：`timestamptz`。
- JSON 配置字段：`jsonb`。
- 与 Admin.NET 系统表只做逻辑关联，不修改系统用户、角色、菜单、权限底层模型。

## 迁移顺序

1. 取得独立数据库变更授权，确认目标 PostgreSQL 的环境/租户/库名、维护窗口、负责人和停止阈值；验证备份可读与回滚路径。
2. 只读比较当前实体、`xinyi_postgresql_schema.sql`、已执行迁移和目标库，生成 schema drift 与数据影响报告。
3. 新建隔离空库时，可将全量 DDL 转为经评审的首建脚本；已有库只允许执行版本化、幂等、可回滚的增量迁移，禁止盲跑全量 DDL 或应用自动建表。
4. 在目标事务/锁策略下执行获批脚本，确认表、列、`COMMENT`、索引、约束与影响行数；失败立即停止并按回滚方案处置。
5. 角色、菜单与角色菜单只通过已批准的后台流程或 [受控补种窗口](../ops/pilot-seed-reseed.md) 创建，不直接手写系统权限表。
6. 创建学校、年级、班级、项目和项目成员，再配置知情同意模板、量表、训练任务、训练计划与刺激材料。
7. 后台统一创建学生账号，并同步创建或关联被试档案；测试凭据通过安全渠道一次性交付。
8. 执行 `xinyi_seed_verify.sql`、数据库不变量核对和审计检查，再进入小范围学生闭环验收。

## 已有试点库补种（不毁业务数据）

当代码新增了角色/菜单/任务/量表种子，而运行库未自动出现时：

1. 取得环境所有者和数据库变更审批，按 **`docs/xinyi/ops/pilot-seed-reseed.md`** 进入一次性受控补种窗口；仓库配置不得改为危险默认值。
2. 用 **`docs/xinyi/sql/xinyi_seed_verify.sql`** 做 SQL 验收。
3. 按 **`docs/xinyi/ops/e2e-handtest-checklist.md`** 做业务闭环与 403 手测。
4. 无人值守权限契约：`dotnet test --filter "FullyQualifiedName~XyHttpForbiddenContractTests"`。

## 数据保护与回滚

- 生产执行前必须备份目标 schema。
- 即使未进入试点，删除 `xy_` 表也必须经过独立破坏性变更审批并验证目标库与备份；不得依据本文件直接执行。
- 已进入试点后，Trial、测评答案、导出日志、审计事件和锁库记录按保留策略处理，禁止临场物理删除。
- 数据锁库后，`xy_training_session`、`xy_training_trial`、`xy_scale_response`、`xy_scale_answer`、`xy_randomization_record`、`xy_hrv_record` 不允许新增或直接修改原始数据。
- 若发现错误数据，应追加审计事件或修正记录，不覆盖原始 Trial。
- 导出任务必须有申请原因、审批状态、过期时间和下载日志。
- `guardian_name`、联系方式、学校/班级可识别组合、被试编号与量表明细均按敏感数据处理，展示时默认脱敏。
- 数据修正必须通过审批或至少写入 `xy_audit_event`。

## 环境注意

- 本 DDL 不修改 Admin.NET 的 `SysUser`、菜单、角色和权限底层模型。
- `user_id bigint` 与 Admin.NET 系统用户逻辑关联，不使用数据库外键。
- 如果正式环境需要多租户隔离，必须确认 `tenant_id` 的写入来源和查询过滤器。
- 当前 DDL 按 Admin.NET SqlSugar 下划线映射与 `Shared/Enums.cs` 对齐，软删除字段采用基类实际列名 `is_delete`，不是通用命名 `is_deleted`。
- `xy_training_trial`、`xy_training_quality_event`、`xy_hrv_record`、`xy_export_download_log`、`xy_audit_event` 不继承软删除基类，迁移和清理脚本不得按软删除表处理。
- JSON 配置字段在 PostgreSQL 中定义为 `jsonb`；实体的 `ColumnDataType` 必须通过 drift 检查与迁移测试保持一致，禁止用 SqlSugar 自动建表修正生产 schema。
- Docker 目录里存在历史目标框架和端口不一致线索，本迁移不修改 Docker。

## 已知边界

- 当前 DDL 为首发 MVP 结构，尚未加入真实外键，避免和 Admin.NET 多租户、雪花 ID、初始化顺序冲突。
- RCT 分层随机、锁库解锁、导出文件生成的当前实现状态必须以代码与 v2.17 技术计划复核；本节不再将旧“后续迭代”描述当作当前缺口。
