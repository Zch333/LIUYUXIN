# 10 学术深化路线（10B 补丁 A~L）

> 规范来源：`BLUE.MD` §10B 学术深化路线（规范冻结 · 分期落地）。方法论：S-REF/MCT 解释焦虑维持；WMT+ABM 定义干预靶点；EMA/JITAI 捕捉真实波动；CEQ/主动 sham 对照排除期望效应；心理测量学证明量表可靠；SDT 防游戏化反噬；CONSORT-EHEALTH/TIDieR 保证可发表。
>
> **YAGNI 边界**：本节冻结规范与落点，不按优先级未到即实现；触发后按 SDD 规范→计划→实现逐项落地。

## 1. 表述红线（全项目硬约束）

对外统一假设句式："短时高频自适应工作记忆训练，**可能通过**提升注意控制与元认知监控，改善亚临床焦虑学生在学业压力下的认知负荷管理能力；其情绪获益**需经 RCT、主动等效对照、期望效应控制与多时点追踪进一步验证**。"严禁"训练大脑就能治焦虑"的过强因果结论。

## 2. 补丁总览与落地映射（BLUE §10B.1/§10B.8）

| # | 补丁 | 优先级 | V1.1 落地形态 | 状态 |
| --- | --- | --- | --- | --- |
| A | S-REF/MCT/CAS 元认知 | P0 | `XyFeedbackGenerator.MetacognitiveRestructuring` 纯函数 + MCQ-C 精简量表种子（复用量表引擎，无新表） | ✅ 落代码 |
| B | WMT 远迁移 + sham 主动对照 | P0 | `taskType=6` 语义升级为 sham training；分析 near/far transfer、dose-response、responder 分层 | 📋 规范 + 依赖 G6（G6 已落地） |
| C | 心理测量学 | P0 | `Domain/XyPsychometrics`（Cronbach α、Jacobson-Truax RCI、MCID、样本 SD、`AnnotateResponse`）+ 科研 DTO/导出宽表标注（α 取项目全量样本，与分页无关；RCI 优先用实测 α）；EFA/CFA/测量不变性仍离线（R/SPSS 侧） | ✅ 落代码（RCI/α） |
| D | 非诊断化 + 风险分层 + stepped care | P0 | 复用 `XyRiskAssessment` + 非诊断化静态扫描；分级照护路由（自助→教师关注→心理中心转介）+ 不良事件监测 + 转介协议 | 📋 规范（地基已落地） |
| E | ABM 点探测 | P1 | 前端 `tasks/dot-probe/index.ts`（`taskType=7`，复用上报管线，无新表） | ✅ 前端骨架 |
| F | EMA/JITAI/AR(1) 情绪惯性 | P1 | `Domain/XyAffectiveDynamics.cs` 纯函数（ρ、变异性、MSSD、个体内基线偏移）+ 前端同构预览 + `RiskManagement` 并联接线（与静态规则取更高预警等级，不改 `XyRiskAssessment`） | ✅ 落代码 |
| G | CEQ/TEX-Q 期望等效 | P1 | `XyScaleTimePointEnum.T0_5`（干预第一周末）+ CEQ 量表种子（6 题信念/期望二维度）；分析作协变量（ANCOVA/LMM） | ✅ 种子 + 枚举 |
| H | SDT 内驱防御 | P1 | 成长雷达图/稳定性曲线替代积分弹窗；皮肤主题 `ParamsJson` 驱动；排行榜默认关闭或匿名小组；streak repair 恢复训练；星尘衰减与内驱张力——RCT 结束后可一键切"弱外部奖赏" | 📋 规范（呈现层迭代） |
| I | 发展阶段分层 | P1 | 初中/高中/大学低/大学高分层配置词库、负荷、文案、阈值；表驱动 | 📋 规范（配置驱动） |
| J | CONSORT-EHEALTH / TIDieR | P1 | `Domain/XyInterventionReportMeta` 配置驱动默认干预描述 + 导出水印 `#` 元数据行；论文/结项正文为文档产物 | ✅ 落代码（元数据） |
| K | 实施科学 RE-AIM/CFIR/COM-B | P2 | 文档产物（推广评估），不改代码 | ❌ 文档 |
| L | 计算精神病学 | P2 | 数字表型/LGM/GMM/MRT/因果中介，科研包装 | ❌ 科研 |

## 3. 非诊断化子红线（逐补丁）

- 补丁 A：元认知反馈只描述"注意切换/放下无效担忧的能力更稳定"；MCQ-C 得分对外称"元认知信念倾向"；不向学生展示分数结论；文案须过 `XyFeedbackGenerator.IsCompliant` 静态校验。
- 补丁 E：ABM 不向学生解释"威胁注意偏向"机制标签，仅呈现"注意小游戏"；不输出偏向分数。
- 补丁 F：AR(1) 指标仅供教师端/科研端内部分层与研究分析，**不向学生展示 ρ/变异性数值**或"情绪不稳定"结论。
- 补丁 G：CEQ 属研究测量，不向学生反馈任何结论。

## 4. 代码事实锚点

- `Domain/XyPsychometrics.cs`、`Domain/XyInterventionReportMeta.cs`、`Domain/XyAffectiveDynamics.cs` + 对应单测（`Admin.NET.Test/XinYi/Domain/`）。
- 量表种子：MCQ-C、CEQ（`SeedData`）；枚举 `T0_5`（`Shared/Enums.cs`）。
- 科研导出宽表标注 α + RCI + MCID；导出水印含 TIDieR 元数据（见 `15-research-rct.md` / `18-delivery-acceptance.md`）。
- 计划出处：`xinyi_implementation_plan.md` §3.6A.6（补丁 A/E/F/G 完整代码）、§3.12.5（学术深化路线状态表）。
