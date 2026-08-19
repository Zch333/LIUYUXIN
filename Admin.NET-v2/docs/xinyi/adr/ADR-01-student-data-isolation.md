# ADR-01：学生端数据隔离（业务键优先）

> **验证边界（2026-08-19）**：ADR 仍为 Accepted 的设计决策，但不等同当前环境已通过隔离验收；3 个 Live HTTP 测试仍 skipped。当前状态见 [`docs/CURRENT-STATUS.md`](../../../../docs/CURRENT-STATUS.md)。

| 项 | 值 |
|---|---|
| 状态 | Accepted |
| 日期 | 2026-07-24 |
| 范围 | 心忆轻训 C 端（Client） |
| 关联 | BLUE.MD 权限边界 · `规范.md` · Domain `XyClientDataAccess` |

## 背景

Admin.NET 全局 `DataScope.Self` 按 **CreateUserId** 过滤。学生被试档案、量表、同意模板、训练任务多由管理员/种子创建，导致 **DB 有行、API 无数据**（「未关联被试档案」「没有知情同意模板」）。

## 决策

1. 学生角色 `xinyi_student` 的 `DataScope = All`（隔离不交给 Self/CreateUserId）。
2. C 端隔离用业务键：
   - 身份：`UserId → XyParticipant`
   - 行为数据：`ParticipantId == 当前被试`
3. **C 端查询一律 `ClearFilter`**（`XyClientDataAccess.ClientQueriesMustClearFilter`），并在同一方法内加业务 Where。
4. 领域策略固化为纯函数 `XyClientDataAccess`（可单测）；外壳 `ClientGateService` / upload·finish 调用 `EnsureOwnBehavioralData`。
5. 排行榜/同意模板/训练任务读路径与写路径同一标准（禁止 GetById 漏 ClearFilter）。

## 不变量

- 身份键不是 CreateUserId。
- ClearFilter 后必须有 UserId/ParticipantId 约束。
- 教师/科研/合规仍须 `Ensure*Access`，不得因学生 All 省略。
- 学生端文案非诊断化。

## 后果

- 主路径可联调；漏写 Where 会越权 → 需契约测试与 CR。
- 种子 `xinyi_student_ready` 需具备 T0 答卷才与 `status=Training` 一致。

## 参考实现

- Domain：`XinYi/Domain/XyClientDataAccess.cs`
- 外壳：`ClientGateService.GetCurrentParticipant` / `EnsureOwnBehavioralData`
- 测试：`XyClientDataAccessTests`
- 种子：`XyTestBaselineScaleResponseSeedData`
