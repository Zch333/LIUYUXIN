# 心忆轻训 · 端到端手测清单（试点验收）

> 前置：已完成 [pilot-seed-reseed.md](./pilot-seed-reseed.md) 验收。  
> 前端默认 `http://localhost:8888`，后端以 Web.Entry 配置为准。  
> 结果栏：`✅ / ❌ / 跳过` + 备注。日期：________ 测试人：________
> 当前判定：[`docs/CURRENT-STATUS.md`](../../../../docs/CURRENT-STATUS.md) 为 **No-Go**；NuGet/npm High/Critical 清零且受控运行授权就绪前，本清单只能用于准备，不得据旧记录宣称通过。

## A. 环境冒烟

| # | 步骤 | 期望 | 结果 |
|---|---|---|---|
| A0 | NuGet/npm 生产依赖审计 | High/Critical 均为 0；当前 2026-08-19 门禁未通过，未治理前停止试点验收 | |
| A1 | `dotnet --version` | 必须为根目录与后端子目录 `global.json` 一致锁定的 `10.0.303`；记录实际版本 | |
| A2 | 安全配置与后端启动 | 目标库/租户/备份已签字；仓库配置空连接串、危险初始化全关；安全源注入后无 Fatal，可访问健康接口 | |
| A3 | 前端 `pnpm run dev` | 8888 可开登录页 | |
| A4 | 超级管理员登录 | 进入系统；可见心忆菜单树 | |

---

## B. 学生主闭环（账号 `xinyi_student_ready`）

| # | 步骤 | 期望 | 结果 |
|---|---|---|---|
| B1 | 登录学生账号 | 进入学生端 Layout，非管理端 | |
| B2 | 今日任务 / 训练中心 | 可见任务列表（含计划内任务） | |
| B3 | 设备检测页 | 全屏/音频探测可完成 | |
| B4 | N-back 练习模式 | 无需上报；可完成练习 | |
| B5 | N-back 正式 | 全屏→倒计时→按键；结束有反馈；网络正常上传成功 | |
| B6 | 切屏/失焦一次后完成 | `qualityTelemetry` 有计数；不崩 | |
| B7 | Stroop 正式 | 中性/情绪词规则正常；上传成功 | |
| B8 | 空间导航 | 播放路径可取消/重播；提交成功 | |
| B9 | 数字倒背 | TTS/视觉可听可写；提交成功 | |
| B10 | 对照阅读（若计划含 taskType=6） | 滚动+最短时长后可完成；0 Trial 允许 Finish | |
| B11 | DotProbe/ABM（若计划含 taskType=7） | 可完成并上传 | |
| B12 | 情绪打卡 / 量表（若有） | 提交成功；文案**无诊断性用语** | |
| B13 | 断网后提交再联网 | IndexedDB 补传；无重复 Trial 膨胀（`__uploadDone`） | |
| B14 | 成长/星尘 | 完成训练后积分流水有记录（当日规则符合衰减不变量） | |

---

## C. 学生状态机分支

| # | 账号 | 步骤 | 期望 | 结果 |
|---|---|---|---|---|
| C1 | `xinyi_student_pending` | 登录 → 同意 | 阻塞训练直至同意 | |
| C2 | `xinyi_student_baseline` | 登录 | 引导 T0，未完成不可进正式训练（按产品规则） | |
| C3 | ready | 重复同一 Session 上报 | 幂等/拒重，不脏数据 | |

---

## D. 教师端（`xinyi_teacher`）

| # | 步骤 | 期望 | 结果 |
|---|---|---|---|
| D1 | 登录 | 班级驾驶舱可见授权班 | |
| D2 | 参与度/关注名单 | 仅本班；无其他班裸数据 | |
| D3 | 调学生端科研写接口（抓包或 Swagger） | **拒绝**（无权限文案/403 语义） | |

---

## E. 科研端

| # | 账号 | 步骤 | 期望 | 结果 |
|---|---|---|---|---|
| E1 | `xinyi_project_owner` | 项目列表 / 被试 | 仅授权项目 | |
| E2 | `xinyi_data_analyst` | 导出预览 | **脱敏**；不可见原始可识别字段（按策略） | |
| E3 | `xinyi_demo_viewer` | 同上 | 仅脱敏演示；不可管项目 | |
| E4 | `xinyi_pi` | 锁库后改 Session | Fail Fast 拒写 + 审计 | |
| E5 | owner | HRV 手工录入页 | 可保存；指标计算合理 | |
| E6 | student token 调 `/api/xinyi/research/**` | 拒绝 | |

---

## F. 管理 / 合规 / 运营

| # | 账号 | 步骤 | 期望 | 结果 |
|---|---|---|---|---|
| F1 | `xinyi_school_admin` | 学校/班级/任务 CRUD | 可读写管理端 | |
| F2 | `xinyi_compliance_officer` | 合规菜单 / 审计 | 可访问合规路由 | |
| F3 | `xinyi_operation_manager` | 运营看板 | 可访问；学生账号不可 | |
| F4 | 跨角色互调 API | 矩阵见下节 G | 与策略一致 |

---

## G. 权限矩阵手测（最小 403 集）

用浏览器 DevTools / curl / Swagger，**已登录 Token** 访问：

| 调用方角色 | 方法+路径（示例） | 期望 |
|---|---|---|
| student | `GET/POST api/xinyi/client/**` 本人接口 | 允许（业务规则内） |
| student | `api/xinyi/research/**` | 拒绝 |
| student | `api/xinyi/admin/**` | 拒绝 |
| student | `api/xinyi/teacher/**` | 拒绝 |
| teacher | `api/xinyi/teacher/**` | 允许 |
| teacher | `api/xinyi/research` 写操作 | 拒绝 |
| data_analyst | research 读 | 允许 |
| data_analyst | research 写（如锁库/随机化） | 拒绝 |
| demo_viewer | research 管理写 | 拒绝 |
| compliance | `api/xinyi/compliance/**` | 允许 |
| compliance | client 训练 start | 拒绝 |

自动化契约：`XyHttpForbiddenContractTests`（Domain 角色域映射）。  
真 HTTP（下列 `33/33` 仅是 **2026-07-09 历史记录**；当前 2026-08-19 快照仍有 3 个 Live skipped，必须在本次受控环境重新运行）：

```powershell
# 前置：后端 :5005 已启动；sysconfig.sys_captcha=False 且 Redis 键 adminnet_sys_config:sys_captcha 已删
$env:XINYI_HTTP_IT = '1'
$env:XINYI_API_BASE = 'http://127.0.0.1:5005'
cd C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Admin.NET
& 'C:\Program Files\dotnet\dotnet.exe' test .\Admin.NET.Test\Admin.NET.Test.csproj -f net10.0 `
  --filter "FullyQualifiedName~XyHttpForbidden"
```

路由事实：`POST /api/xinyi/research/project/page`、`POST /api/xinyi/admin/school/page`、`GET /api/xinyi/client/me`；登录 `POST /api/sysAuth/login` + **SM2 密文密码**。

---

## H. 合规与导出（若试点包含）

| # | 步骤 | 期望 | 结果 |
|---|---|---|---|
| H1 | 申请导出 → 审批 → 下载 | 有水印行（ProjectId/LockVersion/SHA） | |
| H2 | 锁库版本导出 | 关联锁库版本 | |
| H3 | 过期任务清理 | Worker 后文件不可匿名访问 | |

---

## I. 训练性能/稳定性抽检（v2.6）

| # | 步骤 | 期望 | 结果 |
|---|---|---|---|
| I1 | N-back 连续 20 Trial | 无明显卡顿；无重复监听导致误报质控暴涨 | |
| I2 | 中途退出页 | 无残留全屏/语音 | |
| I3 | 数字倒背 TTS | 无叠音；离开页语音停止 | |
| I4 | 空间导航连点播放 | 旧播放被取消，格子不错乱 | |

---

## 通过标准（试点可运营）

- **A0 供应链硬门**：NuGet/npm 生产依赖 High/Critical=0
- **B 主路径** B1–B9、B14 全 ✅  
- **E/F 权限** 至少 E6 + G 表抽测 6 条 ✅  
- **无** 面向学生诊断性文案  
- 3 个 Live HTTP 测试实际运行且通过；关键并发重放、锁库、导出审计与恢复场景有证据
- PostgreSQL/Redis/Kafka/MinIO 的目标环境、配置版本、日志、数据核对与清理记录完整
- 只有项目负责人依据完整证据链签字后才可提出 `Go/Conditional Go`，否则保持 **No-Go**
- 缺陷记录：严重（阻塞） / 一般 / 体验  

阻塞缺陷列表：

1. …
2. …
