# 02 用户角色与账号生命周期

> 规范来源：`BLUE.MD` §4 用户角色 / §6.5 账号状态 / §22.1 角色（12 个）。

## 1. 角色矩阵（战术落地口径）

BLUE §4.1 的 11 类角色在产品层落地为 **12 个种子角色**（`XinYi/SeedData/XySysRoleSeedData.cs`，已落地，幂等）：

| 角色编码 | 使用端 | 数据范围（DataScope） | 首期 |
| --- | --- | --- | --- |
| `xinyi_student` | PC Web C 端 | Self | 是 |
| `xinyi_teacher` | 教师端 | Define | 是 |
| `xinyi_class_advisor` | 教师端 | Define | 可选 |
| `xinyi_psychological_commissioner` | 轻运营端 | Define | 可选 |
| `xinyi_project_owner` | 科研端 | Define | 是 |
| `xinyi_pi` | 科研端 | Define | 是 |
| `xinyi_data_analyst` | 科研端 | Define（默认脱敏） | 是 |
| `xinyi_school_admin` | 管理端 | Define | 是 |
| `xinyi_system_admin` | 管理端 | All | 是 |
| `xinyi_demo_viewer` | 演示端 | Self（仅脱敏） | 是 |
| `xinyi_compliance_officer` | 合规端 | Define | 是 |
| `xinyi_operation_manager` | 运营端 | Define | 是 |

- 家长/监护人：首期不走线上角色，线下收集授权、后台录入（见 `06-consent.md`）。
- **Demo 强约束**：`xinyi_demo_viewer` 不进入 `CanViewRawResearchData`，默认脱敏（P1-6 已落地）。

## 2. 学生账号生命周期（状态机）

```text
后台创建账号 → 关联学校/班级/研究项目/被试编号 → 分配默认角色"学生/被试"
→ 分配初始/一次性密码 → 首次登录 → 知情同意 → 设备检测 → 基线测评 → 训练计划
```

账号状态枚举（`XyAccountStatusEnum` / `XyParticipantStatusEnum`，`XinYi/Shared/Enums.cs`）：未启用 / 待首次登录 / 待知情同意 / 待基线测评 / 训练中 / 暂停训练 / 已退出 / 已失访 / 已完成 / 已冻结。

**可修改边界（战术红线）**：

- 学生可改：登录密码、个人偏好、通知偏好、头像/匿名昵称（项目允许时）、隐私授权撤回申请、数据导出/删除申请。
- 学生不可改：学校、班级、被试编号、RCT 分组、项目归属、量表时点、训练计划、风险等级、研究数据状态。
- 账号启停复用 `SysUser.Status`，不在 `XyParticipant` 新增冗余状态字段（已验证设计决策）。

## 3. 双层账号结构

```text
SysUser.Id 1:1 XyParticipant.UserId   （逻辑关联，不强制真实外键，不改系统表）
```

- 系统账号层 `SysUser`：登录、权限、菜单、角色、状态。
- 研究被试层 `XyParticipant`：被试编号、学校班级、RCT 分组、测评与训练数据。
- 科研端 SQL **禁止** Left Join `SysUser` 拉取真实姓名/手机号等 PII（`规范.md` §3.2）。

## 4. 代码事实锚点

- 角色准入由 AOP 特性 `[XyAuthorize(XyRole.Xxx)]` 统一拦截；角色域 → 角色编码映射集中在纯函数 `XyResearchAccessPolicy.GetRoleCodes`（`XinYi/Shared/XyAccessGuard.cs`）。
- 测试账号：`XyTestUserSeedData` 预置 13 个心忆测试账号（3 个不同生命周期学生 + 各角色端各 1）。
- 候选学生账号：具备 `xinyi_student` 角色但无 `XyParticipant` 的账号，由管理端显式关联补全领域资料，禁止登录时自动猜测项目/学校/班级（2026-07-10 落地，见 `04-accounts-provisioning.md`）。
