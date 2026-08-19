# XY-18 部署与正式运营规范

上游：`BLUE.MD` 5.3、27A。

> 当前发布判定见 [`../CURRENT-STATUS.md`](../CURRENT-STATUS.md)；截至 2026-08-19 为 No-Go。

## 启动门

- 使用 SDK `10.0.303` / `net10.0`；根目录与后端子目录 `global.json` 必须一致，Node 与 pnpm 必须和锁定版本一致。
- NuGet/npm 生产依赖 High/Critical 必须为 0；书面接受或“非当前路径”不能替代本项目硬门。
- 连接串、Redis/Kafka/MinIO 凭据由安全配置源注入；仓库配置不得含真实凭据。
- `AllowDangerousInitialization=false`，建库/建表/视图/结构增量/种子/种子增量全部关闭；迁移走独立审批流程。
- 忽略当前 Docker 历史配置，不以其作为发布证据。

## 运行授权

连接共享环境、写入造数、压测、故障注入和备份恢复分别确认环境所有者、测试租户、窗口、并发/数据上限、停止阈值、恢复点与清理责任人。

## Go/No-Go

只有 P0 为 0、NuGet/npm 生产依赖 High/Critical 为 0、三项 Live 权限测试通过、全角色 E2E 通过、无 schema drift、备份恢复实演成功、容量指标达标时才可 Go。任一安全或运行证据为空即 No-Go；构建通过不能替代部署验证。
