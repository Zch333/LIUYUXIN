# 心忆轻训合规导出闭环设计

## 背景

`xinyi_implementation_plan.md` 3.12 保留项中，合规导出链仍缺少服务端文件加密、过期物理清理、Worker 可观测性和个人数据导出链路收口。当前代码事实显示：

- `XyExportJobWorker` 已能按 `DatasetType` 生成脱敏 CSV，并将 `FileUrl` 写入 `XyExportJob`。
- `ResearchAppService.DownloadExport` 与 `ComplianceAppService.DownloadExport` 已通过私有目录路径校验、状态校验、过期校验和下载日志保护下载入口。
- `ComplianceAppService.ExecuteApprovedDataRequest` 已将个人数据导出申请转为 `XyExportJob(DatasetType = PersonalData:{participantId})`，不是完全缺失链路。

本设计选择最小闭环增强：服务端加密存储，授权下载时透明解密为普通 CSV。

## 目标

1. 导出文件在服务器私有目录中不再以明文 CSV 保存。
2. 科研端和合规端下载体验保持不变，仍下载普通 CSV。
3. 过期导出文件被后台任务物理清理，数据库记录保留用于审计。
4. 导出生成失败可定位，审计对外脱敏，不泄露内部堆栈。
5. 个人数据导出申请进入同一导出生成、下载、清理、审计链路。

## 非目标

- 不新增数据库字段或迁移脚本。
- 不升级 NuGet 依赖。
- 不把客户端下载文件改成加密包。
- 不改 Docker、权限模型、菜单结构或 API 路由。
- 不重构整个导出域为独立微服务。

## 方案

### 1. 加密存储

在 `XyExportJobWorker.GenerateExportFile` 中保留现有数据集构造和 CSV 生成逻辑，但写盘前使用 .NET 内置 AES 加密。

文件命名从：

```text
xy_export_{jobId}_{datasetType}_{timestamp}.csv
```

改为：

```text
xy_export_{jobId}_{datasetType}_{timestamp}.csv.enc
```

`FileUrl` 继续保存私有目录相对路径，指向 `.csv.enc` 文件。加密密钥优先从配置或环境变量读取；未配置时 Fail Fast，让导出任务失败并记录审计，避免形成“看似加密、实际弱保护”的假安全。

### 2. 下载解密

`ResearchAppService.DownloadExport` 与 `ComplianceAppService.DownloadExport` 保持现有权限、状态、过期和路径越界校验。校验通过后读取 `.csv.enc`，在内存中解密为 UTF-8 CSV 字节，并返回：

```text
Content-Type: text/csv; charset=utf-8
FileDownloadName: *.csv
```

旧的明文 `.csv` 文件可作为兼容读取路径：如果 `FileUrl` 不是 `.enc`，仍按原逻辑返回。这样可以兼容已生成但尚未过期的历史导出文件。

### 3. 过期清理

新增 Sundial Worker：`XyExportCleanupWorker`。

扫描条件：

```text
Status = Completed
FileUrl IS NOT NULL
ExpireTime < Now
```

清理动作：

- 解析并校验私有路径。
- 删除对应物理文件。
- 记录 `XyAuditEvent(Action = ExportExpiredFileCleaned)`。
- 不删除 `XyExportJob`，不清空 `FileUrl`，让审计页面仍能看到“曾经生成，现已过期不可下载”的记录。

如果文件已不存在，清理任务应记录幂等审计或安静跳过；不得抛出导致整批停止。

### 4. Worker 可观测性

`XyExportJobWorker` 生成失败时：

- `XyExportJob.Status` 置为 `Closed`，`FileUrl` 清空。
- 审计摘要包含 `JobId`、`DatasetType`、异常类型和异常消息哈希。
- 内部日志记录异常消息，便于排障。
- 不把堆栈、连接串、物理路径或敏感数据写入面向页面的审计摘要。

### 5. 个人数据导出链路

沿用现有链路：

```text
学生 SubmitDataRequest(Export)
-> 合规端 ApproveDataRequest
-> 创建 XyExportJob(DatasetType = PersonalData:{participantId}, Status = Processing)
-> XyExportJobWorker 生成加密文件
-> 合规端下载
-> 过期清理
```

增强点：

- 个人数据导出生成成功后，导出任务进入 `Completed`。
- 生成失败后，导出任务进入 `Closed`，审计保留失败摘要。
- 数据申请记录保留审批状态，不在导出文件生成时修改为“已删除”或“已退出”等其他语义。

## 安全边界

- 加密密钥不写入代码、不写入日志、不返回前端。
- 路径解析必须继续限制在 `App_Data/xinyi-export` 下。
- 下载仍必须经过角色和项目范围校验。
- 对外错误信息保持脱敏，内部诊断信息进入日志。
- 明文 CSV 只在内存中短暂存在，不落盘。

## 测试与验证

后端验证：

1. `dotnet --version` 输出 `10.0.301`。
2. `dotnet build Admin.NET.Application.csproj -f net10.0` 通过。
3. 人工或单元级验证 AES 加密后文件内容不是明文 CSV。
4. 下载接口返回普通 CSV，下载日志正常写入。
5. 过期清理任务删除 `.csv.enc` 文件，导出记录仍可分页查询。
6. 未配置密钥时导出任务失败且审计不泄露内部细节。

前端验证：

1. `pnpm run build` 通过。
2. 科研端和合规端导出列表仍显示 `ready` 状态。
3. 下载按钮无需改变交互即可下载普通 CSV。

## 回滚方案

如果加密下载出现问题，可回滚到明文 CSV 生成逻辑：

- 将 Worker 写盘逻辑恢复为 `.csv`。
- 下载接口走原 `PhysicalFileResult`。
- 保留清理 Worker 也可继续删除过期 `.csv` 文件。

回滚不涉及数据库结构变更。

## 实施记录

2026-07-07 已按本设计落地最小闭环增强：

- `XinYi/Shared/XyExportFileStore.cs`：集中处理私有路径校验、AES 静态加密、透明解密、旧 CSV 兼容读取与过期删除。
- `XinYi/Job/XyExportJobWorker.cs`：导出文件改为 `.csv.enc` 加密存储，失败审计增加异常类型与消息哈希。
- `ResearchAppService.DownloadExport` / `ComplianceAppService.DownloadExport`：授权下载时透明解密为普通 CSV。
- `XinYi/Job/XyExportCleanupWorker.cs`：每 10 分钟扫描并清理过期导出物理文件，保留数据库审计记录。

验证：`C:\Program Files\dotnet\dotnet.exe build Admin.NET\Admin.NET.Application\Admin.NET.Application.csproj -f net10.0` 已通过，关键结果为 `0 个错误`。
