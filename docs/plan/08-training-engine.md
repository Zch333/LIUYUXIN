# 08 训练引擎与核心任务

> 规范来源：`BLUE.MD` §10 PC Web 训练引擎 / §10.7 高级质控 / §11 五类核心训练任务 / §27A G1/G3/G6。

## 1. 引擎定位

训练引擎是独立实验运行时（非普通 Vue 页面）：任务加载、刺激呈现、Trial 调度、键盘/鼠标响应、反应时记录、难度调整、切屏检测、全屏管理、中断恢复、本地缓存、数据上传、训练反馈、异常 Trial 标记。

目录（`Web/src/training-engine/`，与 BLUE §10.2 对齐）：

```text
core/      clock scheduler trial-runner adaptive scoring randomizer quality-control
           （V1.1 增补：object-pool calibration hrv-metrics affective-dynamics）
runtime/   fullscreen visibility keyboard pointer audio cache uploader session integrity training-guards
tasks/     nback emotional-stroop spatial-span digit-backward emotion-log control-reading dot-probe
components/ TrainingShell InstructionPanel Countdown FixationCross StimulusStage ResponseHint BreakScreen FeedbackPanel
types/     task session trial response
```

## 2. 精度与计时红线（`规范.md` §3.1 + BLUE §10.6）

- **禁用 `Date.now()` 计时**，全量 `performance.now()`；rAF 调度（`core/scheduler.ts`）。
- 每 Trial 记录计划时间与实际时间；切屏/失焦/卡顿/退全屏标记；异常反应时保留原始值、分析层标记。
- 不声称浏览器计时等同专业实验软件；报告须说明 Web 环境与质控方法。
- Trial 遥测先写 IndexedDB 本地事务缓存，Session 结束后统一打包上报（禁训练中逐条走通用上报函数）。

## 3. Trial 质控字段（14 项，BLUE §10.5）

`scheduled_show_time / actual_show_time / timing_error_ms / response_time / reaction_time_ms / key_pressed / is_correct / is_timeout / is_focus_lost / is_visibility_hidden / is_fullscreen_exit / is_long_frame / is_valid_trial / invalid_reason` —— 实体 `XyTrainingTrial` 已含全部 20 个遥测字段。

Trial 状态机：`INIT→PRELOAD→INSTRUCTION→COUNTDOWN→FIXATION→STIMULUS_ON→RESPONSE_WINDOW→FEEDBACK→INTER_TRIAL_INTERVAL→BREAK_CHECK→NEXT_TRIAL→FINISHED→UPLOADED`。

## 4. 高级质控（V1.1，BLUE §10.7）

| 项 | 战术规范 | 状态 |
| --- | --- | --- |
| 视角校准 | 虚拟银行卡法，见 `07-device-check.md` | ✅ `core/calibration.ts` |
| Web Audio 精确播放 | 数字倒背禁用 `<audio>`；`AudioContext` + 预解码 `AudioBuffer` + `bufferSource.start(time)`；`outputLatency`（回退 `baseLatency`）写入遥测；无音频回退 TTS 标记 `audioMode=tts`，初始化失败切视觉模式标记 `audioMode=visual` | ✅ 串行 await 修复叠音与 AudioContext 泄漏 |
| Trial 防篡改 | `session/start` 下发一次性 `sessionToken`（HKDF 派生会话密钥），前端 Web Crypto 计算 HMAC-SHA256（协议 `xy-trial-hmac-v2`：质控标记+难度折叠）；后端 `UploadSession` 重算验签，**缺签/令牌失效/不匹配全部拒收**并落审计 `TrialIntegrityViolation`（独立连接提交，防事务回滚吞证据）；补传报文沿用原始签名；前端无 Web Crypto 时不降级为空签名 | ✅ v2.11/v2.12 |
| 对象池 Zero-Allocation | INIT 预分配 Trial 对象池（`TrialPool`）+ 批量 `setTrials`；Trial 循环只做属性赋值；目标 GC 0 次、长帧率（>33.3ms）≤ 2% | ✅ 键任务已接；单试次任务用会话级质控 |

## 5. Session 生命周期（v2.12 闭环，战术冻结）

```text
Started → Uploaded → Finished   （前向单向；Interrupted 与逆向覆盖拒绝；重复命令幂等）
```

- `UploadSession`：写入前校验汇总/明细一致性；条件更新争抢 `Started→Uploaded`；重复 Upload 验签后直接返回，**不再删除重写既有 Trial**。
- `FinishSession`：条件更新争抢 `Uploaded→Finished`；仅获胜请求执行星尘/风险/通知副作用（消除并发重复）。
- Session Token TTL 对齐"2h 有效训练 + 24h IndexedDB 补传 + 1h 余量"；IndexedDB 重试按真实阶段保存 `__uploadDone`，合并同页并发重试。
- 孤儿 Session 补偿：`XySessionLifecycle` 纯函数 + `XySessionOrphanWorker`。

## 6. 自适应难度后端下发（27A-G3，已落地）

- `session/start` 由后端下发推荐难度（`XyNBackAdaptive` / `XyDifficultyRecommender` 纯函数），前端不再自行决定正式难度。
- 情绪安全阀 `XyEmotionSafetyValve.ShouldInsertBreak(failures, threshold=5)` 并联接线；触发插入呼吸休息（非诊断化文案）。
- N-back 自适应规则（BLUE §11.1）：连续正确率 ≥80% 上调、≤50% 下调；当日压力指标显著高于近 7 日个人水平时降难度/减情绪刺激；连续挫败插入休息。

## 7. 五类任务 + 两个扩展任务型

| taskType | 任务 | 要点（BLUE §11） |
| --- | --- | --- |
| 1 | N-back 记忆刷新星球 | J=匹配/K=不匹配；初始 2-back，范围 1~4（MVP 到 3）；Trial 20/40/60 可配；呈现 500ms 起；窗口 1500-2500ms；练习+正式模式；正式默认全屏 |
| 2 | 情绪 Stroop 注意力打卡 | 判色不判义；高威胁词不默认开放、材料后台审核、高风险用户自动切中性版、错误反馈不用刺耳音效、结束短呼吸休息 |
| 3 | 空间导航 | 3×3/4×4 网格路径复现；路径长 3-8；间隔 500-800ms；鼠标优先键盘备用 |
| 4 | 数字倒背 | 训练前必须音频检测；失败自动切视觉；防输入法干扰；记录重听/加载失败/播放延迟 |
| 5 | 情绪日志 | Emoji+滑块+可选备注；≤30 秒；可跳过但记录跳过；风险词规则见 `14-teacher-cockpit.md` |
| 6 | ControlReading 主动对照 | 对照组阅读任务全栈（阅读页+停留计时+已读打卡）；Finish 允许 0 Trial；语义升级为 sham cognitive training（同界面/同时长/同反馈低负荷中性刺激），见 `15-research-rct.md` |
| 7 | DotProbe ABM 点探测 | 改良点探测；复用 TrialRunner/计时/质控/上报管线；Trial 附加 `probe_congruent` 进 `ExtJson`；不向学生解释机制标签、不输出偏向分数 |

## 8. 代码事实锚点

- 前端引擎：`training-engine/**`（31 文件）；训练页 `views/xinyi-training/{nback,stroop,spatial-span,digit-backward,emotion-log}/`。
- 后端：`Contexts/Training/Services/ClientAppService.*.cs`（Session start/upload/finish）、`Domain/{XySessionLifecycle?, XyTrialIntegrity, XyAdaptiveEngine, XyDifficultyRecommender}`（见 `xinyi_implementation_plan.md` v2.11/v2.12 清单）。
- 训练计划解析：`Contexts/Training/Services/Internal/ClientTrainingPlanResolver.cs` + `Domain/XyTrainingDayPlan.cs`。
