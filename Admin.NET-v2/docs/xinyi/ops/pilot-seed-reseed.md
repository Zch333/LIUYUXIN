# 试点库种子补种手册

> 适用：测试/试点 PostgreSQL（默认 `10.11.186.154:5432` / 库名以 `Admin.NET.Web.Entry/Configuration/Database.json` 为准）。  
> 目标：已有库在**新增角色/菜单/任务/量表种子后**能补齐缺失行，而不清空业务数据。

## 0. 前置事实

| 项 | 代码事实 |
|---|---|
| 自动建表 | `TableSettings.EnableInitTable`（Web.Entry `Database.json`） |
| 自动种子 | `SeedSettings.EnableInitSeed` |
| 增量种子 | `EnableIncreSeed`（默认 `false`；全量幂等种子靠固定 Id） |
| 心忆业务表 | `xy_*`，DDL 见 `docs/xinyi/sql/xinyi_postgresql_schema.sql` |
| 角色种子 | `XinYi/SeedData/XySysRoleSeedData`（12 角色，固定雪花 Id） |
| 菜单/角色菜单 | `SysMenuSeedData` / `XySysRoleMenuSeedData` |
| 试点业务 | `XyPilotSeedData`（学校/班级/项目/任务/量表/积分规则…） |
| 测试账号 | `XyTestUserSeedData` 等（`[IgnoreUpdateSeed]`：**已存在用户不会改密码**） |
| 默认密码 | 系统配置 `sys_password` 种子值：`Admin.NET++010101` |

**幂等原则**：种子行使用固定 Id；SqlSugar 初始化按 Id 插入缺失行。  
**不要**在试点库已有真实被试数据时 `DROP SCHEMA` / 清空 `xy_training_*`。

---

## 1. 推荐补种流程（不毁业务数据）

### 1.1 备份（必做）

```bash
# 示例：按环境改连接串
pg_dump -h 10.11.186.154 -p 5432 -U postgres -d xinyi -F c -f xinyi_backup_$(date +%Y%m%d).dump
```

### 1.2 表结构缺口（仅当缺新表/列）

1. 对比 `docs/xinyi/sql/xinyi_postgresql_schema.sql` 与现库。  
2. **优先**：保持 `EnableInitTable=true` 启动一次后端，让 SqlSugar 按实体补表（生产应关闭，试点可开）。  
3. 若实体尚未覆盖的历史 DDL 差异，**手工**执行增量 SQL（禁止盲跑整库 DROP）。

### 1.3 开启种子并重启后端

编辑：

`Admin.NET/Admin.NET.Web.Entry/Configuration/Database.json`

```json
"SeedSettings": {
  "EnableInitSeed": true,
  "EnableIncreSeed": false
}
```

**已知陷阱（2026-07-09 实测）**：

1. **CEQ 选项 Id 曾与 MCQ 重叠**（`xy_scale_option_pkey` 23505）→ 已在 `XyCeqScaleSeedData` 将选项起点改为 `1320200000350`。若仍冲突，先关 `EnableInitSeed` 再启动。  
2. **Redis 配置缓存优先于 DB**：`Cache.json` 使用 Redis（前缀如 `adminnet_`，库号见配置）。仅改 `sysconfig.value` **不会**立刻生效，需删除键 `adminnet_sys_config:sys_captcha`（或对应 Prefix + `sys_config:sys_captcha`）后再调登录。  
3. 本试点库 **系统表无下划线**（`sysrole`/`sysuser`/`sysconfig`），业务表为 `xy_*`（`EnableUnderLine=false`）。

然后：

```powershell
cd C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2
& 'C:\Program Files\dotnet\dotnet.exe' --version   # 须 10.0.302
& 'C:\Program Files\dotnet\dotnet.exe' run --framework net10.0 --project Admin.NET\Admin.NET.Web.Entry\Admin.NET.Web.Entry.csproj
```

观察启动日志中 SqlSugar 种子相关输出；无异常后可用 SQL 验收（见下节）。

### 1.4 补种后建议关闭（避免生产反复扫全量种子）

试点稳定后将 `EnableInitSeed` 改回 `false`（生产强制关闭）。  
表初始化 `EnableInitTable` 生产也应 `false`。

### 1.3b 缺口手工补丁（种子冲突时）

当 `EnableInitSeed=true` 启动失败、或已关闭种子时，可幂等插入（固定 Id）：

- `xy_training_task` Id `1320200000306` tasktype=6 主动对照阅读  
- `xy_training_task` Id `1320200000307` tasktype=7 注意偏向点探测  
- `xy_control_content` Id `1320200000310`  

（内容与 `XyPilotSeedData` 一致；详见 2026-07-09 试点库已执行补丁。）

### 1.5 已存在用户改密

测试账号标了 `[IgnoreUpdateSeed]`，**补种不会重置密码**。若忘记密码：

- 用超级管理员在系统用户管理中重置；或  
- 仅对测试账号执行受控 UPDATE（需与 `CryptogramUtil` 加密方式一致，优先走后台）。

---

## 2. SQL 验收（补种后 5 分钟）

完整脚本：`docs/xinyi/sql/xinyi_seed_verify.sql`。

**最低通过线：**

| 检查 | 期望 |
|---|---|
| `sys_role` 中 `code like 'xinyi_%'` | ≥ 12 |
| 关键测试账号 `xinyi_student_ready` 等 | 存在 |
| `sys_user_role` 绑定 | 每测试用户 ≥ 1 条 |
| 心忆菜单 `path like '/xinyi/%'` 或 name 前缀 | 非空 |
| `xy_school` / `xy_class` / `xy_project` | 至少 1 条试点数据 |
| `xy_training_task` | 含 N-back / Stroop / 空间 / 倒背 / 对照阅读 / ABM 等类型 |
| `xy_point_rule` | 星尘规则非空 |
| `xy_control_content` | 对照阅读文案非空（G6） |

---

## 3. 角色 ↔ 测试账号速查

| 账号 | 角色 Code | 用途 |
|---|---|---|
| `xinyi_student_ready` | `xinyi_student` | 已同意+基线，可训练主路径 |
| `xinyi_student_pending` | `xinyi_student` | 待知情同意 |
| `xinyi_student_baseline` | `xinyi_student` | 待 T0 |
| `xinyi_teacher` | `xinyi_teacher` | 教师驾驶舱 |
| `xinyi_project_owner` / `xinyi_pi` | 同名 | 科研写/读 |
| `xinyi_data_analyst` | `xinyi_data_analyst` | 脱敏分析 |
| `xinyi_demo_viewer` | `xinyi_demo_viewer` | 仅脱敏演示 |
| `xinyi_compliance_officer` | `xinyi_compliance_officer` | 合规 |
| `xinyi_operation_manager` | `xinyi_operation_manager` | 运营 |
| `xinyi_school_admin` / `xinyi_system_admin` | 同名 | 管理端 |

默认密码（种子）：`Admin.NET++010101`（以库内 `sys_config` 实际值为准）。

---

## 4. 常见故障

| 现象 | 处理 |
|---|---|
| 登录 401 / 无菜单 | 查 `sysuserrole` + `sysrolemenu`；重新开种子启动 |
| 学生无今日任务 | 查 `xy_training_plan` / `xy_training_plan_item` + 被试状态机 |
| 训练 start 失败无档案 | 查 `xy_participant` 是否绑定 `userid` |
| 对照阅读/ABM 无入口 | 菜单种子 + `xy_training_task` tasktype 6/7 + `xy_control_content` |
| 新角色代码有、库无 | 本手册 1.3；勿手写半套 Id |
| 改 `sys_captcha=False` 仍提示验证码错误 | **删 Redis 键** `adminnet_sys_config:sys_captcha`（见 Cache.json 连接串/库号） |
| 启动报 `xy_scale_option_pkey` | CEQ/MCQ 选项 Id 冲突；确认 CEQ 选项起点 ≥ `1320200000350`，或关 `EnableInitSeed` |

---

## 5. 与手测/自动化关系

- 补种通过后执行：`docs/xinyi/ops/e2e-handtest-checklist.md`  
- 权限契约单测（无人值守）：`dotnet test --filter FullyQualifiedName~XyHttpForbidden`  
- 真 HTTP 403：设置 `XINYI_HTTP_IT=1` 后跑 Live 骨架（见同测试类注释）
