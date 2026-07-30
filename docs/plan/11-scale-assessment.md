# 11 测评中心与时点调度

> 规范来源：`BLUE.MD` §12 测评中心 / §27A G8 时点调度 / §10B.4 心理测量学。

## 1. 测评类型与时点（BLUE §12.1）

| 测评 | 时点 | 作用 |
| --- | --- | --- |
| SAI-C 青少年亚临床焦虑量表 | T0 / T1 / T2 / T3 | 主要结局指标 |
| 2-back 工作记忆测试 | T0 / T2 | 次要结局指标 |
| SWMB-S 训练体验量表 | 阶段后 | 产品迭代与体验评估（16 题四维度，α ≥ 0.85，重测 ≥ 0.78） |
| 每周简版测评 | 每周 | 趋势监测 |
| T1 中测 | 第 6 周 | 阶段效果 |
| T2 后测 | 第 12 周 | 干预效果 |
| T3 随访 | 结束后 4 周 | 维持效果 |
| NASA-TLX | 可选 | 主观负荷评估 |
| MCQ-C 精简元认知量表 | 配置发放 | 补丁 A（见 `10-academic-deepening.md`） |
| CEQ 期望等效 | T0_5（干预第一周末） | 补丁 G |

## 2. 测评流程（战术冻结）

```text
测评说明 → 逐题作答 → 进度条 → 暂存 → 防漏答检查 → 提交 → 非诊断化反馈 → 记录测评版本和时点
```

- 学生端 `scale-center` 真实逐题作答弹窗，全部作答后才可提交（Fail Fast 客户端校验）。
- 量表四层表：`xy_scale` / `xy_scale_question` / `xy_scale_option` / `xy_scale_response` + `xy_scale_answer`；管理端配置题目/选项/分值/维度/反向计分/阈值/时点/版本/启用/强制。

## 3. 测评反馈原则（非诊断化红线，BLUE §12.3）

允许："你已完成本次测评。" / "近期压力感存在波动。" / "建议保持规律训练和休息。" / "如持续不适，可联系学校心理中心。"

禁止："你患有焦虑症。" / "系统诊断你有心理疾病。" / "你必须治疗。" / "你的情况很严重。"

## 4. 时点调度（27A-G8，已落地）

- 纯函数 `XyScaleScheduler` + 配置 `XyScaleScheduleConfig.ParseFromJson(TimePointConfigJson)` 已接线 `ScaleTodo` / `SubmitScale`。
- 周测可重复、阶段时点按训练周推进；项目级 `TimePointConfigJson` 可覆盖默认矩阵（免发版）。
- 锁库后 `scale/submit` 被锁库守卫拦截（见 `15-research-rct.md`）。

## 5. 心理测量学标注（补丁 C，已落地）

- 科研 `ScaleResponsePage` 与导出宽表标注 **α + RCI + MCID**：SD/α 取项目全量样本（与分页无关）；RCI 优先用实测 α。
- 量表元数据支持维度/反向计分；测量不变性分组（中学/大学、男女、T0/T2）在导出层支持，EFA/CFA 离线完成。
- 自编 SWMB-S 流程：访谈生成题库 → 专家 CVI → 小样本预测 → EFA → CFA → 信度 → 聚合/区分效度 → 测量不变性 → 分层常模（文档产物链）。

## 6. 代码事实锚点

- 端点：`client/scale/todo|detail|submit`（Client）；`research/scale/*`（科研分页 + 标注）；`admin/scale/*`（管理配置）。
- 纯函数：`Domain/XyScaleScheduler.cs`、`Domain/XyPsychometrics.cs` + 单测。
- 风险联动：量表提交触发 `XyRiskRuleEngine`（规则表 `xy_risk_rule.RuleJson`，总分 + 按题条件 AND 组合）与上升趋势调整（见 `14-teacher-cockpit.md`）。
