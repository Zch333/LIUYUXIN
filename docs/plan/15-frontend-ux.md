# XY-15 前端体验与可访问性规范

上游：`BLUE.MD` 7、14。

> 当前工程状态见 [`../CURRENT-STATUS.md`](../CURRENT-STATUS.md)；生产构建通过不等于全角色浏览器体验和可访问性已验收。

## 不变量

- Vue 3 + Element Plus + Pinia，使用 `/@/` 别名并匹配现有风格。
- 页面具备 loading/empty/error/permission-denied 状态；错误信息短、可恢复且不暴露内部细节。
- 训练流程支持键盘、清晰焦点、足够对比度和减少动态效果。
- 前端不得拼凑服务端权威权限、下载或锁库状态。
- 格式 changeset 与业务 changeset 分离。

## 验收

Prettier、typecheck、ESLint、生产 build 零错误；关键流程 axe 严重/致命问题为 0，并保存五角色浏览器截图与网络证据。
