# 18 报表导出、阶段规划与验收门禁

> 规范来源：`BLUE.MD` §25 报表与导出 / §26 开发阶段规划 / §27 MVP 清单 / §27A 差距清单 / §28 暂缓内容；验收门禁同步自 `xinyi_implementation_plan.md` v2.12 与 `AGENTS.md` DoD。

## 1. 报表体系（BLUE §25）

- 学生端：本周/阶段训练报告、个人成长报告、个人数据导出包。
- 教师端：班级周报/月报、关注名单、训练完成率报告、风险处理报告。
- 科研端：样本基线表、分组平衡表、训练依从性表、Trial 有效性表、T0~T3 量表宽表、训练 Session/Trial 长表、缺失数据报告、数据锁库报告。
- 赛事报告：需求摘要、用户画像、试点摘要、训练前后趋势、RCT 效果图、运营漏斗、驾驶舱截图、演示数据包。

## 2. 导出合规链（已落地，27A-G7 收尾）

- 审批链：`research/export/apply` → 合规 `export/approve` → `XyExportJobWorker` 生成 CSV → 私有目录 + 鉴权下载 + 加密写盘 → `XyExportCleanupWorker` 过期物理清理（置空 FileUrl）。
- 水印 `#` 元数据行：ProjectId / LockVersion / SHA256 / TIDieR 干预描述（`XyInterventionReportMeta`）/ `EscapeCsvFragment` 转义。
- 可观测性：Worker 均有 ILogger + 脱敏 Detail/MessageHash（保留项 #21 已落地）。
- 全量导出必须关联锁库版本（见 `15-research-rct.md` §4）。

## 3. 开发阶段（WP + Stage-Gate，BLUE §26）

| 阶段 | 对应 WP | 平台侧交付要点 | 里程碑 |
| --- | --- | --- | --- |
| 0 预研立项 | WP1 前期 | 仓库/技术栈、DDL、实体枚举、约束基线 | Gate 0 需求评审 |
| 1 需求洞察 | WP1 | 量表配置、批量导入、用户画像标签、链式模型字段 | Gate 1 理论框架与账号体系 |
| 2 MVP + 可用性 | WP2 | 学生端、知情同意、设备检测、五任务引擎、测评、星尘/勋章/排行、报告；20 人 SUS ≥ 70 | Gate 2 V1.0 上线 |
| 3 RCT + 锁库 | WP3 | 科研中台、100 人区组随机、时点推送、完整率/锁库 | Gate 3 数据评审 |
| 4 赛事转化 | WP4 | 驾驶舱/预警完善、运营报表、赛事图表包、Demo 脱敏数据 | Gate 4 成果评审 |
| 5 迭代推广 | WP5 | 导出审批/审计/删除流程、白皮书/案例集、软著 | 最终结项 |

## 4. MVP 清单与 V1.1 差距（BLUE §27 / §27A）

- §27 四端 MVP 清单对应的 52 页面 / 103 端点 / 种子（菜单/12 角色/权限/试点数据/13 测试账号）均已落地。
- §27A 差距清单状态（2026-07-28 复核）：G1 高级质控 ✅、G2 HRV 手工 ✅、G3 自适应后端下发 ✅、G4 权限隔离+锁库回归（Domain 矩阵 + 契约测试 ✅；Live/浏览器证据待发布门）、G5 消息中心 ✅、G6 ControlReading ✅、G7 导出合规链 ✅（CSV 再加密层可选）、G8 时点调度 ✅、G9 前端 API 类型化 P2 未做（弱类型 `Record<string, any>` 工程债）。

## 5. 验收门禁（V1.1 正式发布 DoD）

**构建/测试门禁（已通过，v2.12 证据）**：
- 根目录 `global.json` 锁定 SDK `10.0.302`；`dotnet build Admin.NET.sln -f net10.0` 0 error。
- 前端 `pnpm exec eslint src/ --ext .vue,.ts,.tsx --quiet` 0 error；`pnpm run build` 退出码 0。
- XinYi Domain/Contract 测试：357 passed / 0 failed（Release net10.0，排除 Selenium 阻塞测试须 `--filter`）。
- 非诊断化静态扫描 PASS（§3.8.6）。

**发布剩余门（v2.12，按顺序）**：
1. ✅ 补齐 `docs/plan/00~18` 战术规范链（本轮 2026-07-28 重建）。
2. NuGet 高危告警依赖升级/例外审批结论（本轮处置，证据见技术计划 v2.13）。
3. ⛔ 受控测试库实跑：迁移/种子核对、锁库、HMAC 拒收审计、丢响应重放、并发 Upload/Finish、导出审批/下载/清理、个人数据请求。
4. ⛔ 浏览器全角色矩阵 + 401/403 越权矩阵（请求/数据库/审计/截图证据）。
5. 全部通过后才将发布判定从 **No-Go** 改为 **Go**。

**每次交付 DoD（AGENTS）**：构建验证 + 测试验证 + 修改清单 + 规范对齐声明 + 未覆盖项声明；禁止无证据声称成功。

## 6. 暂缓清单（BLUE §28，战术冻结）

C 端注册/自助绑定、微信小程序、移动 H5、App、在线支付、商城兑换、AI 心理咨询/诊断、复杂多租户计费、微服务拆分、脑电/神经影像接入。HRV 已移出暂缓（见 `09-hrv.md`）。
