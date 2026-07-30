# 04 登录与账号分配

> 规范来源：`BLUE.MD` §6 登录与账号分配设计。

## 1. 取消 C 端注册（战术冻结）

首期 C 端不提供：注册入口、手机号/邮箱注册、微信绑定、学号自助绑定、邀请码自助入组、自助选择学校/班级、自助选择研究项目。

登录页只保留：账号、密码、验证码（按系统安全要求开关）、忘记密码（转管理员处理）、项目说明、隐私政策、知情同意预览、联系项目组。

## 2. 后台账号分配流程

```text
管理员导入/创建学生账号 → 生成 SysUser → 创建 XyParticipant 被试档案
→ 关联学校/班级/项目 → 分配训练计划 → 分配测评计划 → 生成初始密码 → 发放
→ 首次登录 → （可选）强制改密 → 知情同意 → 进入正式流程
```

## 3. 战术决策（V1.1 已落地）

1. **事务化开户**：新建账号与关联既有账号统一进入 `StudentAccountProvisioningService` 事务；候选资格与项目/学校/班级关系由纯函数 `XyStudentAccountProvisionPolicy` 判定（无副作用、可单测）。
2. **候选学生账号**：已有 `xinyi_student` 角色但无 `XyParticipant` 的 `SysUser` 定义为候选账号；管理端提供候选分页与显式关联入口；**禁止登录时自动猜测项目/学校/班级**。
3. **角色解析**：学生角色按 Code 动态解析，缺失即 Fail Fast；`XyAccessGuard.StudentRoleId` 常量已 `[Obsolete]`（保留项 #5 已解除），不再回退种子 Id。
4. **开户就绪检查**：区分**配置阻塞**（知情同意模板/量表/训练任务/训练计划缺失）与**正常流程待办**（监护授权、设备检测、T0）；管理端提供系统级/被试级就绪面板。
5. **批量导入**：`account/import` 生成 `xy_account_batch` 批次 + 成功/失败行明细；每行独立事务并复用统一层级/角色校验；批次元数据取 First 行为保留项 #13（单批跨项目语义待重构）。
6. **初始密码**：仅创建/重置当次返回，不落明文日志；`reset-password`/`enable`/`disable` 复用 `SysUserService`。

## 4. 界面战术（对齐 `规范.md` §2）

- 项目/学校/班级一律使用真实选择器（`el-select`/`el-cascader`），严禁手输 ID；学校变化联动过滤班级。
- 选择器数据走后端不分页精简接口（`form-init` 一次返回 Id + Name），禁止前端拼装外键名称。
- 列表不展示数据库主键，用序号列；搜索条件收窄到 1~3 个业务高频项。

## 5. 代码事实锚点

- 端点：`XyAdmin` 组 `account/create|import|reset-password|enable|disable|candidate/page|link|form-init|readiness`（`ParticipantAppService`，6+ 端点）。
- 前端：`views/xinyi-admin/account/`（候选关联 + 就绪面板 + form-init 选择器，2026-07-10 落地）。
- DTO：`Contexts/ParticipantManagement/Dtos/{LinkXyStudentAccountInput, XyAccountFormInitOutput, XyAccountReadinessOutput, XyStudentAccountCandidateOutput, ...}.cs`。
- 领域纯函数：`Domain/XyStudentAccountProvisionPolicy.cs` + 单测 `XyStudentAccountProvisionPolicyTests.cs`。
- 部署注意：运行库不硬编码 `xuesheng` 演示账号，由管理员通过候选关联完成真实资料录入。
