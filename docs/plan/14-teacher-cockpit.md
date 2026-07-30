# 14 教师驾驶舱、风险预警与转介

> 规范来源：`BLUE.MD` §16 B 端教师驾驶舱 / §19 风险预警与转介 / §10B.5 补丁 D（stepped care）。

## 1. 教师首页指标（BLUE §16.1）

本校/本班参与人数、本周训练活跃率、平均完成率、需关注人数、连续未训练人数、本周测评完成率、风险预警待处理数。

班级看板模块：班级概览 / 训练完成热力图 / 训练趋势 / 测评完成率 / 群体压力趋势 / 需关注名单 / 未训练名单 / 转介记录 / 教师周报。

## 2. 学生详情可见性（分权）

- 默认可见：匿名编号、训练完成情况、最近是否活跃、风险等级、系统建议行动、跟进记录。
- 敏感明细（需额外权限）：具体量表得分、情绪日志文本、危机表达、家长或联系方式、研究备注。
- 教师端不承担临床诊断责任；建议行动必须非诊断化："建议普通关怀。" / "建议提醒其完成训练。" / "建议观察一周。" / "建议联系校心理中心进一步评估。" / "建议启动学校既有危机流程。"

## 3. 风险预警来源（多通道并联）

| 来源 | 机制 | 状态 |
| --- | --- | --- |
| 量表得分超阈值 | 规则表 `xy_risk_rule.RuleJson`，策略引擎 `XyRiskRuleEngine`（总分 + 按题条件 AND 组合） | ✅ |
| 得分连续上升 | `XyRiskAssessment.AdjustForUpwardTrend`（连续 3 次上升自动升一级） | ✅ |
| 情绪日志风险词 | 纯函数 `XyEmotionRiskPolicy.Evaluate`：红词表直升红、橙词表直升橙，命中词随预警留痕 | ✅ |
| 训练表现骤降 / 连续未训练 | 教师端 attention/inactive 名单 | ✅ |
| 训练中多次挫败 | `XyEmotionSafetyValve.ShouldInsertBreak` | ✅ |
| AR(1) 情绪惯性（补丁 F） | `XyAffectiveDynamics` 并联，与静态规则取更高等级；不向学生展示 | ✅ |
| 教师人工标记 / 学生主动求助 | 流程入口 | ✅ |

## 4. 预警等级与动作

| 等级 | 含义 | 动作 |
| --- | --- | --- |
| 绿 | 正常 | 无动作 |
| 黄 | 轻度关注 | 系统提醒或休息建议（学生端 `risk_rest` 门控） |
| 橙 | 需要教师查看 | 教师处理 |
| 红 | 需要快速响应 | 启动学校既有危机流程 |

## 5. 处理闭环（战术冻结）

```text
触发预警 → 生成预警记录（`xy_risk_alert`） → 通知心理教师/PI → 查看触发原因
→ 填写处理意见（`risk/handle`） → 是否转介？
   否 → 持续观察 → 设置复查时间（1~90 天强校验）
   是 → 转介心理中心/辅导员/家长（`referral/create`，转介触发强校验）
→ 关闭或继续跟踪（`recheck-reminders` 逾期标记 + 非诊断化建议）
```

- stepped care 分级照护路由（补丁 D）：自助训练 → 教师关注 → 心理中心转介；含不良事件监测（训练后焦虑升高/挫败/睡眠变差记录）与转介协议；转介动作全量审计。
- 数据范围：`EnsureTeacherClassAccess` 显式校验（教师只能访问授权班级），保留在业务方法中显式可读。

## 6. 代码事实锚点

- 端点（12 个，`XyTeacher` 组）：dashboard / class/{id}/summary / class/{id}/risk-list / class/{id}/training-trend / participant/{id}/summary / attention / inactive / risk/handle / referral/create / recheck-reminders / weekly-report 等。
- 前端（7 页）：`views/xinyi-teacher/{dashboard, school-overview, class-board, risk-list, risk-handle, referral-record, weekly-report}/`。
- 盲水印：教师端触及风险名单/答卷数据的视图根节点挂 Canvas 盲水印（`User_ID + IP + 时间戳`，`规范.md` §3.2，`Web/src/utils/watermark.ts`）。
