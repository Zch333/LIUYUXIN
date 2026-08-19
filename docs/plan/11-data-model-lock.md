# XY-11 数据模型与锁库规范

上游：`BLUE.MD` 20、17.5。

> 当前工程状态见 [`../CURRENT-STATUS.md`](../CURRENT-STATUS.md)；仓库默认禁止自动结构和种子初始化，DDL/迁移执行必须单独授权。

## 不变量

- 业务表使用 `xy_` 前缀；SqlSugar Entity 保持 class，不改为 record。
- 当前规范/代码静态盘点为 41 张 DDL 表与 41 个活动实体；`xy_hrv_record` 为追加型敏感生理记录，不软删、不物理删。
- 浏览器边界上的 Snowflake Int64 使用无损字符串。
- `xy_data_lock` 是项目数据写保护的权威来源；锁定后所有相关写入口 Fail Fast。
- 锁库后 HRV 与 Trial、量表答案、随机化记录同属原始科研数据，不得新增或覆盖；更正只能追加审计化修正证据。
- schema、索引、种子变化必须有迁移、down/forward-fix、备份点和真实 PostgreSQL 验证。
- 离线 SQL 快照不代表生产结构或执行计划。

## 验收

迁移前后执行 schema diff、关键查询 EXPLAIN、锁库回归和恢复演练；未经审批不运行自动建表或种子。
