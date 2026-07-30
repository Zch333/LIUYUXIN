# 05 C 端学生系统

> 规范来源：`BLUE.MD` §7 C 端 PC Web 学生系统。

## 1. 导航结构（战术冻结）

```text
今日任务 / 训练中心（五类任务 + 呼吸休息）/ 测评中心（T0/周测/T1/T2/T3/体验反馈）
我的成长（星尘/勋章/等级/连续训练/匿名排行榜）/ 个人报告 / 消息中心 / 知情同意 / 帮助与支持 / 个人数据管理
```

## 2. 今日任务页：门控状态机（核心战术）

学生登录后只需知道"今天该做什么"。后端单接口聚合返回（`规范.md` §1.4：严禁前端分头请求用户/训练/量表接口）。

**gatingStep 八态**（纯函数 `XyConsentGating.ResolveGatingStep(...)` 判定，已落地）：

```text
consent → guardian → risk_rest → device_check → baseline → training → completed → finished
```

| 状态 | 首页展示 |
| --- | --- |
| 未签署知情同意（consent） | 只显示同意流程，不显示训练 |
| 未成年人待家长同意（guardian） | 等待/录入授权提示 |
| 风险休息建议（risk_rest） | 显示休息建议，暂停高负荷训练 |
| 未完成设备检测（device_check） | 提示先完成设备检测 |
| 未完成基线测评（baseline） | 提示完成 T0 |
| 今日未训练（training） | "一键开始今日训练" |
| 今日已训练（completed） | 结果和星尘反馈 |
| 项目已完成（finished） | 阶段总结和随访任务 |

## 3. 页面清单（52 页中的学生端 10 页，已落地）

`views/xinyi-client/`：today / training-center / scale-center / growth / report / consent / data / device-check / help / message-center。

- `today/index.vue` 按 `gatingStep` 动态渲染并一键跳转。
- `scale-center` 真实逐题作答弹窗，全部作答后才可提交。
- `message-center` 消费 `client/notification/list|read|read-all`（27A-G5 已落地）。
- `report` 含匿名排行榜 `client/ranking`（同班/同项目匿名榜，保留项 #18 已落地）。
- `data` 个人数据申请页 `el-form.validate` Fail Fast 校验（保留项 #14 配套）。

## 4. 战术红线

- **聚合返回**：今日任务页数据由 `GET /api/xinyi/client/today` 单接口组装返回。
- **非诊断化**：学生可见文案禁止临床判定语；测评反馈只允许 BLUE §12.3 的允许句式。
- **不可见数据**：RCT 分组详情、原始 Trial 全量、教师标注、风险算法细节、研究员备注、他人数据（BLUE §15.1）。
- HRV 学生端仅可见"已记录/未记录"状态（见 `09-hrv.md`）。
- 布局：`ClientLayout.vue` 学生端布局；训练页使用沉浸式 `TrainingLayout.vue` + `TrainingShell.vue`。
