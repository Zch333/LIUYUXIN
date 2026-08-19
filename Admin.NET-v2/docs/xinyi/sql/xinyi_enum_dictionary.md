# 心忆轻训枚举字典

> 本文件与 `xinyi_postgresql_schema.sql`、后端 `Admin.NET.Application/XinYi/Shared/Enums.cs` 对齐。枚举字段在 PostgreSQL 中以 `smallint` / `integer` 保存，前端只展示业务文案，不展示原始数字。
> **校验边界（2026-08-19）**：枚举表述须在变更前对当前代码、DDL 与真实库逐项复核；本文件不证明目标环境已迁移。当前状态见 [`docs/CURRENT-STATUS.md`](../../../../docs/CURRENT-STATUS.md)。

## 账号与被试

| 枚举 | 值 | 含义 | 说明 |
| --- | --- | --- | --- |
| XyAccountStatusEnum | 0 | 待首次登录 | 后台创建学生账号后的初始状态 |
| XyAccountStatusEnum | 1 | 正常 | 可登录并按计划训练 |
| XyAccountStatusEnum | 2 | 禁用 | 管理端暂停账号访问 |
| XyAccountStatusEnum | 3 | 锁定 | 风险、合规或安全原因临时锁定 |
| XyParticipantStatusEnum | 0 | 待首次登录 | 已建档但未登录 |
| XyParticipantStatusEnum | 1 | 待知情同意 | 未完成知情同意，不得训练 |
| XyParticipantStatusEnum | 2 | 待基线测评 | 未完成 T0 |
| XyParticipantStatusEnum | 3 | 训练中 | 正常训练周期 |
| XyParticipantStatusEnum | 4 | 暂停训练 | 风险休息建议或管理暂停 |
| XyParticipantStatusEnum | 5 | 已退出 | 主动退出研究 |
| XyParticipantStatusEnum | 6 | 已失访 | 科研端标记失访 |
| XyParticipantStatusEnum | 7 | 已完成 | 项目或训练阶段完成 |
| XyParticipantStatusEnum | 8 | 已冻结 | 数据或账号冻结 |

## 知情同意与项目

| 枚举 | 值 | 含义 | 说明 |
| --- | --- | --- | --- |
| XyConsentStatusEnum | 0 | 未签署 | 不允许进入正式训练 |
| XyConsentStatusEnum | 1 | 已签署 | 可进入后续流程 |
| XyConsentStatusEnum | 2 | 已撤回 | 需按退出流程处理 |
| XyConsentStatusEnum | 3 | 版本过期 | 模板升级后需重新确认 |
| XyConsentStatusEnum | 4 | 未成年人待家长同意 | 需监护人授权，DDL 默认值即此状态 |
| XyConsentStatusEnum | 5 | 管理员确认线下授权 | 学校或项目管理员录入 |
| XyGuardianConsentStatusEnum | 0 | 未授权 | 未成年人禁止正式训练 |
| XyGuardianConsentStatusEnum | 1 | 已授权 | 监护人授权完成 |
| XyGuardianConsentStatusEnum | 2 | 已撤回 | 需暂停并留痕 |
| XyProjectStatusEnum | 0 | 待审核 | 项目创建后待确认 |
| XyProjectStatusEnum | 1 | 已通过 | 可入组和配置计划 |
| XyProjectStatusEnum | 2 | 已拒绝 | 不进入执行 |
| XyProjectStatusEnum | 3 | 处理中 | 正在试点或执行 |
| XyProjectStatusEnum | 4 | 已完成 | 项目结束 |
| XyProjectStatusEnum | 5 | 已关闭 | 管理关闭 |

## 训练、测评与 RCT

| 枚举 | 值 | 含义 | 说明 |
| --- | --- | --- | --- |
| XyTaskTypeEnum | 1 | N-back | 记忆刷新训练 |
| XyTaskTypeEnum | 2 | 情绪 Stroop | 颜色判断训练 |
| XyTaskTypeEnum | 3 | 空间导航 | 3x3 路径复现 MVP |
| XyTaskTypeEnum | 4 | 数字倒背 | 视觉数字倒序输入 MVP |
| XyTaskTypeEnum | 5 | 情绪日志 | 低负荷记录 |
| XyTaskTypeEnum | 6 | 主动对照阅读 | RCT 对照内容 |
| XyTaskTypeEnum | 7 | ABM 点探测 | 注意偏向修正训练 |
| XyTrainingCompletionStatusEnum | 0 | 已开始 | Session 已创建 |
| XyTrainingCompletionStatusEnum | 1 | 已上传 | Session/Trial 已上传 |
| XyTrainingCompletionStatusEnum | 2 | 已完成 | 已完成训练闭环 |
| XyTrainingCompletionStatusEnum | 3 | 已中断 | 异常退出或未完成 |
| XySessionStatusEnum | 0 | 已开始 | Session 已创建 |
| XySessionStatusEnum | 1 | 已上传 | Session/Trial 已上传 |
| XySessionStatusEnum | 2 | 已完成 | 已完成训练闭环 |
| XySessionStatusEnum | 3 | 已中断 | 异常退出或未完成 |
| XyScaleTimePointEnum | 0 | T0 | 基线测评 |
| XyScaleTimePointEnum | 1 | Weekly | 周测 |
| XyScaleTimePointEnum | 2 | T1 | 中测 |
| XyScaleTimePointEnum | 3 | T2 | 后测 |
| XyScaleTimePointEnum | 4 | T3 | 随访 |
| XyScaleTimePointEnum | 5 | Feedback | 训练体验反馈 |
| XyScaleTimePointEnum | 6 | T0.5 | 干预第一周末 CEQ 期望可信度测量 |
| XyRctGroupTypeEnum | 1 | 训练组 | 接收训练任务 |
| XyRctGroupTypeEnum | 2 | 主动对照组 | 接收对照内容 |
| XyRctGroupTypeEnum | 3 | 等待名单 | 暂不进入训练 |
| XyRandomizationStatusEnum | 0 | 待分组 | 尚未随机 |
| XyRandomizationStatusEnum | 1 | 已分组 | 已生成记录 |
| XyRandomizationStatusEnum | 2 | 已锁定 | 分组不可直接修改 |

## 风险、数据申请与审计

| 枚举 | 值 | 含义 | 说明 |
| --- | --- | --- | --- |
| XyRiskLevelEnum | 0 | 绿色 | 常规训练 |
| XyRiskLevelEnum | 1 | 黄色 | 需要关注 |
| XyRiskLevelEnum | 2 | 橙色 | 建议教师复核 |
| XyRiskLevelEnum | 3 | 红色 | 触发风险处理流程 |
| XyRiskAlertStatusEnum | 0 | 待处理 | 尚未跟进 |
| XyRiskAlertStatusEnum | 1 | 已处理 | 已有处理记录 |
| XyRiskAlertStatusEnum | 2 | 已转介 | 已创建转介记录 |
| XyRiskAlertStatusEnum | 3 | 已关闭 | 风险单关闭 |
| XyDataRequestTypeEnum | 1 | 导出个人数据 | 必须审批 |
| XyDataRequestTypeEnum | 2 | 删除个人数据 | 必须审批并留痕 |
| XyDataRequestTypeEnum | 3 | 退出研究 | 必须处理研究状态 |
| XyDataRequestStatusEnum | 0 | 待审核 | 等待合规端审批 |
| XyDataRequestStatusEnum | 1 | 已通过 | 可进入执行 |
| XyDataRequestStatusEnum | 2 | 已拒绝 | 保留原因 |
| XyDataRequestStatusEnum | 3 | 处理中 | 申请正在执行 |
| XyDataRequestStatusEnum | 4 | 已完成 | 执行完毕 |
| XyDataRequestStatusEnum | 5 | 已关闭 | 终态关闭 |
| XyExportJobStatusEnum | 0 | 待审核 | 导出未批准 |
| XyExportJobStatusEnum | 1 | 已通过 | 可生成或下载 |
| XyExportJobStatusEnum | 2 | 已拒绝 | 不允许下载 |
| XyExportJobStatusEnum | 3 | 处理中 | 导出任务执行中 |
| XyExportJobStatusEnum | 4 | 已完成 | 导出完成 |
| XyExportJobStatusEnum | 5 | 已关闭 | 终态关闭 |
| XyExportDownloadStatusEnum | 0 | 已开始 | 服务端已建立下载追踪流，等待传输终结 |
| XyExportDownloadStatusEnum | 1 | 已完成 | 下载流读到 EOF 并正常关闭 |
| XyExportDownloadStatusEnum | 2 | 已中止 | 未读到 EOF 即关闭，表示断连、取消或传输中断 |
| XyDataLockStatusEnum | 0 | 未锁定 | 原始数据可按流程修正 |
| XyDataLockStatusEnum | 1 | 已锁定 | 原始数据不可直接修改 |
| XyDataLockStatusEnum | 2 | 已解锁 | 必须有审批或审计 |
| XyAuditEventTypeEnum | 1 | 账号 | 账号创建、禁用、重置 |
| XyAuditEventTypeEnum | 2 | 训练 | Session、Trial、质量事件 |
| XyAuditEventTypeEnum | 3 | 测评 | 量表提交与查看 |
| XyAuditEventTypeEnum | 4 | 风险 | 预警、跟进、转介 |
| XyAuditEventTypeEnum | 5 | 数据 | 申请、导出、下载、锁库 |

## 通用审核状态（运行时复用）

> 实施计划指出，导出审批、数据申请审批、锁库解锁审批等流程在运行时统一使用 `XyReviewStatusEnum`，而非为每个场景定义专用审批枚举。DDL 中的 `status smallint` 列存储的值以此枚举为准。

| 枚举 | 值 | 含义 | 说明 |
| --- | --- | --- | --- |
| XyReviewStatusEnum | 0 | 待审核 | 等待审批人处理 |
| XyReviewStatusEnum | 1 | 已通过 | 审批通过，可执行 |
| XyReviewStatusEnum | 2 | 已拒绝 | 审批拒绝，保留原因 |
| XyReviewStatusEnum | 3 | 处理中 | 已通过且正在执行 |
| XyReviewStatusEnum | 4 | 已完成 | 执行完毕 |
| XyReviewStatusEnum | 5 | 已关闭 | 终态关闭 |

心理安全约束：所有风险枚举仅用于训练反馈、研究观察、休息建议和学校心理中心转介流程，不作为医学诊断。
