# 15 科研 RCT 管理与数据锁库

> 规范来源：`BLUE.MD` §17 科研 RCT 管理 / §10B.3 补丁 B（sham 对照）。

## 1. 研究项目与被试管理

- 项目字段：名称、编号、PI、负责人、学校、周期、样本目标、纳入/排除标准、干预周期、测评时点、伦理批件、数据留存策略、状态（`xy_project` + `xy_project_member`）。
- 被试字段：被试编号、账号 ID、学校/班级/年级、性别/年龄段、是否未成年、知情同意/家长授权状态、入组/分组/干预/退出状态、风险等级。
- **PII 隔离**：科研端 SQL 禁止 Left Join `SysUser` 拉取真实姓名/手机号；仅以 `ParticipantNo` 流转；`XyResearchParticipantOutput` 带 `IsMasked` 脱敏标记。

## 2. RCT 分组（战术冻结）

```text
设定项目 → 设定分组比例 → 设定分层变量 → 导入符合纳排被试
→ 生成随机序列 → 分配干预组/对照组 → 锁定分组 → 记录随机种子和操作者
```

- 随机化：纯函数 `XyHash.DeterministicSeed`（SHA-256 派生，跨进程可复现）+ 按 `Ratio` 加权序列；分层变量由 `XyStratify.GroupByStrata` 分组，分层快照写入 `StratifyJson`（`XyRctRandomizeInput.StratifyVariables` 输入，前端多选 UI）。
- 100 人区组随机化（block size = 4，BLUE §26 阶段 3）；`rct/lock` 空组校验；平衡报告 `rct/balance-report`。
- 表：`xy_rct_group` / `xy_randomization_record`（含随机种子、分层 JSON）。

## 3. 主动对照组（补丁 B：sham cognitive training）

- 对照组不应空白：科普文章、等时长阅读任务、阅读确认、每周简版测评、与干预组相近接触频率（`xy_control_content`）。
- **语义升级**：从"阅读文章"升级为 sham cognitive training——相同界面、相同时长、相同积分反馈的低负荷中性刺激训练（缺核心机制剂量），`taskType=6` ControlReading 全栈已落地（阅读页 + 停留计时 + 已读打卡；Finish 允许 0 Trial）。
- 分析口径：near/far transfer、dose-response、responder analysis（高/低/无响应）。

## 4. 数据锁库（写保护战术红线）

```text
数据完整率检查 → 异常 Trial 标记 → 缺失数据标记 → 研究负责人确认 → PI 审批
→ 生成锁库版本 → 生成 SHA-256 哈希摘要 → 后续分析基于锁库版本
```

- 锁库后：原始数据不可改；解锁必须审批并记录原因；**所有导出必须关联锁库版本**。
- **写路径强制拦截**：`XyDataLockGuard.DecideWriteAccess` 决策记录；`EnsureProjectWritable` 在学生端 `session/start|upload|finish`、`scale/submit`、`data-request` 与科研端全部写路径前置拦截并落 `xy_audit_event`（已落地）。
- 锁库/解锁动作写审计（`XyAuditEventTypeEnum`）；合规端 `data-lock/page` 可查。
- 表：`xy_data_lock`（状态 `XyDataLockStatusEnum`）。

## 5. 数据完整性与 HRV 子研究

- `research/data-integrity`：完整率、异常 Trial、缺失标记报表。
- HRV：抽样被试录入（见 `09-hrv.md`）；原始 RR 序列仅 `RawResearchData` 角色可导出，走审批链。
- 导出：`research/export/apply` → 合规审批 → `XyExportJobWorker` 生成 CSV（含 α/RCI/MCID 标注、TIDieR 元数据水印行，见 `18-delivery-acceptance.md`）。

## 6. 代码事实锚点

- 端点（27 个，`XyResearch` 组，`ResearchAppService` 混合角色方法级标注：查询=Research / 写操作=ResearchManager）。
- 前端（9 页）：`views/xinyi-research/{project, participant, rct, control-content, training-data, trial-data, scale-data, data-lock, export}/`。
- 纯函数：`XyHash` / `XyStratify` / `XyDataLockGuard`（`Domain/XyDomain.cs`）；单测覆盖锁库/分层/哈希。
