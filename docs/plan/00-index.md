# docs/plan 战术规范索引（SDD 第 2 层）

> **文档定位**：本目录是 SDD 规范链第 2 层（战术规范），对第 1 层战略规范 `BLUE.MD`（v2.2）做战术解构，向下生成第 3 层技术计划 `xinyi_implementation_plan.md`，最终产出第 4 层代码（`Admin.NET-v2`）。
>
> **事实纪律**：每份战术文档只解构 `BLUE.MD` 对应章节，并标注代码事实锚点；不包含规范未冻结的虚构需求。规范变更先于代码变更；代码与规范冲突时，先修规范或证伪规范，再改代码。
>
> **重建说明（2026-07-28）**：本目录历史上缺失（v2.12 发布门 #1），本轮按 `BLUE.MD` v2.2 章节与已验证代码事实反向重建，经授权补齐，不改 BLUE.MD 本身。

## 文件清单与 BLUE.MD 章节映射

| 文件 | 战术域 | BLUE.MD 源章节 |
| --- | --- | --- |
| `00-index.md` | 本索引与变更历史 | SDD 变更规程 |
| `01-prd.md` | 平台定位、研究目标、核心指标 | 1 / 2 / 3 |
| `02-roles.md` | 用户角色与账号生命周期 | 4 / 6.5 |
| `03-architecture.md` | 总体架构、工程约束、单文件红线 | 5 / 5.4 / 5.4.1 |
| `04-accounts-provisioning.md` | 登录与账号分配、候选学生账号 | 6 |
| `05-client-student.md` | C 端学生系统与今日任务门控 | 7 |
| `06-consent.md` | 知情同意与未成年人授权 | 8 |
| `07-device-check.md` | 设备检测与视角校准 | 9 / 10.7.1 |
| `08-training-engine.md` | 训练引擎与五类任务、高级质控、自适应 | 10 / 11 / 27A-G1/G3 |
| `09-hrv.md` | HRV 生理数据接入（手工填入优先） | 10A |
| `10-academic-deepening.md` | 学术深化路线（10B 补丁 A~L） | 10B |
| `11-scale-assessment.md` | 测评中心与时点调度、心理测量 | 12 / 27A-G8 |
| `12-growth-report.md` | 成长反馈、星尘、个人报告 | 13 / 14 |
| `13-data-rights.md` | 个人数据管理与数据权利 | 15 |
| `14-teacher-cockpit.md` | 教师驾驶舱、风险预警与转介 | 16 / 19 |
| `15-research-rct.md` | 科研 RCT、随机化、数据锁库 | 17 |
| `16-admin-operation.md` | 管理后台与运营分析 | 18 / 24 |
| `17-data-api-security.md` | 数据库、API、权限、数据安全合规 | 20 / 21 / 22 / 23 |
| `18-delivery-acceptance.md` | 报表导出、阶段规划、MVP/差距清单、验收门禁 | 25 / 26 / 27 / 27A / 28 |

## 变更历史

| 日期 | 版本 | 变更 | 触发源 |
| --- | --- | --- | --- |
| 2026-07-28 | v1.0 | 按 BLUE.MD v2.2 反向重建 00~18 全链；内容严格源自 BLUE.MD + `xinyi_implementation_plan.md` v2.12 已验证代码事实 | v2.12 正式发布门 #1 |
