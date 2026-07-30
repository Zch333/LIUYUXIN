# 心忆轻训 DDL 与实体映射

| DDL 表 | C# Entity | 领域归属 | 实体位置 | 说明 |
| --- | --- | --- | --- | --- |
| xy_school | XySchool | 管理配置 | SchoolManagement/Entities/SchoolEntities.cs | 学校主数据 |
| xy_grade | XyGrade | 管理配置 | SchoolManagement/Entities/SchoolEntities.cs | 年级主数据 |
| xy_class | XyClass | 管理配置 | SchoolManagement/Entities/SchoolEntities.cs | 班级与教师绑定 |
| xy_project | XyProject | 科研 RCT | ParticipantManagement/Entities/ParticipantEntities.cs | 研究项目 |
| xy_project_member | XyProjectMember | 科研 RCT | ParticipantManagement/Entities/ParticipantEntities.cs | 项目成员与角色 |
| xy_participant | XyParticipant | 学生/科研 | ParticipantManagement/Entities/ParticipantEntities.cs | 被试档案，关联 Admin.NET SysUser |
| xy_account_batch | XyAccountBatch | 管理配置 | ParticipantManagement/Entities/ParticipantEntities.cs | 学生账号批次 |
| xy_consent_template | XyConsentTemplate | 合规 | Compliance/Entities/ComplianceEntities.cs | 知情同意模板版本 |
| xy_consent_record | XyConsentRecord | 合规 | Compliance/Entities/ComplianceEntities.cs | 知情同意签署记录 |
| xy_guardian_consent | XyGuardianConsent | 合规 | Compliance/Entities/ComplianceEntities.cs | 未成年人监护授权 |
| xy_scale | XyScale | 测评 | ScaleAssessment/Entities/ScaleEntities.cs | 量表定义 |
| xy_scale_question | XyScaleQuestion | 测评 | ScaleAssessment/Entities/ScaleEntities.cs | 量表题目 |
| xy_scale_option | XyScaleOption | 测评 | ScaleAssessment/Entities/ScaleEntities.cs | 量表选项 |
| xy_scale_response | XyScaleResponse | 测评/科研 | ScaleAssessment/Entities/ScaleEntities.cs | 测评提交汇总 |
| xy_scale_answer | XyScaleAnswer | 测评/科研 | ScaleAssessment/Entities/ScaleEntities.cs | 测评答案明细 |
| xy_training_task | XyTrainingTask | 训练 | Training/Entities/TrainingEntities.cs | 训练任务配置 |
| xy_training_plan | XyTrainingPlan | 训练 | Training/Entities/TrainingEntities.cs | 训练计划 |
| xy_training_plan_item | XyTrainingPlanItem | 训练 | Training/Entities/TrainingEntities.cs | 训练计划条目 |
| xy_stimulus_material | XyStimulusMaterial | 训练 | Training/Entities/TrainingEntities.cs | 刺激材料 |
| xy_training_session | XyTrainingSession | 训练/科研 | Training/Entities/TrainingEntities.cs | 一次训练 Session |
| xy_training_trial | XyTrainingTrial | 训练/科研 | Training/Entities/TrainingEntities.cs | Trial 原始行为数据，不物理删除 |
| xy_training_quality_event | XyTrainingQualityEvent | 训练/科研 | Training/Entities/TrainingEntities.cs | 切屏、失焦、长帧等质量事件 |
| xy_rct_group | XyRctGroup | 科研 RCT | ParticipantManagement/Entities/ParticipantEntities.cs | 分组配置 |
| xy_randomization_record | XyRandomizationRecord | 科研 RCT | ParticipantManagement/Entities/ParticipantEntities.cs | 随机分组记录 |
| xy_control_content | XyControlContent | 科研 RCT | ParticipantManagement/Entities/ParticipantEntities.cs | 主动对照组内容 |
| xy_point_rule | XyPointRule | 成长/运营 | Operation/Entities/OperationEntities.cs | 星尘积分规则 |
| xy_point_ledger | XyPointLedger | 成长/运营 | Operation/Entities/OperationEntities.cs | 积分流水 |
| xy_badge | XyBadge | 成长/运营 | Operation/Entities/OperationEntities.cs | 勋章定义 |
| xy_user_badge | XyUserBadge | 成长/运营 | Operation/Entities/OperationEntities.cs | 用户勋章 |
| xy_risk_rule | XyRiskRule | 风险 | RiskManagement/Entities/RiskEntities.cs | 风险规则配置 |
| xy_risk_alert | XyRiskAlert | 风险/教师 | RiskManagement/Entities/RiskEntities.cs | 风险预警 |
| xy_followup_record | XyFollowupRecord | 风险/教师 | RiskManagement/Entities/RiskEntities.cs | 跟进记录 |
| xy_referral_record | XyReferralRecord | 风险/教师 | RiskManagement/Entities/RiskEntities.cs | 转介记录 |
| xy_notification | XyNotification | 通知 | Shared/CrossCuttingEntities.cs | 学生/教师通知 |
| xy_report | XyReport | 报告 | Shared/CrossCuttingEntities.cs | 个人或项目报告 |
| xy_export_job | XyExportJob | 合规/科研 | Compliance/Entities/ComplianceEntities.cs | 导出申请与任务 |
| xy_export_download_log | XyExportDownloadLog | 合规 | Compliance/Entities/ComplianceEntities.cs | 导出下载日志 |
| xy_data_request | XyDataRequest | 合规/学生 | Compliance/Entities/ComplianceEntities.cs | 个人数据申请 |
| xy_data_lock | XyDataLock | 科研/合规 | Compliance/Entities/ComplianceEntities.cs | 数据锁库版本 |
| xy_audit_event | XyAuditEvent | 合规 | Shared/CrossCuttingEntities.cs | 审计事件，不物理删除 |

> 实体位置均相对于 `Admin.NET.Application/XinYi/Contexts/` 目录。已冻结的 `XinYi/Entity/XyEntities.cs` 仅作历史参考，不要在此文件中新增或修改实体。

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
