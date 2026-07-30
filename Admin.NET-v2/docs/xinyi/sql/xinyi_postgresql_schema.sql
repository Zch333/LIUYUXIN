-- 心忆轻训 PostgreSQL MVP DDL
-- 说明：
-- 1. 本文件只定义心忆轻训业务表，不修改 Admin.NET 系统表。
-- 2. SysUser 通过 user_id bigint 逻辑关联，不强制真实外键。
-- 3. 列名按 Admin.NET SqlSugar EnableUnderLine 规则对齐当前 XyEntities.cs。
-- 4. Admin.NET 基类软删除字段为 IsDelete，对应数据库列 is_delete。

CREATE TABLE IF NOT EXISTS xy_school (
    id bigint PRIMARY KEY,
    create_time timestamptz,
    update_time timestamptz,
    create_user_id bigint,
    create_user_name varchar(64),
    update_user_id bigint,
    update_user_name varchar(64),
    is_delete boolean NOT NULL DEFAULT false,
    delete_time timestamptz,
    org_id bigint,
    tenant_id bigint,
    name varchar(128) NOT NULL,
    code varchar(64) NOT NULL,
    contact_name varchar(64),
    contact_phone varchar(32),
    remark varchar(256)
);
COMMENT ON TABLE xy_school IS '心忆轻训学校表';
COMMENT ON COLUMN xy_school.code IS '学校编码，租户内建议唯一';
COMMENT ON COLUMN xy_school.contact_phone IS '联系电话，前端展示需脱敏';
CREATE UNIQUE INDEX IF NOT EXISTS idx_xy_school_code ON xy_school(code) WHERE is_delete = false;

CREATE TABLE IF NOT EXISTS xy_grade (
    id bigint PRIMARY KEY,
    create_time timestamptz,
    update_time timestamptz,
    create_user_id bigint,
    create_user_name varchar(64),
    update_user_id bigint,
    update_user_name varchar(64),
    is_delete boolean NOT NULL DEFAULT false,
    delete_time timestamptz,
    org_id bigint,
    tenant_id bigint,
    school_id bigint NOT NULL,
    name varchar(64) NOT NULL,
    entrance_year integer NOT NULL DEFAULT 0
);
COMMENT ON TABLE xy_grade IS '心忆轻训年级表';
CREATE INDEX IF NOT EXISTS idx_xy_grade_school ON xy_grade(school_id) WHERE is_delete = false;

CREATE TABLE IF NOT EXISTS xy_class (
    id bigint PRIMARY KEY,
    create_time timestamptz,
    update_time timestamptz,
    create_user_id bigint,
    create_user_name varchar(64),
    update_user_id bigint,
    update_user_name varchar(64),
    is_delete boolean NOT NULL DEFAULT false,
    delete_time timestamptz,
    org_id bigint,
    tenant_id bigint,
    school_id bigint NOT NULL,
    grade_id bigint,
    name varchar(64) NOT NULL,
    teacher_user_id bigint,
    advisor_user_id bigint
);
COMMENT ON TABLE xy_class IS '心忆轻训班级表';
CREATE INDEX IF NOT EXISTS idx_xy_class_school_grade ON xy_class(school_id, grade_id) WHERE is_delete = false;

CREATE TABLE IF NOT EXISTS xy_project (
    id bigint PRIMARY KEY,
    create_time timestamptz,
    update_time timestamptz,
    create_user_id bigint,
    create_user_name varchar(64),
    update_user_id bigint,
    update_user_name varchar(64),
    is_delete boolean NOT NULL DEFAULT false,
    delete_time timestamptz,
    org_id bigint,
    tenant_id bigint,
    project_name varchar(128) NOT NULL,
    project_code varchar(64) NOT NULL,
    pi_user_id bigint,
    school_id bigint,
    start_date timestamptz,
    end_date timestamptz,
    sample_target integer NOT NULL DEFAULT 0,
    time_point_config_json jsonb,
    status smallint NOT NULL DEFAULT 0
);
COMMENT ON TABLE xy_project IS '心忆轻训研究项目表';
CREATE UNIQUE INDEX IF NOT EXISTS idx_xy_project_code ON xy_project(project_code) WHERE is_delete = false;

CREATE TABLE IF NOT EXISTS xy_project_member (
    id bigint PRIMARY KEY,
    create_time timestamptz,
    update_time timestamptz,
    create_user_id bigint,
    create_user_name varchar(64),
    update_user_id bigint,
    update_user_name varchar(64),
    is_delete boolean NOT NULL DEFAULT false,
    delete_time timestamptz,
    org_id bigint,
    tenant_id bigint,
    project_id bigint NOT NULL,
    user_id bigint NOT NULL,
    role_code varchar(64)
);
COMMENT ON TABLE xy_project_member IS '项目成员和项目级权限表';
CREATE INDEX IF NOT EXISTS idx_xy_project_member_project ON xy_project_member(project_id, user_id) WHERE is_delete = false;

CREATE TABLE IF NOT EXISTS xy_participant (
    id bigint PRIMARY KEY,
    create_time timestamptz,
    update_time timestamptz,
    create_user_id bigint,
    create_user_name varchar(64),
    update_user_id bigint,
    update_user_name varchar(64),
    is_delete boolean NOT NULL DEFAULT false,
    delete_time timestamptz,
    org_id bigint,
    tenant_id bigint,
    user_id bigint NOT NULL,
    participant_no varchar(64) NOT NULL,
    project_id bigint NOT NULL,
    school_id bigint NOT NULL,
    class_id bigint NOT NULL,
    grade_name varchar(32),
    gender varchar(16),
    age_range varchar(32),
    is_minor boolean NOT NULL DEFAULT true,
    consent_status smallint NOT NULL DEFAULT 0,
    guardian_consent_status smallint NOT NULL DEFAULT 4,
    rct_group_id bigint,
    risk_level smallint NOT NULL DEFAULT 0,
    status smallint NOT NULL DEFAULT 0
);
COMMENT ON TABLE xy_participant IS '被试档案表，敏感字段前端默认脱敏';
COMMENT ON COLUMN xy_participant.participant_no IS '研究被试编号，不直接暴露真实姓名';
CREATE UNIQUE INDEX IF NOT EXISTS idx_xy_participant_user ON xy_participant(user_id) WHERE is_delete = false;
CREATE UNIQUE INDEX IF NOT EXISTS idx_xy_participant_project_no ON xy_participant(project_id, participant_no) WHERE is_delete = false;
CREATE INDEX IF NOT EXISTS idx_xy_participant_class ON xy_participant(class_id) WHERE is_delete = false;

CREATE TABLE IF NOT EXISTS xy_account_batch (
    id bigint PRIMARY KEY,
    create_time timestamptz,
    update_time timestamptz,
    create_user_id bigint,
    create_user_name varchar(64),
    update_user_id bigint,
    update_user_name varchar(64),
    is_delete boolean NOT NULL DEFAULT false,
    delete_time timestamptz,
    org_id bigint,
    tenant_id bigint,
    batch_no varchar(64) NOT NULL,
    project_id bigint NOT NULL,
    school_id bigint NOT NULL,
    total_count integer NOT NULL DEFAULT 0,
    success_count integer NOT NULL DEFAULT 0,
    failed_count integer NOT NULL DEFAULT 0
);
COMMENT ON TABLE xy_account_batch IS '后台统一创建学生账号批次表';

CREATE TABLE IF NOT EXISTS xy_consent_template (
    id bigint PRIMARY KEY,
    create_time timestamptz,
    update_time timestamptz,
    create_user_id bigint,
    create_user_name varchar(64),
    update_user_id bigint,
    update_user_name varchar(64),
    is_delete boolean NOT NULL DEFAULT false,
    delete_time timestamptz,
    org_id bigint,
    tenant_id bigint,
    title varchar(128) NOT NULL,
    version varchar(32) NOT NULL,
    content text NOT NULL,
    is_enabled boolean NOT NULL DEFAULT true
);
COMMENT ON TABLE xy_consent_template IS '知情同意模板表，模板修改应保留旧版本';

CREATE TABLE IF NOT EXISTS xy_consent_record (
    id bigint PRIMARY KEY,
    create_time timestamptz,
    update_time timestamptz,
    create_user_id bigint,
    create_user_name varchar(64),
    update_user_id bigint,
    update_user_name varchar(64),
    is_delete boolean NOT NULL DEFAULT false,
    delete_time timestamptz,
    org_id bigint,
    tenant_id bigint,
    participant_id bigint NOT NULL,
    template_id bigint NOT NULL,
    template_version varchar(32),
    status smallint NOT NULL DEFAULT 1,
    signed_time timestamptz,
    signature_hash varchar(128)
);
COMMENT ON TABLE xy_consent_record IS '知情同意签署记录表';
CREATE INDEX IF NOT EXISTS idx_xy_consent_record_participant ON xy_consent_record(participant_id) WHERE is_delete = false;

CREATE TABLE IF NOT EXISTS xy_guardian_consent (
    id bigint PRIMARY KEY,
    create_time timestamptz,
    update_time timestamptz,
    create_user_id bigint,
    create_user_name varchar(64),
    update_user_id bigint,
    update_user_name varchar(64),
    is_delete boolean NOT NULL DEFAULT false,
    delete_time timestamptz,
    org_id bigint,
    tenant_id bigint,
    participant_id bigint NOT NULL,
    guardian_name varchar(64),
    file_id bigint,
    status smallint NOT NULL DEFAULT 0
);
COMMENT ON TABLE xy_guardian_consent IS '未成年人监护人授权记录表，监护人姓名属于敏感字段';

CREATE TABLE IF NOT EXISTS xy_scale (
    id bigint PRIMARY KEY,
    create_time timestamptz,
    update_time timestamptz,
    create_user_id bigint,
    create_user_name varchar(64),
    update_user_id bigint,
    update_user_name varchar(64),
    is_delete boolean NOT NULL DEFAULT false,
    delete_time timestamptz,
    org_id bigint,
    tenant_id bigint,
    name varchar(128) NOT NULL,
    code varchar(64) NOT NULL,
    version varchar(32),
    scoring_rule_json jsonb,
    is_enabled boolean NOT NULL DEFAULT true
);
COMMENT ON TABLE xy_scale IS '量表定义表，反馈不构成医学诊断';
CREATE INDEX IF NOT EXISTS idx_xy_scale_code ON xy_scale(code) WHERE is_delete = false;

CREATE TABLE IF NOT EXISTS xy_scale_question (
    id bigint PRIMARY KEY,
    create_time timestamptz,
    update_time timestamptz,
    create_user_id bigint,
    create_user_name varchar(64),
    update_user_id bigint,
    update_user_name varchar(64),
    is_delete boolean NOT NULL DEFAULT false,
    delete_time timestamptz,
    org_id bigint,
    tenant_id bigint,
    scale_id bigint NOT NULL,
    sort_no integer NOT NULL DEFAULT 0,
    question_text varchar(512) NOT NULL,
    dimension varchar(64),
    is_reverse_scored boolean NOT NULL DEFAULT false
);
CREATE INDEX IF NOT EXISTS idx_xy_scale_question_scale ON xy_scale_question(scale_id, sort_no) WHERE is_delete = false;

CREATE TABLE IF NOT EXISTS xy_scale_option (
    id bigint PRIMARY KEY,
    create_time timestamptz,
    update_time timestamptz,
    create_user_id bigint,
    create_user_name varchar(64),
    update_user_id bigint,
    update_user_name varchar(64),
    is_delete boolean NOT NULL DEFAULT false,
    delete_time timestamptz,
    org_id bigint,
    tenant_id bigint,
    question_id bigint NOT NULL,
    option_text varchar(256) NOT NULL,
    score numeric(10,2) NOT NULL DEFAULT 0,
    sort_no integer NOT NULL DEFAULT 0
);

CREATE TABLE IF NOT EXISTS xy_scale_response (
    id bigint PRIMARY KEY,
    create_time timestamptz,
    update_time timestamptz,
    create_user_id bigint,
    create_user_name varchar(64),
    update_user_id bigint,
    update_user_name varchar(64),
    is_delete boolean NOT NULL DEFAULT false,
    delete_time timestamptz,
    org_id bigint,
    tenant_id bigint,
    participant_id bigint NOT NULL,
    scale_id bigint NOT NULL,
    time_point smallint NOT NULL,
    total_score numeric(10,2) NOT NULL DEFAULT 0,
    feedback varchar(512),
    submitted_time timestamptz
);
COMMENT ON TABLE xy_scale_response IS '测评提交汇总表，反馈必须非诊断化';
CREATE INDEX IF NOT EXISTS idx_xy_scale_response_participant ON xy_scale_response(participant_id, scale_id, time_point) WHERE is_delete = false;

CREATE TABLE IF NOT EXISTS xy_scale_answer (
    id bigint PRIMARY KEY,
    create_time timestamptz,
    update_time timestamptz,
    create_user_id bigint,
    create_user_name varchar(64),
    update_user_id bigint,
    update_user_name varchar(64),
    is_delete boolean NOT NULL DEFAULT false,
    delete_time timestamptz,
    org_id bigint,
    tenant_id bigint,
    response_id bigint NOT NULL,
    question_id bigint NOT NULL,
    option_id bigint,
    score numeric(10,2) NOT NULL DEFAULT 0
);

CREATE TABLE IF NOT EXISTS xy_training_task (
    id bigint PRIMARY KEY,
    create_time timestamptz,
    update_time timestamptz,
    create_user_id bigint,
    create_user_name varchar(64),
    update_user_id bigint,
    update_user_name varchar(64),
    is_delete boolean NOT NULL DEFAULT false,
    delete_time timestamptz,
    org_id bigint,
    tenant_id bigint,
    name varchar(128) NOT NULL,
    task_type smallint NOT NULL,
    version varchar(32),
    params_json jsonb,
    difficulty_rule_json jsonb,
    is_enabled boolean NOT NULL DEFAULT true
);
COMMENT ON TABLE xy_training_task IS '训练任务配置表，版本必须可追溯';

CREATE TABLE IF NOT EXISTS xy_training_plan (
    id bigint PRIMARY KEY,
    create_time timestamptz,
    update_time timestamptz,
    create_user_id bigint,
    create_user_name varchar(64),
    update_user_id bigint,
    update_user_name varchar(64),
    is_delete boolean NOT NULL DEFAULT false,
    delete_time timestamptz,
    org_id bigint,
    tenant_id bigint,
    name varchar(128) NOT NULL,
    project_id bigint NOT NULL,
    participant_id bigint,
    start_date timestamptz,
    end_date timestamptz,
    is_enabled boolean NOT NULL DEFAULT true
);
CREATE INDEX IF NOT EXISTS idx_xy_training_plan_project ON xy_training_plan(project_id, participant_id) WHERE is_delete = false;

CREATE TABLE IF NOT EXISTS xy_training_plan_item (
    id bigint PRIMARY KEY,
    create_time timestamptz,
    update_time timestamptz,
    create_user_id bigint,
    create_user_name varchar(64),
    update_user_id bigint,
    update_user_name varchar(64),
    is_delete boolean NOT NULL DEFAULT false,
    delete_time timestamptz,
    org_id bigint,
    tenant_id bigint,
    plan_id bigint NOT NULL,
    task_id bigint NOT NULL,
    day_no integer NOT NULL DEFAULT 0,
    sort_no integer NOT NULL DEFAULT 0
);

CREATE TABLE IF NOT EXISTS xy_stimulus_material (
    id bigint PRIMARY KEY,
    create_time timestamptz,
    update_time timestamptz,
    create_user_id bigint,
    create_user_name varchar(64),
    update_user_id bigint,
    update_user_name varchar(64),
    is_delete boolean NOT NULL DEFAULT false,
    delete_time timestamptz,
    org_id bigint,
    tenant_id bigint,
    task_id bigint NOT NULL,
    material_type varchar(64),
    content varchar(512),
    valence varchar(32),
    is_enabled boolean NOT NULL DEFAULT true
);

CREATE TABLE IF NOT EXISTS xy_training_session (
    id bigint PRIMARY KEY,
    create_time timestamptz,
    update_time timestamptz,
    create_user_id bigint,
    create_user_name varchar(64),
    update_user_id bigint,
    update_user_name varchar(64),
    is_delete boolean NOT NULL DEFAULT false,
    delete_time timestamptz,
    org_id bigint,
    tenant_id bigint,
    participant_id bigint NOT NULL,
    project_id bigint NOT NULL,
    task_id bigint NOT NULL,
    task_type smallint NOT NULL,
    start_time timestamptz,
    end_time timestamptz,
    total_trials_count integer NOT NULL DEFAULT 0,
    correct_trials_count integer NOT NULL DEFAULT 0,
    average_reaction_time numeric(18,3) NOT NULL DEFAULT 0,
    device_check_snapshot_json jsonb,
    quality_telemetry_json jsonb,
    status smallint NOT NULL DEFAULT 0
);
CREATE INDEX IF NOT EXISTS idx_xy_training_session_participant ON xy_training_session(participant_id) WHERE is_delete = false;
CREATE INDEX IF NOT EXISTS idx_xy_training_session_task ON xy_training_session(task_id) WHERE is_delete = false;

CREATE TABLE IF NOT EXISTS xy_training_trial (
    id bigint PRIMARY KEY,
    session_id bigint NOT NULL,
    participant_id bigint NOT NULL,
    task_id bigint NOT NULL,
    trial_index integer NOT NULL,
    trial_type varchar(64),
    stimulus_id bigint,
    difficulty_level varchar(32),
    stimulus_type varchar(64),
    stimulus_content varchar(256),
    stimulus_payload_json jsonb,
    scheduled_show_time double precision,
    actual_show_time double precision,
    timing_error_ms double precision,
    response_time double precision,
    reaction_time_ms double precision,
    key_pressed varchar(32),
    is_correct boolean NOT NULL DEFAULT false,
    is_timeout boolean NOT NULL DEFAULT false,
    is_focus_lost boolean NOT NULL DEFAULT false,
    is_visibility_hidden boolean NOT NULL DEFAULT false,
    is_fullscreen_exit boolean NOT NULL DEFAULT false,
    is_long_frame boolean NOT NULL DEFAULT false,
    is_valid_trial boolean NOT NULL DEFAULT true,
    invalid_reason varchar(128)
);
COMMENT ON TABLE xy_training_trial IS '训练 Trial 原始数据表，不做软删除，异常 Trial 只标记不删除';
CREATE UNIQUE INDEX IF NOT EXISTS idx_xy_training_trial_session ON xy_training_trial(session_id, trial_index);
CREATE INDEX IF NOT EXISTS idx_xy_training_trial_participant ON xy_training_trial(participant_id);

CREATE TABLE IF NOT EXISTS xy_training_quality_event (
    id bigint PRIMARY KEY,
    session_id bigint NOT NULL,
    participant_id bigint NOT NULL,
    event_type varchar(64),
    event_time timestamptz,
    payload_json jsonb
);
COMMENT ON TABLE xy_training_quality_event IS '训练质量事件表，不做软删除';

CREATE TABLE IF NOT EXISTS xy_rct_group (
    id bigint PRIMARY KEY,
    create_time timestamptz,
    update_time timestamptz,
    create_user_id bigint,
    create_user_name varchar(64),
    update_user_id bigint,
    update_user_name varchar(64),
    is_delete boolean NOT NULL DEFAULT false,
    delete_time timestamptz,
    org_id bigint,
    tenant_id bigint,
    project_id bigint NOT NULL,
    group_code varchar(32),
    blind_label varchar(32),
    ratio integer NOT NULL DEFAULT 1,
    is_locked boolean NOT NULL DEFAULT false
);
COMMENT ON TABLE xy_rct_group IS 'RCT 组别表，锁定后不可随意修改';

CREATE TABLE IF NOT EXISTS xy_randomization_record (
    id bigint PRIMARY KEY,
    create_time timestamptz,
    update_time timestamptz,
    create_user_id bigint,
    create_user_name varchar(64),
    update_user_id bigint,
    update_user_name varchar(64),
    is_delete boolean NOT NULL DEFAULT false,
    delete_time timestamptz,
    org_id bigint,
    tenant_id bigint,
    project_id bigint NOT NULL,
    participant_id bigint NOT NULL,
    group_id bigint NOT NULL,
    random_seed varchar(64),
    stratify_json jsonb
);
COMMENT ON TABLE xy_randomization_record IS '随机分组记录表，需保留随机种子与分层变量';

CREATE TABLE IF NOT EXISTS xy_control_content (
    id bigint PRIMARY KEY,
    create_time timestamptz,
    update_time timestamptz,
    create_user_id bigint,
    create_user_name varchar(64),
    update_user_id bigint,
    update_user_name varchar(64),
    is_delete boolean NOT NULL DEFAULT false,
    delete_time timestamptz,
    org_id bigint,
    tenant_id bigint,
    project_id bigint NOT NULL,
    title varchar(128),
    content text,
    is_enabled boolean NOT NULL DEFAULT true
);

CREATE TABLE IF NOT EXISTS xy_point_rule (
    id bigint PRIMARY KEY,
    create_time timestamptz,
    update_time timestamptz,
    create_user_id bigint,
    create_user_name varchar(64),
    update_user_id bigint,
    update_user_name varchar(64),
    is_delete boolean NOT NULL DEFAULT false,
    delete_time timestamptz,
    org_id bigint,
    tenant_id bigint,
    code varchar(64),
    name varchar(128),
    points integer NOT NULL DEFAULT 0,
    daily_limit integer NOT NULL DEFAULT 0,
    is_enabled boolean NOT NULL DEFAULT true
);

CREATE TABLE IF NOT EXISTS xy_point_ledger (
    id bigint PRIMARY KEY,
    create_time timestamptz,
    update_time timestamptz,
    create_user_id bigint,
    create_user_name varchar(64),
    update_user_id bigint,
    update_user_name varchar(64),
    is_delete boolean NOT NULL DEFAULT false,
    delete_time timestamptz,
    org_id bigint,
    tenant_id bigint,
    participant_id bigint NOT NULL,
    points integer NOT NULL DEFAULT 0,
    source_type varchar(64),
    source_id bigint
);
CREATE INDEX IF NOT EXISTS idx_xy_point_ledger_participant ON xy_point_ledger(participant_id, create_time) WHERE is_delete = false;

CREATE TABLE IF NOT EXISTS xy_badge (
    id bigint PRIMARY KEY,
    create_time timestamptz,
    update_time timestamptz,
    create_user_id bigint,
    create_user_name varchar(64),
    update_user_id bigint,
    update_user_name varchar(64),
    is_delete boolean NOT NULL DEFAULT false,
    delete_time timestamptz,
    org_id bigint,
    tenant_id bigint,
    name varchar(128),
    rule_json jsonb,
    is_enabled boolean NOT NULL DEFAULT true
);

CREATE TABLE IF NOT EXISTS xy_user_badge (
    id bigint PRIMARY KEY,
    create_time timestamptz,
    update_time timestamptz,
    create_user_id bigint,
    create_user_name varchar(64),
    update_user_id bigint,
    update_user_name varchar(64),
    is_delete boolean NOT NULL DEFAULT false,
    delete_time timestamptz,
    org_id bigint,
    tenant_id bigint,
    participant_id bigint NOT NULL,
    badge_id bigint NOT NULL,
    earned_time timestamptz
);

CREATE TABLE IF NOT EXISTS xy_risk_rule (
    id bigint PRIMARY KEY,
    create_time timestamptz,
    update_time timestamptz,
    create_user_id bigint,
    create_user_name varchar(64),
    update_user_id bigint,
    update_user_name varchar(64),
    is_delete boolean NOT NULL DEFAULT false,
    delete_time timestamptz,
    org_id bigint,
    tenant_id bigint,
    name varchar(128),
    risk_level smallint NOT NULL DEFAULT 0,
    rule_json jsonb,
    is_enabled boolean NOT NULL DEFAULT true
);

CREATE TABLE IF NOT EXISTS xy_risk_alert (
    id bigint PRIMARY KEY,
    create_time timestamptz,
    update_time timestamptz,
    create_user_id bigint,
    create_user_name varchar(64),
    update_user_id bigint,
    update_user_name varchar(64),
    is_delete boolean NOT NULL DEFAULT false,
    delete_time timestamptz,
    org_id bigint,
    tenant_id bigint,
    participant_id bigint NOT NULL,
    rule_id bigint,
    risk_level smallint NOT NULL DEFAULT 0,
    trigger_reason varchar(512),
    status smallint NOT NULL DEFAULT 0,
    trigger_time timestamptz,
    processed_time timestamptz
);
COMMENT ON TABLE xy_risk_alert IS '风险预警处理表，只做提醒与转介留痕，不输出诊断结论';

CREATE TABLE IF NOT EXISTS xy_followup_record (
    id bigint PRIMARY KEY,
    create_time timestamptz,
    update_time timestamptz,
    create_user_id bigint,
    create_user_name varchar(64),
    update_user_id bigint,
    update_user_name varchar(64),
    is_delete boolean NOT NULL DEFAULT false,
    delete_time timestamptz,
    org_id bigint,
    tenant_id bigint,
    alert_id bigint NOT NULL,
    participant_id bigint NOT NULL,
    followup_method integer NOT NULL DEFAULT 0,
    interview_summary text,
    recheck_time timestamptz
);
COMMENT ON TABLE xy_followup_record IS '风险跟进记录表，面谈摘要属于敏感字段';

CREATE TABLE IF NOT EXISTS xy_referral_record (
    id bigint PRIMARY KEY,
    create_time timestamptz,
    update_time timestamptz,
    create_user_id bigint,
    create_user_name varchar(64),
    update_user_id bigint,
    update_user_name varchar(64),
    is_delete boolean NOT NULL DEFAULT false,
    delete_time timestamptz,
    org_id bigint,
    tenant_id bigint,
    participant_id bigint NOT NULL,
    alert_id bigint,
    referral_to varchar(128),
    remark varchar(512)
);

CREATE TABLE IF NOT EXISTS xy_notification (
    id bigint PRIMARY KEY,
    create_time timestamptz,
    update_time timestamptz,
    create_user_id bigint,
    create_user_name varchar(64),
    update_user_id bigint,
    update_user_name varchar(64),
    is_delete boolean NOT NULL DEFAULT false,
    delete_time timestamptz,
    org_id bigint,
    tenant_id bigint,
    user_id bigint NOT NULL,
    title varchar(128),
    content varchar(512),
    is_read boolean NOT NULL DEFAULT false
);

CREATE TABLE IF NOT EXISTS xy_report (
    id bigint PRIMARY KEY,
    create_time timestamptz,
    update_time timestamptz,
    create_user_id bigint,
    create_user_name varchar(64),
    update_user_id bigint,
    update_user_name varchar(64),
    is_delete boolean NOT NULL DEFAULT false,
    delete_time timestamptz,
    org_id bigint,
    tenant_id bigint,
    participant_id bigint NOT NULL,
    project_id bigint,
    report_type varchar(64),
    report_json jsonb
);
COMMENT ON TABLE xy_report IS '个人或项目报告表，内容必须非诊断化';

CREATE TABLE IF NOT EXISTS xy_export_job (
    id bigint PRIMARY KEY,
    create_time timestamptz,
    update_time timestamptz,
    create_user_id bigint,
    create_user_name varchar(64),
    update_user_id bigint,
    update_user_name varchar(64),
    is_delete boolean NOT NULL DEFAULT false,
    delete_time timestamptz,
    org_id bigint,
    tenant_id bigint,
    project_id bigint NOT NULL,
    dataset_type varchar(64),
    apply_reason varchar(512),
    status smallint NOT NULL DEFAULT 0,
    expire_time timestamptz
);
COMMENT ON TABLE xy_export_job IS '导出任务表，导出必须审批并记录用途、申请人、审批人和过期时间';

CREATE TABLE IF NOT EXISTS xy_export_download_log (
    id bigint PRIMARY KEY,
    export_job_id bigint NOT NULL,
    download_user_id bigint NOT NULL,
    download_time timestamptz,
    ip_address varchar(64)
);
COMMENT ON TABLE xy_export_download_log IS '导出下载日志表，不做软删除';

CREATE TABLE IF NOT EXISTS xy_data_request (
    id bigint PRIMARY KEY,
    create_time timestamptz,
    update_time timestamptz,
    create_user_id bigint,
    create_user_name varchar(64),
    update_user_id bigint,
    update_user_name varchar(64),
    is_delete boolean NOT NULL DEFAULT false,
    delete_time timestamptz,
    org_id bigint,
    tenant_id bigint,
    participant_id bigint NOT NULL,
    request_type smallint NOT NULL,
    reason varchar(512),
    status smallint NOT NULL DEFAULT 0
);
COMMENT ON TABLE xy_data_request IS '个人数据导出、删除和退出研究申请表';

CREATE TABLE IF NOT EXISTS xy_data_lock (
    id bigint PRIMARY KEY,
    create_time timestamptz,
    update_time timestamptz,
    create_user_id bigint,
    create_user_name varchar(64),
    update_user_id bigint,
    update_user_name varchar(64),
    is_delete boolean NOT NULL DEFAULT false,
    delete_time timestamptz,
    org_id bigint,
    tenant_id bigint,
    project_id bigint NOT NULL,
    lock_version varchar(64),
    hash_sha256 varchar(128),
    lock_reason varchar(512),
    is_locked boolean NOT NULL DEFAULT true
);
COMMENT ON TABLE xy_data_lock IS '数据锁库表，锁库后原始训练和测评数据不可直接修改';

CREATE TABLE IF NOT EXISTS xy_audit_event (
    id bigint PRIMARY KEY,
    user_id bigint,
    participant_id bigint,
    project_id bigint,
    action varchar(128),
    summary varchar(512),
    payload_json jsonb,
    event_time timestamptz
);
COMMENT ON TABLE xy_audit_event IS '审计事件表，不做软删除，用于审批、导出、风险处理和锁库留痕';
CREATE INDEX IF NOT EXISTS idx_xy_audit_event_action_time ON xy_audit_event(action, event_time);

-- ---------------------------------------------------------------------------
-- HRV 生理记录（V1.1 G2 / BLUE.MD 10A，追加型）
-- ---------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS xy_hrv_record (
    id                 BIGINT PRIMARY KEY,
    participant_id     BIGINT NOT NULL,
    project_id         BIGINT NOT NULL,
    session_id         BIGINT NULL,
    phase              VARCHAR(16) NOT NULL,
    rr_intervals_json  TEXT NULL,
    mean_hr            NUMERIC(10,2) NOT NULL DEFAULT 0,
    sdnn               NUMERIC(10,2) NOT NULL DEFAULT 0,
    rmssd              NUMERIC(10,2) NOT NULL DEFAULT 0,
    pnn50              NUMERIC(10,2) NOT NULL DEFAULT 0,
    artifact_ratio     NUMERIC(6,4) NULL,
    sample_count       INT NOT NULL DEFAULT 0,
    capture_source     VARCHAR(32) NOT NULL,
    device_model       VARCHAR(64) NULL,
    capture_time       TIMESTAMP NOT NULL,
    entered_by_user_id BIGINT NOT NULL,
    note               VARCHAR(256) NULL,
    create_time        TIMESTAMP NULL
);
CREATE INDEX IF NOT EXISTS idx_xy_hrv_participant ON xy_hrv_record (participant_id);
CREATE INDEX IF NOT EXISTS idx_xy_hrv_project ON xy_hrv_record (project_id);
COMMENT ON TABLE xy_hrv_record IS '心忆轻训HRV生理记录表（追加型，WEB手工优先）';
