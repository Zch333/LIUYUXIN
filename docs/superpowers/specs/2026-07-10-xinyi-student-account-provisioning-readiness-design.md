# 心忆轻训候选学生账号关联与开户就绪检查设计

> 日期：2026-07-10  
> 状态：已批准，待实施  
> 规范来源：`principle,design＆bluePrint.md`、`BLUE.MD` v2.2、`xinyi_implementation_plan.md`、`规范.md`、`AGENTS.md`  
> 适用范围：`Admin.NET-v2/Admin.NET/Admin.NET.Application/XinYi/Contexts/ParticipantManagement`、`Admin.NET-v2/Web/src/views/xinyi-admin/account` 与对应 XinYi API 模块

## 1. 问题与根因

测试账号 `xuesheng` 已完成 Admin.NET 系统层开户：

- `SysUser` 存在且账号可登录；
- `SysUserRole` 已绑定 `xinyi_student`；
- `userInfo` 已返回学生端权限码；
- `XyParticipant` 不存在对应 `UserId` 记录。

因此认证成功后，学生端 `/api/xinyi/client/today` 在解析领域身份时 Fail Fast，返回“当前账号未关联心忆轻训被试档案”。这不是登录认证故障，而是普通系统用户管理绕过心忆领域开户流程后形成的不完整账号状态。

数据库快照同时显示：现有知情同意模板 `IsEnabled=false`。即使补齐被试档案，学生仍会在知情同意阶段被配置阻塞。现有训练计划又是按 `ParticipantId` 绑定，新关联被试不会凭空获得训练计划。

## 2. 已批准的产品边界

1. 普通系统用户管理创建并赋予 `xinyi_student` 角色的账号，定义为“候选学生账号”。
2. 候选账号不能自动获得心忆被试身份。
3. 管理员必须在“心忆账号管理”显式选择候选账号，并补齐研究项目、学校、班级、被试编号、年级、性别、年龄段和未成年人状态。
4. 系统不得在登录时推断或自动补齐上述领域数据。
5. 心忆学生正式开户的完成标志是 `SysUser.Id 1:1 XyParticipant.UserId`，且开户结果通过就绪检查。
6. 正常流程待办（知情同意、监护授权、设备检测、T0 基线测评）与系统配置故障必须分开显示。

## 3. 方案选择

采用“候选账号 + 显式领域关联 + 就绪检查”。

不采用以下方案：

- 扩展 Admin.NET 通用用户管理为心忆完整开户页：会使通用模块反向依赖 XinYi 领域模型。
- 登录时自动补档案：无法可靠推断项目、组织和研究身份，并破坏后台统一分配原则。
- 直接补写 `xuesheng` 数据：只能修复单个样本，不能消除后续孤儿账号。

## 4. 架构与职责

### 4.1 ParticipantManagement 应用层

`ParticipantAppService` 继续提供 HTTP 端点，但复杂开户编排下沉到新的内部应用服务 `StudentAccountProvisioningService`。该服务负责：

- 查询当前租户候选学生账号；
- 加载开户表单所需的项目、学校、班级精简选项；
- 新建系统账号并创建被试档案；
- 将既有候选账号关联为被试；
- 计算系统级和被试级开户就绪状态；
- 写入开户与关联审计。

数据库查询、事务、审计均属于命令式外壳，不进入 `Domain/`。

### 4.2 领域纯函数

新增纯函数策略 `XyStudentAccountProvisionPolicy`，输入已经查询完成的不可变快照，输出候选账号可关联决定及原因。至少覆盖：

- 账号存在、启用且属于当前租户；
- 已绑定 `xinyi_student` 角色；
- 尚未关联 `XyParticipant`；
- 项目、学校、班级存在且层级一致；
- 项目内被试编号未重复；
- 同一 `SysUser` 不能关联多个被试档案。

纯函数不访问数据库、HTTP、Redis、文件或当前用户上下文。

### 4.3 事务边界

以下命令必须在同一事务中完成：

- 新建账号：创建 `SysUser`、绑定学生角色、创建 `XyParticipant`、写开户审计；
- 关联候选账号：校验候选状态、创建 `XyParticipant`、写关联审计。

任一步失败全部回滚。尤其禁止 `SysUser` 已创建但 `XyParticipant` 插入失败后仍保留新的孤儿学生账号。

不修改数据库表结构；继续依赖 `idx_xy_participant_user` 与 `idx_xy_participant_project_no` 唯一索引作为最终并发防线。

## 5. API 契约

### 5.1 开户表单初始化

`GET /api/xinyi/admin/account/form-init`

一次返回：

- 启用的研究项目精简选项；
- 启用的学校精简选项；
- 学校下的班级精简选项；
- 全局开户就绪检查结果。

前端不再要求管理员手填项目、学校、班级数据库 ID。选项 DTO 只包含关联所需 ID、名称、编码及父级 ID。

### 5.2 候选账号分页

`POST /api/xinyi/admin/account/candidate/page`

采用数据库物理分页，只返回当前租户中满足以下条件的账号：

- 状态为启用；
- 绑定 `xinyi_student` 角色；
- 不存在 `XyParticipant.UserId = SysUser.Id`；
- 可按账号或姓名查询。

姓名按既有隐私规则脱敏展示。页面不展示数据库主键，但选择操作可在请求中携带 `UserId`。

### 5.3 关联候选账号

`POST /api/xinyi/admin/account/link`

命令字段：

- `UserId`
- `ProjectId`
- `SchoolId`
- `ClassId`
- `ParticipantNo`（空值时按既有规则生成）
- `GradeName`
- `Gender`
- `AgeRange`
- `IsMinor`

成功后返回既有 `XyAccountProvisionOutput` 的非密码部分，并立即附带该被试的就绪检查结果。关联既有账号时绝不重置或返回密码。

### 5.4 开户就绪检查

`GET /api/xinyi/admin/account/readiness?participantId={id}`

返回结构包括：

- `IsReady`：是否具备进入正常学生流程的系统条件；
- `BlockingItems`：配置或数据完整性阻塞；
- `WorkflowItems`：正常业务待办；
- 每项的 `Code`、`Status`、`Message` 与可选管理端路由。

系统级阻塞检查：

1. 学生角色存在且启用；
2. 至少存在一个可用研究项目；
3. 至少存在一个启用的知情同意模板；
4. 存在启用的 T0 量表；
5. 存在启用的训练任务。

被试级阻塞检查：

1. 系统账号存在、启用且具备学生角色；
2. 被试档案存在且关联关系唯一；
3. 项目、学校、班级存在且层级一致；
4. 被试存在有效训练计划及计划明细。

正常业务待办：

- 知情同意未签署；
- 未成年人监护授权未完成；
- 设备检测未完成；
- T0 基线测评未完成。

上述待办不应被标记为系统错误。

## 6. 前端设计

`xinyi-admin/account` 保留“新建账号”“批量导入”“被试账号”，新增“关联候选账号”和“开户就绪”能力。

为控制文件职责与体量，新增：

- `components/CandidateAccountLinkPanel.vue`：候选账号筛选、选择和领域信息表单；
- `components/AccountReadinessPanel.vue`：显示系统阻塞、被试阻塞和正常流程待办；
- `composables/useAccountProvisioningOptions.ts`：加载并缓存当前页面生命周期内的精简选项，不保存业务实体副本。

交互要求：

- 项目、学校、班级必须使用 `el-select` 或级联选择；
- 学校变化时仅展示该学校班级；
- 表单使用 `el-form.validate()` Fail Fast；
- API 失败由全局 Axios 拦截器统一提示，页面不重复吞异常；
- 关联成功后刷新候选账号和被试列表，并展示就绪检查；
- 对“未启用知情同意模板”“缺少训练计划”等阻塞只提供管理入口，不自动修改业务配置。

## 7. `xuesheng` 的处理方式

代码上线后，`xuesheng` 会自动出现在候选账号列表中。管理员通过“关联候选账号”选择真实项目、学校和班级后完成被试档案创建。

系统不直接根据数据库快照替 `xuesheng` 猜测关联值，也不在迁移、种子或启动任务中写入该账号。关联完成后，就绪检查应明确显示当前剩余阻塞，例如知情同意模板未启用或没有该被试的训练计划。

## 8. 错误与安全语义

- 未登录：`401`；
- 非心忆管理员：`403`；
- 候选账号不存在、已禁用、跨租户、缺少学生角色或已被关联：业务错误并给出可操作信息；
- 项目、学校、班级层级不一致：Fail Fast，事务不落任何数据；
- 并发重复关联或被试编号冲突：由应用层预检和唯一索引共同阻止；
- 对外错误不包含 SQL、连接串、堆栈或内部实体详情；
- 审计记录操作者、目标用户、被试、项目、动作与结果，不记录密码。

## 9. 验收标准

1. `xuesheng` 在未关联前登录仍被领域守卫拒绝，但管理员可在候选账号列表找到它。
2. 管理员无法通过手填 ID 或跨学校班级创建无效关联。
3. 成功关联后 `XyParticipant.UserId` 与 `SysUser.Id` 一对一成立。
4. 重复关联、并发关联和项目内重复被试编号均失败且无部分数据。
5. 新建学生账号路径发生被试插入失败时不留下新的 `SysUser` 或角色关系。
6. 就绪检查能识别当前库中禁用的知情同意模板及缺失的被试训练计划。
7. 配置阻塞与知情同意、监护授权、设备检测、T0 等正常待办分开展示。
8. 后端使用 .NET SDK `10.0.301`、`net10.0` 构建通过。
9. 新增纯函数策略单测通过，相关 XinYi 测试通过。
10. 前端构建、TypeScript 检查、相关 ESLint 检查通过。
11. `git diff --check` 通过，且不改动 `.legacy.cs`、Docker、依赖版本、数据库结构、种子数据、角色编码或菜单权限。

## 10. 文档同步

`BLUE.MD` 已明确学生账号双层结构与后台完整开户链，本次不修改战略规范。

实施完成后更新 `xinyi_implementation_plan.md`：

- 记录候选账号关联与开户就绪检查的落地事实；
- 将运行库开户不完整问题纳入正式运营验收；
- 更新保留项 #13、#19、#20 的实际状态，但不虚报未完成的 E2E 或数据库人工配置；
- 明确运行库仍需管理员启用合规模板并为被试分配训练计划。
