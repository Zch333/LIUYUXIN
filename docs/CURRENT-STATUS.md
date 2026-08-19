# 心忆轻训当前工程状态

> 版本：v1.0
>
> 证据日期：2026-08-19
>
> 发布判定：**No-Go**

## 1. 文档职责与冲突消解

本文件只记录可变的工程验证事实，不定义业务规则。业务/技术要求按下列生成链解释：

1. `BLUE.MD` v2.6：战略规范与正式运营门。
2. `docs/plan/00~18` v1.2：战术规范与验收要求。
3. `xinyi_implementation_plan.md` v2.17：技术计划、当前实现盘点与剩余任务。
4. 本文件：最近一次本地验证快照。
5. 带日期的 review、验收记录、治理报告：历史证据。

冲突规则：业务规则以 1→3 为准；构建、测试、依赖漏洞、未覆盖项和 Go/No-Go 等可变事实以本文件为唯一当前来源。实施计划或历史报告中的旧数字不得覆盖本文件，本文件也不得反向修改 BLUE 的业务规则。

2026-08-19 已盘点仓库 53 个 Markdown 文档（排除依赖、构建与发布产物目录）；除本文件外均显式链接到本状态账本，并按“现行规范 / 技术计划 / 历史快照 / 原始输入 / 上游或通用参考”声明职责。该一致性扫描只证明文档口径已收口，不证明代码运行或发布就绪。

历史纪要曾引用 `profession.md`、`docs/profession-2.md`、`docs/profession-3.md`，这些源文件当前不在工作区；相关思想已进入 `BLUE.MD` 的部分只按现行 BLUE 条目执行，未进入现行规范的历史引用不得单独触发实现或发布声明。

## 2. 当前工具链

| 项目 | 当前基线 |
| --- | --- |
| .NET SDK | 根目录与后端子目录均精确锁定 `10.0.303`，`rollForward=disable` |
| 后端目标框架 | `net10.0` |
| Node.js | `24.14.1` |
| pnpm | `11.5.0` |
| 前端 | Vue 3.5、Vite 8、Element Plus 2、TypeScript 6、Pinia |

## 3. 已取得的本地证据

| 门禁 | 结果 | 证据边界 |
| --- | --- | --- |
| Application build | 0 error；766 warnings | 普通构建，不含 High/Critical 提升为 error |
| 全解决方案 `net10.0` build | 0 error；52 warnings | 串行增量口径 |
| XinYi 自动化 | 506 passed / 0 failed / 3 Live skipped | 不证明真实 HTTP、数据库或浏览器闭环 |
| 数据库启动与仓库配置安全测试 | 6 passed / 0 failed | 证明仓库默认配置为空连接串且初始化关闭 |
| XinYi TypeScript / ESLint / Prettier | 通过 | Prettier 只约束一方维护的 XinYi 表面，不代表全库格式清零 |
| API 扁平键 | 138 个键通过；9 组遗留重名在白名单内 | 静态契约检查 |
| 前端生产构建 | 5447 modules，56.59s，exit 0 | 仍有第三方 direct-eval 与大 chunk 告警 |
| 数据模型文档对账 | DDL / 数据字典 / 实体映射 / 活动 `[SugarTable]` 均为 41 且集合一致；41 个映射路径存在 | 静态对账，不证明目标数据库已迁移 |
| 枚举文档对账 | 20 个枚举、96 个数值对与 `Shared/Enums.cs` 完全一致 | 静态对账，不证明前端显示或历史数据兼容 |
| 代码表面盘点 | 7 个 AppService / 144 个 HTTP 方法特性；58 个 XinYi Vue 页面 / 42 个训练引擎文件 / 7 个 Pinia store；30 个 XinYi 测试 C# 文件（Domain 28） | 文件与特性计数，不等于 144 条唯一 OpenAPI 路由或运行覆盖 |

## 4. 当前硬阻断

| 阻断 | 当前证据 | 门禁行为 |
| --- | --- | --- |
| 后端生产依赖 | `Admin.NET.Core` 直接依赖 `SSH.NET 2025.1.0`，NuGet 报告 High 漏洞 | `NU1903/NU1904` 提升为 error 后产生 5 errors，CI 必须失败 |
| 前端生产依赖 | npm 官方审计 49 项：2 critical / 21 high / 22 moderate / 4 low；2 项 critical 均经 `vue-plugin-hiprint → jspdf` 引入 | `pnpm run audit:prod` exit 1，CI 必须失败 |
| Live 权限 | 3 个真实 HTTP 骨架测试仍 skipped | 发布前必须在受控环境实际通过 |
| 运行态闭环 | PostgreSQL、Redis、Kafka、MinIO、全角色浏览器、并发/故障与恢复未在本轮执行 | 构建与静态测试不得代替运行证据 |

## 5. 安全默认值

- 仓库 `Database.json` 不保存真实连接串。
- `AllowDangerousInitialization=false`。
- 建库、建表、视图、结构增量、种子和种子增量默认全部关闭。
- 共享环境地址、账号、口令和密钥只通过受控安全渠道提供，不写入文档、日志或构建产物。
- Docker 文件存在历史不一致，当前验收明确忽略，不作为任何 Go 证据。

## 6. 当前允许与禁止的声明

允许声明：

> SDK 10.0.303 下，本地非安全构建、XinYi 自动化、数据库安全配置测试及前端静态/生产构建通过；供应链安全门正确拒绝发布。

禁止声明：

- “全部门禁通过”。
- “业务流程已经真实闭环”。
- “可以正式运营或上线”。
- “依赖漏洞已清零”。
- “测试服务器或数据库当前可用”，除非附本轮脱敏运行证据。

## 7. 转为 Go 前的最小动作

1. 经依赖变更审批后消除后端及前端全部 Critical/High 漏洞，重新审计、构建和回归。
2. 在受控环境完成 3 个 Live 权限测试及 PostgreSQL/Redis/Kafka/MinIO 连通和真实读写。
3. 完成学生、教师、科研、合规、运营、管理员全角色浏览器主流程和越权矩阵。
4. 完成并发重放、导出审批/下载/清理、故障注入、备份恢复和容量验证。
5. 将全部证据绑定时间、命令、退出码、工作区状态和产物哈希，再依据 `docs/plan/18-deployment-operations.md` 重新作 Go/No-Go 判定。
