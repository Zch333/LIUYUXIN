# XY-17 测试与证据规范

上游：`BLUE.MD` 26、27A。

## 分层

- Static：格式、类型、Lint、API 键、非诊断化和安全扫描。
- Unit：Domain 纯函数、状态机、序列化、启动安全策略。
- Contract：路由、DTO、401/403/200、Int64 与前后端固定向量。
- Integration：真实 PostgreSQL/Redis/文件/Worker，但仅在受控测试租户执行。
- E2E：真实 Edge/Chrome 五角色主流程。
- Deployment：容量、故障、备份恢复和观测告警。

## 验收

后端 build 0 error 且不新增 warning；XinYi 测试不得少于当前 495 passed，skip 不得新增；当前 3 个 Live skip 在发布前必须实际通过。每条证据记录 cwd、绝对工具、时间、退出码、工作区哈希和产物 SHA-256。
