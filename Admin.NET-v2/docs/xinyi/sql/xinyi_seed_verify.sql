-- 心忆轻训试点库种子验收（PostgreSQL）
-- 用法：psql 或任意客户端连接后执行。
--
-- 命名事实（本试点库 EnableUnderLine=false）：
--   系统表：sysrole / sysuser / sysuserrole / sysmenu / sysconfig（无下划线、小写）
--   业务表：xy_*（有下划线）
-- 列名：多为小写无下划线（code、account、userid、tasktype）

-- ========== 1. 角色（期望 ≥ 12） ==========
SELECT code, name
FROM sysrole
WHERE code LIKE 'xinyi_%'
ORDER BY code;

SELECT COUNT(*) AS xinyi_role_count
FROM sysrole
WHERE code LIKE 'xinyi_%';

-- ========== 2. 测试账号（期望 14 左右） ==========
SELECT id, account, realname, phone
FROM sysuser
WHERE account LIKE 'xinyi_%'
ORDER BY account;

-- ========== 3. 用户-角色绑定 ==========
SELECT u.account, r.code AS role_code
FROM sysuserrole ur
JOIN sysuser u ON u.id = ur.userid
JOIN sysrole r ON r.id = ur.roleid
WHERE u.account LIKE 'xinyi_%'
ORDER BY u.account, r.code;

-- ========== 4. 心忆菜单 ==========
SELECT COUNT(*) AS xinyi_menu_count
FROM sysmenu
WHERE path LIKE '%xinyi%' OR name LIKE '%xinyi%' OR permission LIKE 'xinyi:%';

-- ========== 5. 试点业务主数据 ==========
SELECT COUNT(*) AS school_cnt FROM xy_school;
SELECT COUNT(*) AS class_cnt FROM xy_class;
SELECT COUNT(*) AS project_cnt FROM xy_project;
SELECT id, name, tasktype FROM xy_training_task WHERE COALESCE(isdelete, false) = false ORDER BY tasktype, id;
-- 期望 tasktype 覆盖 1..7（含对照阅读=6、点探测=7）
SELECT COUNT(*) AS point_rule_cnt FROM xy_point_rule;
SELECT COUNT(*) AS control_content_cnt FROM xy_control_content WHERE COALESCE(isdelete, false) = false;
SELECT COUNT(*) AS participant_cnt FROM xy_participant;
SELECT COUNT(*) AS scale_cnt FROM xy_scale;

-- ========== 6. 被试就绪态抽查 ==========
SELECT id, participantno, status, userid, projectid, classid
FROM xy_participant
ORDER BY id
LIMIT 20;

-- ========== 7. 缺口速判（人工看结果） ==========
-- roles < 12              → 开 EnableInitSeed 重启
-- tasktype 缺 6/7         → 补 XyPilotTrainingTaskSeedData 对应 Id
-- control_content_cnt=0   → 补 XyPilotControlContentSeedData
-- sys_captcha=True 且要跑 HTTP IT → 试点可临时 False（勿用于生产）
SELECT code, value FROM sysconfig WHERE code IN ('sys_captcha', 'sys_password');
