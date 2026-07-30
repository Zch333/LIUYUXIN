# 09 HRV 生理数据接入（选配子研究 · 手工填入优先）

> 规范来源：`BLUE.MD` §10A（v2.1 范式反转）。申报书 WP3：随机抽取 20 名被试佩戴 Polar H10 监测 HRV；仅抽样被试开启，不作全部门控。

## 1. 通道决策（战术冻结）

| 优先级 | 通道 | 形态 | 状态 |
| --- | --- | --- | --- |
| **P1（首期唯一）** | WEB 手工填入 | 科研端表单粘贴 RR 间期序列（逗号/空格/换行分隔毫秒数），或直接录入已算好的 MeanHR/SDNN/RMSSD/pNN50；系统纯函数即时复算回显 | ✅ V1.1 落地 |
| P2（兜底） | 文件导入 | Polar Flow / Kubios 导出 `.txt`/`.csv`，前端解析后走同一手工通道 | 规范冻结，可选 |
| P3（远期） | 设备直连 | Web Bluetooth 直连 Polar H10（`0x180D`/`0x2A37`）或原生 App 桥接 | 冻结待排期，**当前不实现** |

手工两种录入形态：
1. **原始 RR 序列**（推荐，可审计）：后端 `XyHrvMetrics` 纯函数复算全部指标落库，`capture_source=manual_rr`。
2. **仅指标**（应急）：直接录入四项时域指标，`rr_intervals_json` 置空，`capture_source=manual_metric`，`artifact_ratio=null`。

## 2. 指标与计算（前后端同构纯函数）

- RR 单位统一**毫秒**（Polar 1/1024s 计数由录入者换算，表单标注单位）。
- 时域指标：`MeanHR`（60000/mean(RR)）、`SDNN`、`RMSSD`、`pNN50`。
- 伪迹剔除：RR <300ms 或 >2000ms、相邻差值 >20% 剔除，记录 `artifact_ratio`。
- **后端 `Domain/XyHrvMetrics.cs` 为归档权威口径**；前端 `training-engine/core/hrv-metrics.ts` 仅录入即时预览。
- 频域指标（HF/LF，重采样+FFT）首期不做（YAGNI），规范预留字段。

## 3. 数据模型与权限

- 表 `xy_hrv_record`（追加型 `EntityBaseId`，不软删不物理删）：`participant_id`、`session_id`（可空，静息基线为空）、`phase`（rest/training）、`rr_intervals_json`、`mean_hr`、`sdnn`、`rmssd`、`pnn50`、`artifact_ratio`（可空）、`sample_count`、`capture_source`、`device_model`（可空）、`capture_time`、`entered_by_user_id`、`note`。
- 权限矩阵：**学生端仅见"已记录/未记录"状态**；教师端不可见；科研端脱敏可见聚合指标；原始 `rr_intervals_json` 仅 `RawResearchData` 角色可导出，走既有导出审批链（`xy_export_job`）。
- 未签署 HRV 附加知情同意的被试：后端 Fail Fast 拒绝录入并审计。
- 每次录入写 `xy_audit_event`（`Action=HrvRecordEntered`，录入人 + 脱敏被试编号）。

## 4. 非诊断化红线

HRV 指标不得向学生输出"自主神经失调/交感张力异常/焦虑水平"等临床结论；学生端仅"本次记录完成，感谢参与"；科研端展示须标注"仅供研究分析，非诊断依据"。

## 5. 代码事实锚点

- 后端：`Domain/XyHrvMetrics.cs` + `ResearchAppService.Hrv.cs`（partial）+ 单测 `XyHrvMetricsTests.cs`。
- 前端：科研端 HRV 录入页 + `core/hrv-metrics.ts` 预览。
