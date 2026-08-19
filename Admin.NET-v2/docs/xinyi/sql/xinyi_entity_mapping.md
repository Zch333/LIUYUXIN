# 心忆轻训 DDL 与实体映射

> **校验边界（2026-08-19）**：这是设计映射，不证明目标库 schema 已同步；迁移前必须对当前实体、DDL 与真实库做 drift 核对。当前状态见 [`docs/CURRENT-STATUS.md`](../../../../docs/CURRENT-STATUS.md)。

| DDL 表 | C# Entity | 领域归属 | 实体位置 | 说明 |
| --- | --- | --- | --- | --- |
| xy_school | XySchool | 管理配置 | Contexts/SchoolManagement/Entities/XySchool.cs | 学校主数据 |
| xy_grade | XyGrade | 管理配置 | Contexts/SchoolManagement/Entities/XyGrade.cs | 年级主数据 |
| xy_class | XyClass | 管理配置 | Contexts/SchoolManagement/Entities/XyClass.cs | 班级与教师绑定 |
| xy_project | XyProject | 科研 RCT | Contexts/ParticipantManagement/Entities/XyProject.cs | 研究项目 |
| xy_project_member | XyProjectMember | 科研 RCT | Contexts/ParticipantManagement/Entities/XyProjectMember.cs | 项目成员与角色 |
| xy_participant | XyParticipant | 学生/科研 | Contexts/ParticipantManagement/Entities/XyParticipant.cs | 被试档案，关联 Admin.NET SysUser |
| xy_hrv_record | XyHrvRecord | HRV 子研究 | Contexts/ParticipantManagement/Entities/XyHrvRecord.cs | 追加型 RR 间期与 HRV 指标记录 |
| xy_account_batch | XyAccountBatch | 管理配置 | Contexts/ParticipantManagement/Entities/XyAccountBatch.cs | 学生账号批次 |
| xy_consent_template | XyConsentTemplate | 合规 | Shared/Entities/XyConsentTemplate.cs | 知情同意模板版本 |
| xy_consent_record | XyConsentRecord | 合规 | Shared/Entities/XyConsentRecord.cs | 知情同意签署记录 |
| xy_guardian_consent | XyGuardianConsent | 合规 | Shared/Entities/XyGuardianConsent.cs | 未成年人监护授权 |
| xy_scale | XyScale | 测评 | Contexts/ScaleAssessment/Entities/XyScale.cs | 量表定义 |
| xy_scale_question | XyScaleQuestion | 测评 | Contexts/ScaleAssessment/Entities/XyScaleQuestion.cs | 量表题目 |
| xy_scale_option | XyScaleOption | 测评 | Contexts/ScaleAssessment/Entities/XyScaleOption.cs | 量表选项 |
| xy_scale_response | XyScaleResponse | 测评/科研 | Contexts/ScaleAssessment/Entities/XyScaleResponse.cs | 测评提交汇总 |
| xy_scale_answer | XyScaleAnswer | 测评/科研 | Contexts/ScaleAssessment/Entities/XyScaleAnswer.cs | 测评答案明细 |
| xy_training_task | XyTrainingTask | 训练 | Contexts/Training/Entities/XyTrainingTask.cs | 训练任务配置 |
| xy_training_plan | XyTrainingPlan | 训练 | Contexts/Training/Entities/XyTrainingPlan.cs | 训练计划 |
| xy_training_plan_item | XyTrainingPlanItem | 训练 | Contexts/Training/Entities/XyTrainingPlanItem.cs | 训练计划条目 |
| xy_stimulus_material | XyStimulusMaterial | 训练 | Contexts/Training/Entities/XyStimulusMaterial.cs | 刺激材料 |
| xy_training_session | XyTrainingSession | 训练/科研 | Contexts/Training/Entities/XyTrainingSession.cs | 一次训练 Session |
| xy_training_trial | XyTrainingTrial | 训练/科研 | Contexts/Training/Entities/XyTrainingTrial.cs | Trial 原始行为数据，不物理删除 |
| xy_training_quality_event | XyTrainingQualityEvent | 训练/科研 | Contexts/Training/Entities/XyTrainingQualityEvent.cs | 切屏、失焦、长帧等质量事件 |
| xy_rct_group | XyRctGroup | 科研 RCT | Contexts/ParticipantManagement/Entities/XyRctGroup.cs | 分组配置 |
| xy_randomization_record | XyRandomizationRecord | 科研 RCT | Contexts/ParticipantManagement/Entities/XyRandomizationRecord.cs | 随机分组记录 |
| xy_control_content | XyControlContent | 科研 RCT | Contexts/Training/Entities/XyControlContent.cs | 主动对照组内容 |
| xy_point_rule | XyPointRule | 成长/运营 | Contexts/Operation/Entities/XyPointRule.cs | 星尘积分规则 |
| xy_point_ledger | XyPointLedger | 成长/运营 | Contexts/Operation/Entities/XyPointLedger.cs | 积分流水 |
| xy_badge | XyBadge | 成长/运营 | Contexts/Operation/Entities/XyBadge.cs | 勋章定义 |
| xy_user_badge | XyUserBadge | 成长/运营 | Contexts/Operation/Entities/XyUserBadge.cs | 用户勋章 |
| xy_risk_rule | XyRiskRule | 风险 | Contexts/RiskManagement/Entities/XyRiskRule.cs | 风险规则配置 |
| xy_risk_alert | XyRiskAlert | 风险/教师 | Contexts/RiskManagement/Entities/XyRiskAlert.cs | 风险预警 |
| xy_followup_record | XyFollowupRecord | 风险/教师 | Contexts/RiskManagement/Entities/XyFollowupRecord.cs | 跟进记录 |
| xy_referral_record | XyReferralRecord | 风险/教师 | Contexts/RiskManagement/Entities/XyReferralRecord.cs | 转介记录 |
| xy_notification | XyNotification | 通知 | Contexts/Compliance/Entities/XyNotification.cs | 学生/教师通知 |
| xy_report | XyReport | 报告 | Shared/Entities/XyReport.cs | 个人或项目报告 |
| xy_export_job | XyExportJob | 合规/科研 | Contexts/Compliance/Entities/XyExportJob.cs | 导出申请与任务 |
| xy_export_download_log | XyExportDownloadLog | 合规 | Contexts/Compliance/Entities/XyExportDownloadLog.cs | 导出下载日志 |
| xy_data_request | XyDataRequest | 合规/学生 | Contexts/Compliance/Entities/XyDataRequest.cs | 个人数据申请 |
| xy_data_lock | XyDataLock | 科研/合规 | Contexts/Compliance/Entities/XyDataLock.cs | 数据锁库版本 |
| xy_audit_event | XyAuditEvent | 合规 | Contexts/Compliance/Entities/XyAuditEvent.cs | 审计事件，不物理删除 |

> 实体位置均相对于 `Admin.NET.Application/XinYi/` 目录。已冻结的 `XinYi/Entity/XyEntities.legacy.cs` 仅作历史参考，不要在该冻结文件中新增或修改实体。

## 映射原则

- 使用 `[SugarTable]` 与 `[SugarColumn]` 映射，不强制外键。
- 表名和列名遵循 Admin.NET `EnableUnderLine` 约定：实体属性 `ParticipantNo` 映射为 `participant_no`，`CreateUserName` 映射为 `create_user_name`。
- Admin.NET 基类软删除属性为 `IsDelete`，数据库列名使用 `is_delete`；不要误建为 `is_deleted`，否则运行时过滤条件会失效。
- 业务主表优先继承 Admin.NET 既有租户、组织、软删除基类。
- Trial、质量事件、下载日志、审计事件属于原始或合规留痕数据，不做软删除。
- JSON 配置字段在 PostgreSQL DDL 中使用 `jsonb`，应用层仍以字符串 DTO/Entity 字段承载序列化内容。
- 前端接口不应直接返回敏感 Entity，应通过 DTO 或匿名投影脱敏。

## 业务约束

- `xy_participant.user_id` 逻辑关联 Admin.NET `SysUser.Id`，不修改系统用户表结构。
- 所有学生端接口必须先定位当前登录用户对应的 `XyParticipant`，禁止通过前端传入 participantId 查看他人数据。
- 科研导出、数据申请、风险处理、锁库操作必须写入 `xy_audit_event` 或对应业务留痕表。
- `xy_training_trial` 与 `xy_audit_event` 为原始证据表，不应物理删除；异常 Trial 只能通过质量字段标记。
- `xy_hrv_record` 为追加型敏感生理记录，不继承逻辑删除基类；更正、排除和导出必须保留原记录及审计原因。
