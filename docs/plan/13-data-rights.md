# 13 个人数据管理与数据权利

> 规范来源：`BLUE.MD` §15 个人数据管理。

## 1. 可见性矩阵（战术冻结）

学生可见：自己的训练记录摘要、成长反馈、测评完成状态、签署过的知情同意、数据使用说明、数据导出/删除申请状态。

学生默认不可见：RCT 分组详情、原始 Trial 全量数据、教师标注、风险算法细节、研究员备注、其他同学数据。

## 2. 数据权利入口

```text
我的数据
├── 查看授权状态
├── 查看知情同意记录
├── 申请导出个人数据
├── 申请删除个人数据
├── 申请退出研究
└── 联系项目组
```

## 3. 数据申请流程（工单流，已落地）

```text
学生提交申请（`XyDataRequestInput`，C 端表单 el-form.validate Fail Fast）
→ 系统记录（`xy_data_request`）
→ 合规审批（`ComplianceAppService data-request/approve`）
→ 按类型执行真实动作（`ExecuteApprovedDataRequest`）：
   导出 → 生成 `PersonalData:{participantId}` ExportJob（Processing）→ Worker 生成数据包 → 通知学生
   删除 → 被试 Frozen
   退出 → 被试 Withdrawn + 同意 Withdrawn + 停用个人计划
→ 全链写审计
```

- 导出数据包走既有导出合规链：私有目录 + 鉴权下载 + 水印 + 过期清理（见 `18-delivery-acceptance.md`）。
- 申请提交入口受锁库写保护约束（`data-request` 写路径前置 `EnsureProjectWritable`）。

## 4. 战术红线

- 数据删除采用**冻结/匿名化**而非物理删除（追加型表 Trial/审计不可物理删除）；退出停训不删历史锁库数据。
- 学生端所有文案保持非诊断化；申请状态变更通过消息中心通知。
- 前端：`views/xinyi-client/data/index.vue`；端点：`client/data-request` + `client/data-request/page`（状态查询）。
