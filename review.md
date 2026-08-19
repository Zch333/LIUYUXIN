# LIUYUXIN `Zch333` 分支代码审阅报告

> **文档状态：历史审阅快照。** 本报告中的 495 tests、CI、类型检查、代码缺陷和发布判断均绑定当时分支快照，必须对当前代码逐项复验，不能继续当作现存事实。2026-08-19 当前基线与阻断项见 [`docs/CURRENT-STATUS.md`](docs/CURRENT-STATUS.md)：SDK `10.0.303`，正式发布 **No-Go**。

## 一、审阅结论

**结论：有条件不通过。暂不建议把当前版本直接作为受保护生产基线发布。**

当前版本已经解决了一批明显问题，包括：

* XYENC3 终止帧语义；
* 导出明文不落盘；
* API 扁平聚合重名防线；
* IndexedDB 从全量清空重写改为单记录操作；
* 前后端分离部署下的下载 URL；
* 下载审计的 Started / Completed / Aborted 状态。

最近提交说明声称后端 XinYi 测试通过 495 项、前端构建成功，但这些结果目前主要来自提交者自述，GitHub CI 对目标分支并未形成有效自动门禁。

本次独立审阅仍发现：

| 等级      | 数量 | 结论                                              |
| ------- | -: | ----------------------------------------------- |
| P0 发布阻断 |  2 | CI 不覆盖目标分支；XYENC1 CBC 多密钥试解存在错误密钥被接受的风险         |
| P1 高优先级 |  5 | 管道取消竞态、多标签页重复补传、跨账号缓存、下载审计悬挂、缺少 TypeScript 类型检查 |
| P2 改进项  |  3 | 正则静态扫描脆弱、审计时间语义、前端测试基建缺失                        |

---

# 二、具体需求

## 2.1 业务需求

从现有代码结构和领域命名判断，系统主要覆盖以下业务：

1. 被试或学生执行心理训练任务；
2. Trial 级训练数据离线保存与补传；
3. 科研人员管理项目、被试、随机分组和数据导出；
4. 合规人员审批导出、处理数据主体访问请求；
5. 管理员查看审计事件；
6. 导出文件采用受控加密存储和授权下载；
7. 支持密钥轮换、历史文件兼容和下载审计。

后端采用 .NET、SqlSugar 等技术，前端采用 Vue 3、TypeScript、Element Plus 和 Vite。

## 2.2 非功能需求

结合代码实现，核心非功能需求应明确为：

### 数据完整性

* 训练 Trial 数据不能因断网、刷新、多标签页或容量限制而静默丢失。
* 同一 Session 的重复补传必须幂等。
* 导出密文被修改、截断、拼接或挪用时必须拒绝解密。

### 权限与通道隔离

* 科研导出和个人数据访问请求不能互相穿透。
* API 调用不能因前端对象重名而路由到错误限界上下文。
* 离线缓存不能被另一账号或另一租户错误补传。

### 可审计性

* 区分“开始下载”和“服务端传输结束”。
* 下载失败、客户端中断和审计写入失败不能永久停留在未知状态。
* 审计时间应统一使用 UTC 或明确时区。

### 可发布性

* 目标分支的每次提交及 PR 都必须自动执行：

  * 后端编译；
  * 后端领域测试；
  * 前端 ESLint；
  * Vue/TypeScript 类型检查；
  * 前端单元测试；
  * 生产构建。

---

# 三、需求应用场景

## 场景 A：学校或实验室网络不稳定

学生完成一次训练后网络中断。浏览器必须先安全缓存 Session，网络恢复后继续上传。即使同时打开两个标签页，也不能出现重复上传、已完成记录复活或数据丢失。

## 场景 B：共享教室设备切换账号

账号 A 离线产生了待同步数据，退出后账号 B 登录。账号 B 不应看到、阻塞于或上传账号 A 的缓存。

## 场景 C：科研导出

科研人员申请脱敏数据集。服务端审批后生成加密文件，下载必须绑定项目、任务和数据集 AAD，并记录实际传输状态。

## 场景 D：个人信息访问请求

合规人员为数据主体导出个人数据。该文件不得经科研端点下载，也不能与普通科研导出混淆。

## 场景 E：密钥轮换

新文件使用新 KeyId，旧 XYENC3 文件按头部 KeyId 解密；旧 XYENC2 文件可利用 GCM 认证标签试用受控历史密钥；XYENC1 CBC 文件则不能用“哪把钥匙没报错就用哪把”的方式判断密钥。

## 场景 F：前后端分域部署

前端运行于 `app` 域，API 位于独立域名。文件下载、Axios 请求和令牌处理必须命中 API 域，而不是前端静态站点。

---

# 四、关键问题明细

## P0-01：CI 完全未覆盖 `Zch333` 目标分支

### 代码事实

当前工作流只监听：

```yaml
branches: [master, main, develop]
```

该配置同时用于 `push` 和 `pull_request`。因此：

* push 到 `Zch333` 不触发；
* 以 `Zch333` 为目标分支的 PR 不触发；
* 当前审阅分支无法获得自动质量门禁。

### 影响

这是发布流程级阻断问题：

* 最近提交所述的“495 项测试通过”无法由 GitHub Actions 独立复现；
* 错误代码可以在没有任何自动检查的情况下进入目标分支；
* 新增的 API 重名构建检查也无法持续执行。

### 建议修改

```yaml
name: XinYi CI

on:
  push:
    branches:
      - Zch333
      - master
      - main
      - develop
    paths:
      - "Admin.NET-v2/Admin.NET/**"
      - "Admin.NET-v2/Web/**"
      - ".github/workflows/xinyi-ci.yml"

  pull_request:
    branches:
      - Zch333
      - master
      - main
      - develop
    paths:
      - "Admin.NET-v2/Admin.NET/**"
      - "Admin.NET-v2/Web/**"
      - ".github/workflows/xinyi-ci.yml"

  workflow_dispatch:

# Cancel superseded runs on the same branch or pull request.
concurrency:
  group: xinyi-ci-${{ github.workflow }}-${{ github.ref }}
  cancel-in-progress: true

# Keep the default token read-only unless a job explicitly needs more.
permissions:
  contents: read
```

### 验收标准

* push 到 `Zch333` 后工作流自动运行；
* 以 `Zch333` 为 base 的 PR 自动运行；
* 分支保护要求后端和前端两个 job 全部通过后才能合并。

---

## P0-02：XYENC1 CBC 历史文件不能通过遍历密钥选择正确密钥

### 代码事实

当前历史文件读取逻辑对 XYENC2 和 XYENC1 共用：

```csharp
foreach (var candidateKey in XyExportKeyRing.GetDecryptionCandidates())
{
    try
    {
        var plainBytes = XyExportCrypto.Decrypt(
            payload,
            candidateKey,
            associatedData);
        return ...;
    }
    catch (CryptographicException)
    {
    }
}
```

候选列表是活动密钥加所有历史密钥。

但 XYENC1 使用 AES-CBC + PKCS7，没有认证标签或 MAC。

### 根本问题

对于 XYENC2：

* AES-GCM 验签成功可以证明密钥和 AAD 正确；
* 因此遍历少量受控历史密钥是可接受的。

对于 XYENC1：

* CBC 只能判断填充是否恰好合法；
* 错误密钥也可能偶然产生合法 PKCS7 填充；
* 代码可能将随机乱码当成有效明文返回；
* “没有抛异常”不等于“密钥正确”。

提交说明中“以 GCM 验签成功作为匹配依据”只对 XYENC2 成立，不适用于 XYENC1。

### 建议修改

必须分离 V2 与 V1 的处理。

```csharp
var payload = await File.ReadAllBytesAsync(
    physicalPath,
    cancellationToken);

if (format == XyExportCipherFormat.V2)
{
    CryptographicException? lastAuthenticationError = null;

    foreach (var candidateKey in XyExportKeyRing.GetDecryptionCandidates())
    {
        try
        {
            // GCM authentication makes controlled key probing safe for XYENC2.
            var plainBytes = XyExportCrypto.Decrypt(
                payload,
                candidateKey,
                associatedData);

            return new XyExportDownloadStream(
                new MemoryStream(plainBytes, writable: false),
                downloadName,
                CsvContentType);
        }
        catch (CryptographicException ex)
        {
            lastAuthenticationError = ex;
        }
    }

    throw new CryptographicException(
        "The XYENC2 export cannot be authenticated by any configured key.",
        lastAuthenticationError);
}

if (format == XyExportCipherFormat.LegacyV1)
{
    // CBC has no authentication tag. Never select a key by
    // accepting the first candidate that produces valid padding.
    var legacyKey = XyExportKeyRing.ResolveLegacyV1MigrationKey();

    var plainBytes = XyExportCrypto.Decrypt(
        payload,
        legacyKey,
        associatedData: null);

    return new XyExportDownloadStream(
        new MemoryStream(plainBytes, writable: false),
        downloadName,
        CsvContentType);
}

throw new InvalidOperationException(
    "Unsupported export cipher format.");
```

在 Key Ring 中增加唯一、显式的迁移密钥：

```csharp
private const string LegacyV1KeyIdConfigurationPath =
    "XinYi:Export:LegacyV1KeyId";

public static byte[] ResolveLegacyV1MigrationKey()
{
    var keyId = App.Configuration?[
        LegacyV1KeyIdConfigurationPath];

    if (string.IsNullOrWhiteSpace(keyId))
    {
        // Fail closed because an unauthenticated CBC payload
        // cannot safely identify its own encryption key.
        throw new InvalidOperationException(
            "Legacy XYENC1 reading requires an explicit LegacyV1KeyId.");
    }

    return ResolveKeyById(keyId);
}
```

### 补充要求

* XYENC1 只允许在迁移窗口开启；
* 每次成功读取后立即重新加密为 XYENC3；
* 设置下线日期；
* 迁移完成后彻底删除 V1 读取代码。

---

## P1-01：导出管道使用带取消令牌的 `Task.Run`，存在启动期阻塞风险

### 代码事实

当前 `WriteExportV3Async`：

* 创建有界 `Pipe`；
* producer 和 consumer 都通过 `Task.Run(..., cancellationToken)` 启动；
* 再使用 `Task.WhenAll` 等待。

### 风险

当取消令牌在两个任务调度之间被取消时：

1. producer 已经启动并写满有界管道；
2. consumer 因 `Task.Run` 收到已取消令牌而没有执行；
3. producer 等待背压释放；
4. `Task.WhenAll` 无法结束。

此外，这两个操作本质上是异步 I/O，不需要 `Task.Run`。

### 建议修改

先启动 consumer，再直接启动 producer，取消时通知对方，不使用 `Task.Run`。

```csharp
using var linkedCts =
    CancellationTokenSource.CreateLinkedTokenSource(
        cancellationToken);

async Task ConsumeAsync()
{
    Exception? error = null;

    try
    {
        // Start the reader first so the writer can never block
        // before a consumer has begun observing the pipe.
        await XyExportStreamCipher.EncryptStreamToV3Async(
            pipe.Reader.AsStream(leaveOpen: true),
            cipherTempPath,
            keyMaterial,
            associatedData,
            linkedCts.Token);
    }
    catch (Exception ex)
    {
        error = ex;
        linkedCts.Cancel();
        throw;
    }
    finally
    {
        await pipe.Reader.CompleteAsync(error);
    }
}

async Task ProduceAsync()
{
    Exception? error = null;

    try
    {
        await writePlainAsync(
            pipe.Writer.AsStream(leaveOpen: true),
            linkedCts.Token);
    }
    catch (Exception ex)
    {
        error = ex;
        linkedCts.Cancel();
        throw;
    }
    finally
    {
        await pipe.Writer.CompleteAsync(error);
    }
}

// Start the consumer before the producer to avoid a startup
// backpressure deadlock.
var consumer = ConsumeAsync();
var producer = ProduceAsync();

try
{
    await Task.WhenAll(producer, consumer);

    File.Move(
        cipherTempPath,
        physicalPath,
        overwrite: false);

    return Path.Combine(
            normalizedDirectory,
            encryptedFileName)
        .Replace('\\', '/');
}
catch
{
    linkedCts.Cancel();
    DeleteIfExists(cipherTempPath);
    throw;
}
```

### 必须新增测试

* 传入预取消的 CancellationToken；
* producer 运行中取消；
* consumer 运行中失败；
* producer 失败后 consumer 能退出；
* 测试设置短超时，确认不会永久挂起。

---

## P1-02：IndexedDB 修复了跨记录覆盖，但没有解决同一 Session 的多标签页竞态

### 代码事实

当前实现已经改为：

* 单记录 `put`；
* 单记录 `delete`；
* 当前页面内通过 `retryInFlight` 合并重复重试。

但 `retryInFlight` 是当前 JavaScript 页面内变量，不能跨标签页共享。

### 仍然存在的竞态

两个标签页同时补传同一 Session：

1. A 和 B 都读取到同一条缓存；
2. A 上传并 finish 成功，然后删除记录；
3. B 上传或 finish 失败；
4. B 在 catch 中重新 `put` 旧快照；
5. 已经完成并删除的记录重新出现。

还可能造成：

* Trial 重复上传；
* 重复积分或重复统计；
* 后端唯一约束异常；
* 用户持续看到已经完成的数据。

### 前端修改

使用 Web Locks 对跨标签页补传加互斥锁。

```ts
const retryLockName = 'xinyi-training-retry';

const runWithCrossTabRetryLock = async <T>(
	work: () => Promise<T>,
): Promise<T> => {
	if ('locks' in navigator) {
		// Only one tab may replay pending sessions at a time.
		return navigator.locks.request(
			retryLockName,
			{ mode: 'exclusive' },
			work,
		);
	}

	// Older browsers must use an IndexedDB lease with
	// ownerId and expiresAt fields instead of running unlocked.
	return runWithIndexedDbRetryLease(work);
};

let retryInFlight:
	| Promise<PendingSessionRetryResult>
	| undefined;

export const retryPendingSessions =
	(): Promise<PendingSessionRetryResult> => {
		retryInFlight ??= runWithCrossTabRetryLock(
			retryPendingSessionsOnce,
		).finally(() => {
			retryInFlight = undefined;
		});

		return retryInFlight;
	};
```

还要避免失败标签页复活已删除记录：

```ts
const updatePendingSessionIfPresent = async (
	sessionId: LosslessXinyiId,
	patch: Partial<PendingTrainingSession>,
): Promise<boolean> => {
	const db = await openDb();

	try {
		const transaction = db.transaction(
			pendingStoreName,
			'readwrite',
		);
		const store = transaction.objectStore(
			pendingStoreName,
		);
		const request = store.get(sessionId);
		let updated = false;

		request.onsuccess = () => {
			const current =
				request.result as
					| PendingTrainingSession
					| undefined;

			if (!current) {
				// Another tab already completed and deleted it.
				return;
			}

			store.put({
				...current,
				...patch,
				sessionId,
			});
			updated = true;
		};

		await transactionDone(transaction);
		return updated;
	} finally {
		db.close();
	}
};
```

catch 分支改为：

```ts
await updatePendingSessionIfPresent(sessionId, {
	__uploadDone: uploadDone,
	lastRetryAt: Date.now(),
});
```

### 后端要求

即使前端加锁，后端仍必须幂等：

* `uploadSession` 以 `SessionId + TrialIndex` 建唯一索引；
* 重复相同数据返回成功；
* 相同键但内容不同返回冲突；
* `finishSession` 重复调用返回既有完成结果。

---

## P1-03：离线缓存没有账号或租户隔离

### 代码事实

当前 IndexedDB：

* 数据库固定名为 `xinyi-training-cache`；
* store 固定名为 `pendingSessions`；
* 主键只有 `sessionId`；
* 缓存结构没有 userId、participantId、tenantId 或 ownerScope。

### 应用风险

在共享设备上：

* 账号 B 可以看到账号 A 留下的待同步数量；
* A 的积压可能阻止 B 开始训练；
* B 可能使用自己的令牌尝试上传 A 的 Session；
* 即使后端最终拒绝，也会形成隐私泄露和持续失败循环。

### 建议数据结构

```ts
interface PendingTrainingSession {
	ownerScope: string;
	sessionId: LosslessXinyiId;
	createdAt: number;
	__uploadDone?: boolean;
	lastRetryAt?: number;
	[key: string]: unknown;
}

const buildOwnerScope = (
	tenantId: string,
	participantId: LosslessXinyiId,
): string => `${tenantId}:${participantId}`;
```

建议将主键升级为复合字符串：

```ts
const cacheKey = (
	ownerScope: string,
	sessionId: LosslessXinyiId,
): string => `${ownerScope}:${sessionId}`;
```

保存、查询、计数和补传都必须过滤当前 `ownerScope`。

数据库结构变更需要提升 `dbVersion`，并明确处理旧缓存：

```ts
const dbVersion = 2;

request.onupgradeneeded = () => {
	const db = request.result;

	if (db.objectStoreNames.contains(pendingStoreName)) {
		// Legacy unscoped records must not be replayed under
		// an arbitrary newly logged-in account.
		db.deleteObjectStore(pendingStoreName);
	}

	const store = db.createObjectStore(
		pendingStoreName,
		{ keyPath: 'cacheKey' },
	);

	store.createIndex(
		'ownerScope',
		'ownerScope',
		{ unique: false },
	);
};
```

对于无法确定所有者的旧数据，应进入人工恢复流程，不能自动归属当前登录用户。

---

## P1-04：下载审计前置失败会泄漏解密流，并留下永久 `Started`

### 代码事实

科研和合规下载流程都是：

1. 打开并预验签下载流；
2. 插入 `Started` 日志；
3. 写业务审计；
4. 创建 TrackingStream；
5. 返回响应。

合规端代码可见该调用顺序。
科研端使用了相同模式。

### 风险

如果步骤 2 或 3 抛异常：

* `download.Content` 没有被 Dispose；
* 文件句柄可能泄漏；
* 如果 `Started` 已经插入但普通审计失败，TrackingStream 不会被创建；
* 该下载日志将永久停留在 Started。

TrackingStream 自身在终态写入失败时只记录 warning，不重试。

### 建议修改

```csharp
XyExportDownloadStream? download = null;
XyExportDownloadLog? downloadLog = null;
var ownershipTransferred = false;

try
{
    download = await ReadExportForDownload(
        exportJob,
        requestAborted);

    downloadLog = await _downloadLogRep
        .AsInsertable(new XyExportDownloadLog
        {
            ExportJobId = id,
            DownloadUserId = _userManager.UserId,
            DownloadTime = DateTime.UtcNow,
            IpAddress = ResolveClientIp(),
            Status = XyExportDownloadStatusEnum.Started
        })
        .ExecuteReturnEntityAsync();

    await WriteComplianceAudit(
        "ExportDownload",
        null,
        exportJob.ProjectId,
        $"Compliance export download started: ExportJobId={id}");

    var trackedContent =
        new XyExportDownloadTrackingStream(
            download.Content,
            downloadLog.Id,
            _scopeFactory,
            _logger);

    ownershipTransferred = true;

    return new FileStreamResult(
        trackedContent,
        download.ContentType)
    {
        FileDownloadName = download.FileName
    };
}
catch
{
    if (!ownershipTransferred &&
        download is not null)
    {
        // Dispose the verified decrypt stream if response ownership
        // was never transferred to FileStreamResult.
        await download.Content.DisposeAsync();
    }

    if (downloadLog is not null)
    {
        // Prevent an orphaned Started record when pre-response
        // audit processing fails.
        await MarkDownloadAbortedAsync(
            downloadLog.Id,
            transferredBytes: 0);
    }

    throw;
}
```

TrackingStream 的终态幂等也应改为线程安全：

```csharp
private int _finalized;

private async Task FinalizeAsync()
{
    if (Interlocked.Exchange(
            ref _finalized,
            1) != 0)
    {
        return;
    }

    // Continue with the terminal audit update.
}
```

### 还应增加后台修复任务

例如每 10 分钟将超过 30 分钟仍为 Started 的记录标记为 Aborted 或 Unknown：

```csharp
await db.Updateable<XyExportDownloadLog>()
    .SetColumns(log => new XyExportDownloadLog
    {
        Status = XyExportDownloadStatusEnum.Aborted,
        CompletedTime = DateTime.UtcNow
    })
    .Where(log =>
        log.Status == XyExportDownloadStatusEnum.Started &&
        log.DownloadTime < DateTime.UtcNow.AddMinutes(-30))
    .ExecuteCommandAsync();
```

---

## P1-05：前端生产构建不执行完整 TypeScript 类型检查

### 代码事实

当前 `package.json` 的 build 只执行：

```json
"build": "node scripts/check-xinyi-api-keys.mjs && node --max-old-space-size=8192 ./node_modules/vite/bin/vite build"
```

没有 `vue-tsc`、没有 `tsc --noEmit`、没有单元测试。

CI 前端 job 也只是 ESLint 加 Vite build。

仓库使用 TypeScript 6.0.3，但 tsconfig 仍包含当前工具链已经报告问题的 `baseUrl`。

### 影响

Vite 默认只转译 TypeScript，不保证完整类型检查。以下错误可能在构建成功后进入生产：

* API 返回类型错误；
* Vue 模板属性错误；
* 交叉类型调用签名错误；
* null/undefined 路径错误；
* IndexedDB 结构升级错误。

### 建议修改

安装检查工具：

```bash
pnpm add -D vue-tsc vitest fake-indexeddb
```

修改 scripts：

```json
{
  "scripts": {
    "dev": "vite",
    "check:api-keys": "node scripts/check-xinyi-api-keys.mjs",
    "typecheck": "vue-tsc --noEmit --project tsconfig.json",
    "test:unit": "vitest run",
    "build": "pnpm run check:api-keys && pnpm run typecheck && pnpm run test:unit && node --max-old-space-size=8192 ./node_modules/vite/bin/vite build"
  }
}
```

修改 tsconfig：

```json
{
  "compilerOptions": {
    "moduleResolution": "bundler",
    "paths": {
      "/@/*": ["./src/*"]
    },
    "strict": true,
    "noEmit": true
  }
}
```

删除：

```json
"baseUrl": "."
```

CI 中增加独立步骤：

```yaml
- name: Type-check Vue and TypeScript
  run: pnpm run typecheck

- name: Run frontend unit tests
  run: pnpm run test:unit

- name: Production build
  run: pnpm run build
```

不要只把全部检查隐藏在 build 内；独立步骤更容易定位失败原因。

---

# 五、P2 注意点与建议

## P2-01：API 重名检查脚本依赖缩进和正则，可靠性不足

当前脚本假设对象键是：

* 行首一个 Tab 或两个空格；
* 使用 `key:` 语法；
* 不处理 shorthand、方法语法、字符串键、computed key；
* 从对象起始位置扫描到文件结尾，没有真正解析对象边界。

因此格式化或语法变化可能造成漏报或误报。

### 建议

使用 TypeScript Compiler API 解析 AST：

```ts
import ts from 'typescript';

const sourceFile = ts.createSourceFile(
	fileName,
	source,
	ts.ScriptTarget.Latest,
	true,
	ts.ScriptKind.TS,
);

// Walk variable declarations and inspect only the target
// object literal's direct properties.
```

运行时 `mergeApiModules` 防线可以保留，因为它检查真实可枚举键。

---

## P2-02：Completed 的语义是“服务端读到 EOF”，不是“客户端确认收到”

TrackingStream 在内部流返回 0 时标记 Completed。

这能证明服务端执行器读取完毕，但不能严格证明：

* TCP 数据已全部到达客户端应用；
* 浏览器已完成落盘；
* 用户实际打开文件。

建议将状态或文档表述调整为：

* `ServerTransferCompleted`；
* `ServerTransferAborted`。

避免在审计或合规报告中把它解释为“用户已经实际取得全部文件”。

---

## P2-03：时间统一使用 UTC

多个关键位置使用 `DateTime.Now`：

* 下载时间；
* 完成时间；
* 导出过期判断；
* 审批时间。

建议内部统一：

```csharp
var now = DateTime.UtcNow;
```

或在后续数据库模型升级中使用：

```csharp
DateTimeOffset.UtcNow
```

显示层再按用户时区转换。

---

# 六、前端测试建议

至少建立以下单元和浏览器测试：

## IndexedDB 单元测试

使用 `fake-indexeddb`：

1. 保存两条不同 Session，不互相覆盖；
2. upload 成功、finish 失败后保留 `__uploadDone=true`；
3. finish 成功后只删除当前记录；
4. 已删除记录不会被失败标签页重新写回；
5. 不同 ownerScope 相互不可见；
6. 旧版无 ownerScope 数据不会自动归属当前用户。

## Playwright 双标签页测试

1. 两个标签页同时点击补传；
2. 断言只有一个标签页执行 upload；
3. 另一个标签页等待锁；
4. 成功删除后不能复活；
5. 重载页面后数量仍为零。

## API 聚合测试

1. 白名单外重复键使构建失败；
2. `adminApi.auditPage` 指向管理员端点；
3. `complianceApi.auditPage` 指向合规端点；
4. `{ result: null }` 解包为 null；
5. 下载 URL 使用独立 API 域。

---

# 七、后端测试建议

## 密钥轮换测试

* XYENC2 使用活动密钥；
* XYENC2 使用历史密钥；
* XYENC2 所有密钥都失败；
* XYENC1 未配置 `LegacyV1KeyId` 时拒绝；
* XYENC1 只尝试指定密钥；
* 不允许遍历多个 CBC 密钥。

## 管道测试

* 预取消不挂起；
* producer 失败能终止 consumer；
* consumer 失败能终止 producer；
* 取消后临时密文文件被删除；
* 大文件内存占用保持有界。

## 下载审计测试

* 写普通审计失败时解密流被释放；
* Started 日志转为 Aborted；
* Dispose 和 DisposeAsync 并发只终结一次；
* DB 终态写入失败后由修复任务处理；
* EOF 对应 Completed；
* 中途关闭对应 Aborted。

---

# 八、实施优先级

## 第一批：发布前必须完成

1. CI 增加 `Zch333` 分支；
2. 分离 XYENC2 和 XYENC1 密钥选择逻辑；
3. 修复 Pipe 任务启动与取消模型；
4. 下载流程异常时释放流并终结 Started；
5. 增加 `vue-tsc` 类型检查。

## 第二批：上线前完成

1. IndexedDB 跨标签页锁；
2. 防止已删除 Session 被重新写回；
3. 缓存账号或租户隔离；
4. 前端 IndexedDB 单元测试；
5. 后端上传和 finish 幂等验证。

## 第三批：工程治理

1. AST 化 API 重名检查；
2. 统一 UTC；
3. 下载状态名称与审计语义修正；
4. 清理扁平 `xinyiApi`；
5. 制定 XYENC1 下线和重加密计划。

---

# 九、最终评价

当前代码在导出加密、用途隔离、前端 API 模块化和离线缓存方面已经进行了较深入的工程化处理，最近几次提交也确实修正了多个严重缺陷。

但当前版本仍存在两个不能忽略的问题：

1. **目标分支没有真实 CI 门禁；**
2. **无认证 CBC 文件使用多密钥试解，安全假设不成立。**

此外，多标签页补传和跨账号缓存仍未达到“训练数据不能丢、不能串、不能重复”的业务要求。

建议将当前状态定义为：

> 功能实现基本完整，但发布保障和部分安全不变量尚未闭环。完成全部 P0 和 P1 项后，方可进入生产发布验收。
