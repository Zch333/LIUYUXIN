# 17 数据库、API、权限与数据安全合规

> 规范来源：`BLUE.MD` §20 数据库核心表 / §21 API 设计 / §22 权限设计 / §23 数据安全与合规；`规范.md` §一/§三。

## 1. 数据库（40 + 1 张 `xy_` 表）

- DDL：`docs/xinyi/sql/xinyi_postgresql_schema.sql`（PostgreSQL）；字典/映射/迁移说明四份 md 同目录。
- 40 张业务表（BLUE §20.2 全清单）+ `xy_hrv_record`（V1.1）。
- 基类选型：业务主表 `EntityBaseTenantOrgDel`（含审计字段 + 软删）；追加型 `EntityBaseId`（`XyTrainingTrial` / `XyTrainingQualityEvent` / `XyExportDownloadLog` / `XyAuditEvent` / `XyHrvRecord`，不软删不物理删）。
- 与系统表关联：`XyParticipant.UserId` 逻辑关联 `SysUser`，不强制外键，不改系统表。
- 查询规约（`规范.md` §1）：分页显式 `CreateTime Desc`；物理分页 `ToPageListAsync`；连表降维（禁止前端拼装外键名）；DTO 隐藏技术字段；Lambda 强类型防注入；主子表删除显式事务 + 逻辑删除级联。

## 2. API（103 端点，按组）

| 组 | 前缀 | 端点数 | AppService |
| --- | --- | ---: | --- |
| 管理端 | `/api/xinyi/admin` | 30 | School + Participant |
| 学生端 | `/api/xinyi/client` | 17 | Client |
| 教师端 | `/api/xinyi/teacher` | 12 | Teacher |
| 科研端 | `/api/xinyi/research` | 27 | Research |
| 运营端 | `/api/xinyi/operation` | 6 | Operation |
| 合规端 | `/api/xinyi/compliance` | 11 | Compliance |

- 端点冻结：禁止擅自删除/重命名已有端点（AGENTS Never）；前端模块化封装 `api/xinyi/modules/*.ts` + barrel，统一 `axiosInstance` 解包。
- 聚合返回原则：同一功能点单接口组装（`规范.md` §1.4）。

## 3. 权限（RBAC + AOP + 数据范围）

- 12 角色与 DataScope 见 `02-roles.md`；7 个 AOP 角色域（`XyRole`）→ 角色编码集合映射（BLUE §22.1a 表）：
  - `Student` / `Teacher` / `Admin` / `Research` / `ResearchManager` / `Compliance` / `Operation`。
  - 混合角色服务只方法级标注；超级管理员 `HasAnyRole` 内放行。
- 权限码：BLUE §22.2 的 21 个 + 按钮级细化（`xinyi:admin:school:page` 等 ~80 个），菜单种子 `SysMenuSeedData` 固定 Id 幂等；前端 `v-auth` 仅 UI 显隐。
- **双轨治理债（保留项 #16）**：菜单 `Permission` 与动态 API 守卫无编译期绑定；V0.5 权限治理专项做守卫/菜单对照表或 codegen。
- 数据范围（BLUE §22.3）：学生仅自己；教师授权学校/班级；项目负责人授权项目；数据分析员脱敏数据集；PI 授权项目全量；学校管理员本校；系统管理员全局。

## 4. 数据安全与合规（BLUE §23）

- **数据最小化**：建议采集（账号 ID、被试编号、学校/班级、年级、性别或年龄段、训练/测评数据、知情同意、风险处理记录）；不建议采集（身份证、住址、精准定位、通讯录、无关设备权限、无关社交绑定、人脸/声纹）。
- **敏感数据控制**：量表得分分权查看 + 导出审批；情绪日志文本限风险处理人员；原始 Trial 研究端可查、教师端不默认开放；被试身份映射限管理员/项目负责人；导出文件审批 + 水印 + 加密 + 过期；风险预警处理闭环 + 日志留存。
- **伪名化（`规范.md` §3.2）**：`XyParticipant` 相关 SQL 禁止 Join `SysUser` 拉 PII；科研端只流转 `ParticipantNo`；风险名单/答卷数据视图挂 Canvas 盲水印（`User_ID + IP + 时间戳`）。
- **审计清单（必须审计）**：登录、查看敏感数据、导出、修改分组、修改量表、修改训练任务、关闭预警、删除数据、重置密码、批量导入账号、数据锁库/解锁。
- **锁库只读守卫（`规范.md` §3.3）**：锁库后更新/删除 API 在仓储层前由 `XyDataLockGuard` 拦截，抛 403 并触发合规审计。

## 5. 合规端（11 端点，`ComplianceAppService`）

data-request(page+approve+真实动作) / export(page+approve) / download-log / audit/page / consent / guardian / risk-audit / data-lock/page。导出审批通过后 `XyExportJobWorker` 真实生成 CSV 写回 `FileUrl`/`ExpireTime`，下载前落审计（`XyExportDownloadLog`）。
