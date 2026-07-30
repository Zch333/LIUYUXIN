# Xinyi Export Compliance Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Make XinYi export files encrypted at rest, transparently decrypted on authorized download, cleaned after expiry, and auditable without leaking internals.

**Architecture:** Keep the existing `XyExportJob` table, routes, and approval flow. Add a focused shared export-file helper for encryption/path logic, update the existing export worker and download endpoints to use it, and add a small Sundial cleanup worker.

**Tech Stack:** .NET 10, C# 14-compatible syntax, Furion Dynamic API, SqlSugar, Sundial jobs, built-in AES/SHA-256 APIs.

## Global Constraints

- Use `C:\Program Files\dotnet\dotnet.exe` and verify SDK `10.0.301`.
- Do not add database fields, migrations, dependencies, Docker changes, menu changes, permission model changes, or route changes.
- Do not hardcode encryption secrets; read them from configuration/environment and fail fast if missing.
- Do not write plaintext CSV to disk.
- Keep file paths restricted under `App_Data/xinyi-export`.
- Keep user-facing errors and audit summaries脱敏; no stack traces, connection strings, secrets, or physical paths in audit summaries.
- Preserve existing frontend download behavior.

---

### Task 1: Shared Export File Helper

**Files:**
- Create: `Admin.NET-v2/Admin.NET/Admin.NET.Application/XinYi/Shared/XyExportFileStore.cs`
- Test: build validation in Task 4

**Interfaces:**
- Produces: `XyExportFileStore.EncryptAndWriteAsync(string relativeDirectory, string fileNameWithoutEncryptionSuffix, string plainText, CancellationToken cancellationToken) : Task<string>`
- Produces: `XyExportFileStore.ReadForDownloadAsync(string fileUrl, CancellationToken cancellationToken) : Task<XyExportDownloadFile>`
- Produces: `XyExportFileStore.DeleteIfExists(string fileUrl) : bool`
- Produces: `XyExportFileStore.IsEncryptedFile(string fileUrl) : bool`
- Produces: `XyExportFileStore.ResolvePrivateExportPath(string fileUrl) : string`
- Produces: `XyExportDownloadFile(byte[] Content, string FileName, string ContentType)`

- [x] **Step 1: Create helper**

Create a sealed static helper that:

```csharp
namespace Admin.NET.Application;

public sealed record XyExportDownloadFile(byte[] Content, string FileName, string ContentType);

public static class XyExportFileStore
{
    private const string ExportRootDirectoryName = "xinyi-export";
    private const string EncryptionSuffix = ".enc";
    private const string KeyEnvironmentVariable = "XINYI_EXPORT_AES_KEY";
    private const string KeyConfigurationPath = "XinYi:Export:AesKey";

    public static async Task<string> EncryptAndWriteAsync(
        string relativeDirectory,
        string fileNameWithoutEncryptionSuffix,
        string plainText,
        CancellationToken cancellationToken);

    public static async Task<XyExportDownloadFile> ReadForDownloadAsync(
        string fileUrl,
        CancellationToken cancellationToken);

    public static bool DeleteIfExists(string fileUrl);

    public static bool IsEncryptedFile(string fileUrl);

    public static string ResolvePrivateExportPath(string fileUrl);
}
```

Implementation rules:

- `EncryptAndWriteAsync` writes only `.enc` files.
- AES mode uses `Aes.Create()`, random IV, CBC mode, PKCS7 padding.
- File format is ASCII magic `XYENC1`, then IV length, IV, ciphertext.
- Key is SHA-256 of config/env key material so operators can provide a long passphrase without changing schema.
- `ReadForDownloadAsync` returns plaintext bytes for `.enc`, and legacy bytes for old `.csv`.
- `ResolvePrivateExportPath` rejects fully qualified paths and `..`, then verifies the final path starts with the export root.

- [x] **Step 2: Build**

Run:

```powershell
& 'C:\Program Files\dotnet\dotnet.exe' build Admin.NET\Admin.NET.Application\Admin.NET.Application.csproj -f net10.0
```

Expected: compile succeeds or only reports unrelated existing warnings.

### Task 2: Encrypt Export Generation and Improve Failure Audit

**Files:**
- Modify: `Admin.NET-v2/Admin.NET/Admin.NET.Application/XinYi/Job/XyExportJobWorker.cs`

**Interfaces:**
- Consumes: `XyExportFileStore.EncryptAndWriteAsync(...)`
- Produces: `XyExportJob.FileUrl` ending in `.csv.enc`

- [x] **Step 1: Replace plaintext write**

Change `GenerateExportFile` from `File.WriteAllTextAsync` to:

```csharp
var fileName = $"xy_export_{job.Id}_{SafeFilePart(job.DatasetType)}_{DateTime.Now:yyyyMMddHHmmss}.csv";
return await XyExportFileStore.EncryptAndWriteAsync(relativeDirectory, fileName, csv, stoppingToken);
```

- [x] **Step 2: Improve failure audit**

In the `catch`, set `Status = Closed`, clear `FileUrl`, and write a sanitized summary:

```csharp
var messageHash = HashDiagnosticMessage(ex.Message);
Summary = $"导出任务 {job.Id} 数据集 {SafeAuditValue(job.DatasetType)} 生成失败：{ex.GetType().Name}; MessageHash={messageHash}"
```

Add private helpers:

```csharp
private static string HashDiagnosticMessage(string message);
private static string SafeAuditValue(string value);
```

- [x] **Step 3: Build**

Run the Application build and expect `0 个错误`.

### Task 3: Transparent Download Decryption

**Files:**
- Modify: `Admin.NET-v2/Admin.NET/Admin.NET.Application/XinYi/Contexts/Compliance/Services/ComplianceAppService.cs`
- Modify: `Admin.NET-v2/Admin.NET/Admin.NET.Application/XinYi/Contexts/ParticipantManagement/Services/ResearchAppService.cs`

**Interfaces:**
- Consumes: `XyExportFileStore.ReadForDownloadAsync(...)`
- Consumes: `XyExportFileStore.ResolvePrivateExportPath(...)`

- [x] **Step 1: Compliance download**

Replace the direct `PhysicalFileResult` return with:

```csharp
var download = await XyExportFileStore.ReadForDownloadAsync(exportJob.FileUrl, CancellationToken.None);
return new FileContentResult(download.Content, download.ContentType)
{
    FileDownloadName = download.FileName
};
```

Keep all existing project access, status, expiry, download-log, and audit checks before reading the file.

- [x] **Step 2: Research download**

Apply the same transparent download pattern in `ResearchAppService.DownloadExport`.

- [x] **Step 3: Replace duplicated private path resolver**

Make both services call `XyExportFileStore.ResolvePrivateExportPath` where a private path is still needed, or remove now-unused local resolver methods.

- [x] **Step 4: Build**

Run the Application build and expect `0 个错误`.

### Task 4: Expired File Cleanup Worker and Verification

**Files:**
- Create: `Admin.NET-v2/Admin.NET/Admin.NET.Application/XinYi/Job/XyExportCleanupWorker.cs`
- Modify: `docs/superpowers/specs/2026-07-07-xinyi-export-compliance-design.md`
- Modify: `xinyi_implementation_plan.md` only if implementation facts materially change the documented retained item status.

**Interfaces:**
- Consumes: `XyExportFileStore.DeleteIfExists(fileUrl)`

- [x] **Step 1: Create cleanup worker**

Create a Sundial worker:

```csharp
[JobDetail("xy_export_cleanup_worker", Description = "心忆轻训过期导出清理", GroupName = "xinyi", Concurrent = false)]
[PeriodMinutes(10, TriggerId = "xy_export_cleanup_trigger", Description = "每10分钟清理过期导出文件")]
public class XyExportCleanupWorker : IJob
```

Query:

```csharp
var jobs = await db.Queryable<XyExportJob>()
    .Where(u => u.Status == XyReviewStatusEnum.Completed)
    .Where(u => u.ExpireTime != null && u.ExpireTime < DateTime.Now)
    .Where(u => u.FileUrl != null && u.FileUrl != string.Empty)
    .Take(20)
    .ToListAsync();
```

For each job, delete the file if present and write `XyAuditEvent(Action = "ExportExpiredFileCleaned")`.

- [x] **Step 2: Update design status note**

Append a short implementation note to the design spec with the final file anchors and verification results.

- [x] **Step 3: Verify backend**

Run:

```powershell
& 'C:\Program Files\dotnet\dotnet.exe' --version
& 'C:\Program Files\dotnet\dotnet.exe' build Admin.NET\Admin.NET.Application\Admin.NET.Application.csproj -f net10.0
```

Expected key lines:

```text
10.0.301
0 个错误
```

- [x] **Step 4: Verify frontend**

Run:

```powershell
C:\D\WORK\environment\nvm\nvm\v24.14.1\pnpm.cmd run build
```

Expected key line:

```text
✓ built
```

- [x] **Step 5: Final diff review**

Run:

```powershell
git -C C:\D\WORK\NewP\LIUYUXIN diff --stat
git -C C:\D\WORK\NewP\LIUYUXIN diff --check
```

Expected: no whitespace errors.

## Self-Review

- Spec coverage: AES static encryption, transparent download, expired cleanup, failure audit, and personal-data export chain are covered.
- Placeholder scan: no TBD/TODO placeholders are allowed in implementation.
- Type consistency: all helper method names are defined in Task 1 and consumed by later tasks.
