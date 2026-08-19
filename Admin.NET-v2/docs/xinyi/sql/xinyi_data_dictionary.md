# 心忆轻训数据字典

> 本字典覆盖 `xinyi_postgresql_schema.sql` 中 41 张业务表。敏感字段默认不在列表页明文展示，导出必须走审批。
> **校验边界（2026-08-19）**：这是设计映射，不证明目标库 schema 已同步；迁移前必须对当前实体、DDL 与真实库做 drift 核对。当前状态见 [`docs/CURRENT-STATUS.md`](../../../../docs/CURRENT-STATUS.md)。

## 表清单

| 表 | 领域 | 中文名 | 核心用途 | 敏感/合规说明 |
| --- | --- | --- | --- | --- |
| xy_school | 学校组织 | 学校 | 学校主数据 | 学校联系人和电话需脱敏 |
| xy_grade | 学校组织 | 年级 | 学校年级 | 与班级、被试组合后可识别群体 |
| xy_class | 学校组织 | 班级 | 班级与教师绑定 | 教师只能访问授权班级 |
| xy_project | 科研项目 | 研究项目 | RCT 项目配置 | 项目成员按角色授权 |
| xy_project_member | 科研项目 | 项目成员 | 项目访问边界 | 决定研究人员可见范围 |
| xy_participant | 被试档案 | 被试档案 | 学生账号与研究身份 | 被试编号、学校班级、风险等级敏感，默认脱敏 |
| xy_hrv_record | HRV 子研究 | HRV 生理记录 | WEB 手工录入 RR 间期与派生指标，追加型留痕 | RR 序列、设备、采集时间和操作者均为敏感科研数据，只限授权项目成员并走审批导出 |
| xy_account_batch | 账号分配 | 账号批次 | 后台统一建号 | 初始密码不得明文持久展示 |
| xy_consent_template | 知情同意 | 知情同意模板 | 模板版本化 | 修改保留旧版本 |
| xy_consent_record | 知情同意 | 知情同意记录 | 签署留痕 | 签名哈希、签署时间为合规证据 |
| xy_guardian_consent | 监护授权 | 监护授权 | 未成年人授权 | 监护人姓名、文件 ID 敏感 |
| xy_scale | 测评 | 量表 | 量表定义 | 版本需可追溯 |
| xy_scale_question | 测评 | 量表题目 | 题目定义 | 不直接诊断化展示 |
| xy_scale_option | 测评 | 量表选项 | 计分选项 | 分值仅授权人员查看 |
| xy_scale_response | 测评 | 测评响应 | 测评汇总 | 总分和反馈敏感，反馈非诊断化 |
| xy_scale_answer | 测评 | 测评答案 | 答案明细 | 默认对教师和数据分析员脱敏 |
| xy_training_task | 训练 | 训练任务 | 训练参数 | 版本和规则需保留 |
| xy_training_plan | 训练 | 训练计划 | 项目或个人计划 | 学生不可自行修改 |
| xy_training_plan_item | 训练 | 计划条目 | 每日任务编排 | 免发版调整训练顺序 |
| xy_stimulus_material | 训练 | 刺激材料 | 训练刺激内容 | 压力词等材料需风险降级策略 |
| xy_training_session | 训练 | 训练 Session | 一次训练汇总 | 可用于科研分析和成长反馈 |
| xy_training_trial | 训练 | Trial 原始数据 | 行为数据明细 | 原始数据不物理删除，异常只标记 |
| xy_training_quality_event | 训练质量 | 质量事件 | 切屏、失焦、长帧 | 作为 Trial 有效性判断依据 |
| xy_rct_group | RCT | RCT 组别 | 研究分组 | 锁定后不可直接修改 |
| xy_randomization_record | RCT | 随机记录 | 分组留痕 | 随机种子和分层变量需保留 |
| xy_control_content | RCT | 对照内容 | 主动对照组内容 | 内容版本需可追溯 |
| xy_point_rule | 运营 | 积分规则 | 星尘规则 | 可配置，不硬编码 |
| xy_point_ledger | 运营 | 积分流水 | 成长激励 | 可展示汇总，明细按本人可见 |
| xy_badge | 运营 | 勋章 | 勋章定义 | 规则配置化 |
| xy_user_badge | 运营 | 用户勋章 | 勋章获得记录 | 学生本人可见 |
| xy_risk_rule | 风险 | 风险规则 | 风险触发规则 | 仅提醒和转介，不做诊断 |
| xy_risk_alert | 风险 | 风险预警 | 风险单 | 必须处理留痕 |
| xy_followup_record | 风险 | 跟进记录 | 教师处理记录 | 含访谈摘要，敏感 |
| xy_referral_record | 风险 | 转介记录 | 转介留痕 | 仅授权角色可见 |
| xy_notification | 通知 | 通知 | 系统通知 | 不发送诊断化内容 |
| xy_report | 报告 | 报告 | 个人/项目报告 | 非诊断化，敏感展示脱敏 |
| xy_export_job | 导出 | 导出任务 | 科研/合规导出 | 必须审批并设置过期时间 |
| xy_export_download_log | 导出 | 下载日志 | 导出下载审计 | 记录下载人、时间、IP |
| xy_data_request | 个人数据 | 数据申请 | 导出/删除/退出申请 | 学生本人发起，合规审批 |
| xy_data_lock | 锁库 | 数据锁库 | 科研锁库版本 | 锁库后原始数据不可直接改 |
| xy_audit_event | 审计 | 审计事件 | 操作留痕 | 不物理删除 |

## 数据保护规则

- 学生只能访问自己的 `participant_id` 关联数据。
- 教师只能访问授权学校、年级、班级范围内的汇总数据，默认不能查看敏感量表明细。
- 数据分析员默认使用脱敏数据；导出必须走审批。
- `xy_training_trial`、`xy_training_quality_event`、`xy_hrv_record`、`xy_export_download_log`、`xy_audit_event` 不做软删除；HRV 记录为追加型科研证据。
- 数据锁库后，原始训练 Trial、测评答案、随机分组记录不可直接修改；解锁或修正必须形成审计事件。
- 学生端反馈必须包含"仅用于训练反馈和研究观察，不构成医学诊断"的语义。
