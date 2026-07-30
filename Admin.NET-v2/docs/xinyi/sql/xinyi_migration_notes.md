# 心忆轻训 PostgreSQL 迁移说明

## 当前版本

- 目标数据库：PostgreSQL。
- 业务表前缀：`xy_`。
- 主键：`bigint`，兼容 Admin.NET 雪花 ID。
- 时间字段：`timestamptz`。
- JSON 配置字段：`jsonb`。
- 与 Admin.NET 系统表只做逻辑关联，不修改系统用户、角色、菜单、权限底层模型。

## 迁移顺序

1. 先确认目标库为 PostgreSQL，并已完成 Admin.NET 系统库初始化。
2. 执行 `docs/xinyi/sql/xinyi_postgresql_schema.sql` 创建心忆轻训业务表。
3. 确认所有 `COMMENT` 与索引创建成功。
4. 启动后端，让 Admin.NET 种子机制创建心忆轻训菜单和角色。
5. 通过后台分配角色与菜单权限，不直接写系统权限表。
6. 创建学校、年级、班级、项目、项目成员。
7. 配置知情同意模板、量表、训练任务、训练计划、刺激材料。
8. 后台统一创建学生账号，并同步创建或关联被试档案。
9. 小范围试点学生端闭环：知情同意、设备检测、T0 测评、训练 Session、Trial 上传。

## 已有试点库补种（不毁业务数据）

当代码新增了角色/菜单/任务/量表种子，而运行库未自动出现时：

1. 按 **`docs/xinyi/ops/pilot-seed-reseed.md`** 开启 `EnableInitSeed` 重启后端补缺行。
2. 用 **`docs/xinyi/sql/xinyi_seed_verify.sql`** 做 SQL 验收。
3. 按 **`docs/xinyi/ops/e2e-handtest-checklist.md`** 做业务闭环与 403 手测。
4. 无人值守权限契约：`dotnet test --filter "FullyQualifiedName~XyHttpForbiddenContractTests"`。

## 数据保护与回滚

- 生产执行前必须备份目标 schema。
- 未进入试点前，可按依赖反向删除 `xy_` 表。
- 已进入试点后，不建议删除 Trial、测评答案、导出日志、审计事件和锁库记录。
- 数据锁库后，`xy_training_session`、`xy_training_trial`、`xy_scale_response`、`xy_scale_answer`、`xy_randomization_record` 不允许直接修改原始数据。
- 若发现错误数据，应追加审计事件或修正记录，不覆盖原始 Trial。
- 导出任务必须有申请原因、审批状态、过期时间和下载日志。
- `guardian_name`、联系方式、学校/班级可识别组合、被试编号与量表明细均按敏感数据处理，展示时默认脱敏。
- 数据修正必须通过审批或至少写入 `xy_audit_event`。

## 环境注意

- 本 DDL 不修改 Admin.NET 的 `SysUser`、菜单、角色和权限底层模型。
- `user_id bigint` 与 Admin.NET 系统用户逻辑关联，不使用数据库外键。
- 如果正式环境需要多租户隔离，必须确认 `tenant_id` 的写入来源和查询过滤器。
- 当前 DDL 按 Admin.NET SqlSugar 下划线映射与 `Shared/Enums.cs` 对齐，软删除字段采用基类实际列名 `is_delete`，不是通用命名 `is_deleted`。
- `xy_training_trial`、`xy_training_quality_event`、`xy_export_download_log`、`xy_audit_event` 不继承软删除基类，迁移和清理脚本不得按软删除表处理。
- JSON 配置字段在 PostgreSQL 中定义为 `jsonb`；若后续改为 SqlSugar 自动建表，需要同步复核 Entity 的 `ColumnDataType`，避免代码优先生成 `text`。
- Docker 目录里存在历史目标框架和端口不一致线索，本迁移不修改 Docker。

## 已知边界

- 当前 DDL 为首发 MVP 结构，尚未加入真实外键，避免和 Admin.NET 多租户、雪花 ID、初始化顺序冲突。
- RCT 分层随机、锁库解锁、导出文件生成可在后续迭代中细化为审批流或任务调度。
