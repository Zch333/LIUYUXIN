# XY-12 API 契约规范

上游：`BLUE.MD` 21。

> 当前工程状态见 [`../CURRENT-STATUS.md`](../CURRENT-STATUS.md)；静态路由和 DTO 契约不能替代 Live 401/403/200 证据。

## 不变量

- 保持既有路由、HTTP 方法、分页和响应 JSON；不兼容变化需要版本化与迁移窗口。
- 输入输出使用 DTO/record，禁止 `dynamic` 和 Entity 直出/直入。
- Controller/AppService 变更后重新运行 `build-api-ps`，不得仅手改生成客户端。
- 参数执行白名单校验；数据库查询使用 ORM 参数化表达式。
- 错误由顶层处理器脱敏，业务层不吞异常。

## 验收

序列化契约锁定字段名、空值、枚举和 Int64；前后端 typecheck、API 键唯一性及 401/403/200 契约全部通过。
