# 16 管理后台与运营分析

> 规范来源：`BLUE.MD` §18 管理后台 / §24 运营分析。

## 1. 管理后台功能域（BLUE §18）

| 域 | 功能 |
| --- | --- |
| 学校管理 | 新增学校、年级/班级管理、绑定心理教师/班主任、绑定试点项目、上传合作/授权文件、数据展示权限 |
| 账号分配 | 单个/批量创建学生账号、批量初始密码、批量重置、批量启停、批量关联项目/班级、批量生成被试编号、导出账号发放表 |
| 任务配置 | 训练任务、刺激材料、难度规则、反馈动画、积分规则、训练计划、频次、休息规则、异常判定规则 |
| 量表配置 | 题目、选项、分值、维度、反向计分、阈值、时点、版本、启用、强制完成 |
| 内容配置 | 科普文章、帮助中心、项目说明、知情同意模板、隐私政策、通知模板、风险提示文案、训练说明文案 |

## 2. 页面与端点（已落地）

- 管理端 12 页：`views/xinyi-admin/{account, audit, risk-rule, stimulus, consent-template, guardian-consent, content, training-plan, school, grade-class, task, scale}/`（后 4 页 CRUD 已补全：分页/搜索/编辑弹窗/`v-auth`）。
- 端点（`XyAdmin` 组 30 个，`SchoolAppService` + `ParticipantAppService`，类级 `[XyAuthorize(Admin)]`）。
- 界面战术（`规范.md` §2）：序号列替代主键、`el-input-number` 数字字段、`el-switch` 状态字段、外键 `el-select`、表单 `validate` Fail Fast、收窄搜索条件。

## 3. 配置表驱动红线

训练难度规则、积分规则、风险阈值、量表题目均由数据库配置表驱动（`xy_training_task.DifficultyRuleJson` / `xy_point_rule` / `xy_risk_rule.RuleJson` / `xy_scale*`），**禁止硬编码状态流转/阈值到代码**；管理端页面即配置入口。

## 4. 运营分析（BLUE §24）

- C 端指标：登录人数、今日训练人数、首训完成率、单次完成率、平均时长、中断率、7 日留存、12 周完成率、测评完成率、情绪日志完成率、星尘参与率、排行榜查看率。
- 科研指标：入组数、分组平衡、T0~T3 完成率、数据完整率、缺失比例、有效 Trial 比例、训练剂量、对照组阅读完成率、失访率、退出率。
- 教师指标：班级参与/活跃/完成率、需关注人数、风险处理及时率、转介闭环率、周报查看率。
- 运营端 5 页 + 6 端点（`XyOperation` 组，`OperationAppService`，类级 `[XyAuthorize(Operation)]`）：dashboard（含中断率 `interruptionRate`、平均时长 `avgTrainingDurationMinutes`、测评完成率 `scaleCompletionRate`）、retention、badge、ranking（匿名）、growth。

## 5. 审计（管理端视角）

`xy_audit_event` 追加型审计（不物理删除）；管理端 `audit/page` 查询；合规端另有全量审计视图（见 `17-data-api-security.md` §审计清单）。
