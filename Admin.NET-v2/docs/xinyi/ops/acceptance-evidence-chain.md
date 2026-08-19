# 心忆轻训 · 验收证据链与周报去幻觉规程

> **钉内铁律**：无招可以拍板，验收不能无证。  
> **状态三分离**：`体感` ≠ `候选完成(agent_proposed)` ≠ `验收完成(verifier_status)`。  
> **禁止**：把「单测绿 / 能登录」写成「业务闭环已完成 / 可正式运营」。

| 项 | 值 |
|---|---|
| 文档类型 | 组织流程 / 验收防漂移 |
| 适用范围 | V1.1 试点与本会话工程交付 |
| 最近证据刷新 | 2026-08-19（本机） |
| 当前发布状态 | [仓库统一状态账本](../../../../docs/CURRENT-STATUS.md)：**No-Go** |
| 关联 | [e2e-handtest-checklist.md](./e2e-handtest-checklist.md)、[pilot-seed-reseed.md](./pilot-seed-reseed.md)、ADR-01 |

---

## 1. 体感输入化（老板/业务反馈 → 可勾选项）

体感不得停留在聊天里，必须落成 **可复现步骤 + 期望 + 证据位**。

| 体感原文（示例） | 输入化验收项 | 证据类型 | 责任角色 |
|---|---|---|---|
| 「学生登不进去业务」 | SM2 登录 `xinyi_student_ready` → `GET /api/xinyi/client/me` 返回 participant | API JSON `code=200` + `participantNo` | 后端 DRI |
| 「有数据却说没档案」 | DB 有 `userid` 行 + API 仍 400 → 查 ClearFilter/DataScope | SQL 行 + API message | 架构/后端 |
| 「系统能跑了」 | 手测清单 B1–B5 全 ✅ | 勾选表 + 截图可选 | 测试/产品 |
| 「可以正式运营了」 | 供应链 High/Critical=0 + 手测 B+C+D+E 主路径 ✅ + 补种/迁移 ✅ + 锁库写保护 + 故障恢复 | 完整证据包签字 | 项目负责人 |
| 「性能卡」 | Today 热路径 SQL 次数 ≤ 约定上界（见性能 A/B） | 次数估计单测 + 可选 SQL 日志 | 后端 DRI |
| 「训练数据怕被改」 | 签名不匹配拒收 + 审计 | 单测 + 一次故意改 Trial 抓包 | 后端+前端 |

**规则**：每条体感必须能回答——  
1) 谁测？ 2) 怎么复现？ 3) 什么叫过？ 4) 证据贴在哪？

---

## 2. 证据链等级（由弱到强）

| 等级 | 名称 | 算完成？ | 示例 |
|---|---|---|---|
| L0 | 口头/周报叙述 | **否** | 「应该没问题」 |
| L1 | 代码存在 | **否** | git 有文件 |
| L2 | 编译通过 | **部分** | `dotnet build -f net10.0` 0 error |
| L3 | 自动化测试 | **部分** | `FullyQualifiedName~XinYi` Passed |
| L4 | 运行时 API 烟测 | **部分** | 真库 + token + 接口 200/预期 400 |
| L5 | 浏览器主路径手测 | **业务候选** | e2e 清单 B 段 |
| L6 | 多角色矩阵 + 补种 + 锁库 | **试点验收** | 清单 B+C+D+E+F |

**周报只允许写到「当前最高证据等级」**，禁止跨级宣称。

---

## 3. 本会话交付 · 证据账本（防幻觉）

### 3.0 当前有效机器证据（本机 2026-08-19）

| 声明 | 证据 | 等级 | verifier |
|---|---|---|---|
| SDK 基线 | 根目录与后端目录 `dotnet --version` 均为 **10.0.303** | L2 | 命令输出 |
| 后端构建 | Application 0 error / 766 warnings；全解决方案 0 error / 52 warnings | L2 | 命令输出 |
| XinYi 自动化 | **506 passed / 0 failed / 3 Live skipped** | L3 | 命令输出 |
| 配置安全自动化 | 数据库启动与仓库配置安全测试 **6 passed / 0 failed** | L3 | 命令输出 |
| 前端非安全门 | TypeScript、ESLint、作用域 Prettier、138 API 键、生产构建通过 | L2/L3 | 命令输出 |
| NuGet 供应链门 | `SSH.NET 2025.1.0` High；严格门禁 5 errors | **FAIL** | 官方审计输出 |
| npm 供应链门 | 49 项（2 Critical / 21 High / 22 Moderate / 4 Low）；`audit:prod` exit 1 | **FAIL** | 官方审计输出 |
| 真实运行/浏览器 | PostgreSQL/Redis/Kafka/MinIO、Live HTTP、浏览器、并发/故障/恢复未运行 | 未达 L4-L6 | — |
| 正式运营 | **No-Go** | 禁止宣称 | 当前状态账本 |

### 3.1 机器证据（本机 2026-07-24 历史快照，已被 §3.0 覆盖）

| 声明 | 证据 | 等级 | verifier |
|---|---|---|---|
| SDK 可用 | `dotnet --version` → **10.0.302**（计划写 10.0.301 为 patch 漂移，非阻断） | L2 | 命令输出 |
| XinYi 单测绿 | `dotnet test ... --filter FullyQualifiedName~XinYi` → **Passed 349 / Failed 0 / Skipped 3** | L3 | 命令输出 |
| Application 可构建 | `dotnet build ...Application.csproj -f net10.0` → **0 error** | L2 | 历史会话输出 |
| 测试库网络 | 由环境所有者提供的 PostgreSQL/Redis 地址可达（会话内 Test-NetConnection，证据中不记录凭据） | L4 前置 | 会话记录 |
| DB 连接成功 | 后端日志「数据库连接成功」 | L4 前置 | 会话日志 |
| 学生登录 | SM2 加密密码 + `/api/sysAuth/login` → code 200 | L4 | 会话脚本 |
| me/today/consent/scale/ranking/report | 在 ClearFilter 修复后 → code 200 | L4 | 会话脚本 |
| 门控 device→baseline | 设备检测后 gating=baseline；有 T0 种子后应可过 baseline | L4 部分 | 会话脚本 |
| startSession 全成功 | **未在修复后完整复验**（需重启后端 + 设备 + T0） | **未达 L4 全绿** | — |
| 浏览器闭环 | **未手测** | **未达 L5** | — |
| 正式运营 | **未达 L6** | **禁止宣称** | — |

### 3.2 工程交付 · 历史候选完成项（2026-07-24）

以下仅 **候选完成**，须对照等级，不得写成「已验收」。

| 主题 | 候选状态 | 最高证据 | 仍缺 |
|---|---|---|---|
| ADR-01 学生隔离 | 候选 | L3 + 部分 L4 | 浏览器；HTTP A≠B Live |
| ClearFilter 热路径 | 候选 | L3 + 部分 L4 | 全 Client* 再扫 |
| HMAC v2 同构 | 候选 | L3 | 浏览器上传一轮 |
| 性能 B 计划批量+WhenAll | 候选 | L3（次数单测） | 生产 APM |
| T0 种子/库补行 | 候选 | L4 SQL count | 重启后 startSession |
| 手测清单 / 补种手册 | 已有文档 | L1 | 人工勾选 |

### 3.3 明确 **未完成**（周报必须带）

1. NuGet `SSH.NET 2025.1.0` High 尚未治理；严格门禁当前拒绝构建。
2. npm 生产依赖 2 Critical / 21 High 尚未治理；`pnpm run audit:prod` 当前拒绝。
3. 浏览器 E2E 清单 B1–B14 未在 2026-08-19 当前代码快照重新勾选。
4. 3 个 Live HTTP 角色隔离测试仍 skipped，尚未取得当前环境证据。
5. PostgreSQL/Redis/Kafka/MinIO、跨用户 HTTP 越权、并发重放、故障与恢复演练未执行。
6. 正式运营 / 生产部署未验收；Docker 仍按仓库契约忽略。

---

## 4. 周报去幻觉模板（复制即用）

```markdown
## 心忆轻训周报 · YYYY-WW
**报告人**：  
**证据截止**：YYYY-MM-DD HH:mm（时区）

### 一、本周只写有证据的
| 事项 | 证据等级 L? | 命令/链接/清单行号 | 结果摘要 |
|---|---|---|---|
| 例：XinYi 单测 | L3 | `dotnet test --filter FullyQualifiedName~XinYi` | Passed N / Failed 0 |

### 二、候选完成（未验收）
- [ ] …

### 三、验收完成（须 L5+ 或书面签字）
- [ ] …

### 四、体感输入（原话保留）
> 「粘贴老板/业务原话」  
**转验收项**：见 §1 表 ID=___  
**当前状态**：未测 / 候选 / 通过 / 失败  

### 五、风险与未覆盖（禁止省略）
- …

### 六、禁止出现的句子（幻觉词）
- ❌ 应该没问题 / 理论上可以 / 基本完成 / 可以上线了（无 L6）
- ❌ 全量通过（实际只跑了 Domain）
- ❌ 业务闭环完成（仅 API 烟测）
```

---

## 5. 验收状态机（防漂移）

```text
体感录入 → 写入 §1 表
    ↓
agent_proposed_status = 候选完成（写清最高 L 级）
    ↓
跑证据（L2→L3→L4→L5）
    ↓
verifier_status =
  - PASS：证据贴齐 + 勾选人签字
  - FAIL：保留失败原文 + 复现步骤
  - BLOCKED：缺环境（库/账号/补种）
```

**禁止**：用新体感覆盖旧失败而不保留原文。

---

## 6. 最小「本周可宣称」口径（ONE 页）

当前周报 **只允许** 写：

> 后端 SDK **10.0.303**；XinYi 自动化 **506 passed / 0 failed / 3 Live skipped**；
> 前端非安全本地门通过；NuGet 与 npm High/Critical 供应链门正确拒绝；
> **真实中间件、浏览器主路径、并发/恢复与正式运营未验收，当前 No-Go**。

若要写「试点可开」：必须先使 NuGet/npm 生产依赖 High/Critical 为 0，再附上 [e2e-handtest-checklist.md](./e2e-handtest-checklist.md) 的当前版本完整证据；旧截图和旧 33/33 记录不可复用。

---

## 7. 与代码/计划同步义务

| 触发 | 动作 |
|---|---|
| 宣称等级变化 | 更新本文件 §3 账本日期与数字 |
| 计划 v2.x 纪要 | 只写有 L2+ 证据的句子；运营句绑 L5/L6 |
| Review REQUEST CHANGES | 关闭前必须有对应测试输出行 |

---

## 8. 本文件维护

- **Owner（DRI）**：项目技术负责人  
- **更新频率**：每次准备对外说「完成/可运营」之前强制更新  
- **审计**：任何 L0 叙述进入周报 = 流程违规
