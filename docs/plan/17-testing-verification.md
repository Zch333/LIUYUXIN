# XY-17 测试与证据规范

上游：`BLUE.MD` 26、27A。

> 最近一次证据见 [`../CURRENT-STATUS.md`](../CURRENT-STATUS.md)；本文件定义门禁，不复写历史会话数字为当前事实。

## 分层

- Static：格式、类型、Lint、API 键、非诊断化和安全扫描。
- Unit：Domain 纯函数、状态机、序列化、启动安全策略。
- Contract：路由、DTO、401/403/200、Int64 与前后端固定向量。
- Integration：真实 PostgreSQL/Redis/文件/Worker，但仅在受控测试租户执行。
- E2E：真实 Edge/Chrome 五角色主流程。
- Deployment：容量、故障、备份恢复和观测告警。

## 验收

后端必须先在根目录与后端子目录分别确认 `dotnet --version` 精确输出 `10.0.303`，再执行 `net10.0` build；build 0 error 且不新增 warning，NuGet `NU1903`/`NU1904`（High/Critical）必须按 error 阻断。XinYi 测试不得少于当前 506 passed，skip 不得新增；数据库启动与仓库配置安全测试不得少于当前 6 passed；当前 3 个 Live skip 在发布前必须实际通过。前端至少执行 XinYi 作用域 ESLint、`pnpm run format:check:xinyi`、`pnpm run typecheck:xinyi`、`pnpm run audit:prod`、API 键完整性检查和生产构建；生产依赖 High/Critical 必须阻断。每条证据记录 cwd、绝对工具、时间、退出码、工作区哈希和产物 SHA-256。SDK `10.0.302` 及更早版本的历史结果不得作为当前门禁证据。
