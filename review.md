# 重新审阅结论

本次按仓库当前默认分支 **`main`** 重新核对。需要先纠正上一版审查：仓库代码已经针对上一轮发现进行了明显整改，因此不能继续沿用旧结论。当前版本已经不是“导出安全存在基础性缺陷”的状态，而是进入了：

> **密码学基础基本合格，但数据治理、状态机、故障恢复和大数据运行模型仍不够成熟的 Beta 阶段。**

本次为公开仓库静态审查，没有完成真实数据库启动、接口动态测试、依赖漏洞扫描和渗透测试。因此：

* 我没有发现可直接定性的 P0/致命远程漏洞；
* 仍有 6 个值得上线前处理的 P1 问题；
* “未发现”不等于“已证明不存在”。

## 更新后的评分

| 维度       |         评分 | 判断                               |
| -------- | ---------: | -------------------------------- |
| 架构与领域边界  |     8.0/10 | Context 拆分和函数式核心方向明确             |
| 密码学与文件安全 |     8.0/10 | AES-GCM、AAD、HMAC 等已正确落地          |
| 权限与审计    |     6.5/10 | 项目隔离较好，但状态转换和审计可信度仍有问题           |
| 隐私与数据治理  |     5.5/10 | 密码学伪匿名化合格，导出字段和删除语义仍不合格          |
| 性能与可靠性   |     5.5/10 | 有 CAS 和行数熔断，但缺 lease、流式导出和原子文件发布 |
| CI 与测试   |     6.0/10 | 有专项 CI，但没有真实数据库与完整集成测试           |
| **综合**   | **6.8/10** | 可内部试用，不建议未经整改直接承载正式敏感科研数据        |

---

# 一、上一版结论中已经失效的部分

## 1. “缺少 `pnpm-lock.yaml`，CI 必然失败”——已不成立

当前仓库已经存在 `Admin.NET-v2/Web/pnpm-lock.yaml`，锁文件版本为 9.0；CI 使用的仍然是：

```bash
pnpm install --frozen-lockfile
```

因此，上一版关于“锁文件不存在”的判断必须撤回。

不过 GitHub Actions 页面目前只显示一次历史运行，页面没有可靠加载出成功或失败状态，所以不能据此声称“当前 CI 已全绿”。([GitHub][1])

## 2. “新导出仍使用 AES-CBC”——已修复

新格式 `XYENC2` 已改为：

```text
MAGIC + 12-byte Nonce + 16-byte Tag + GCM Ciphertext
```

并且使用 AAD 绑定：

```text
ExportJobId
ProjectId
DatasetType
```

密文、Nonce、Tag 或任务上下文被篡改时，GCM 验证会失败。对应单元测试覆盖了密文篡改、Nonce 篡改、错误 AAD、错误密钥等场景。

这部分现在是正确实现。

## 3. “可通过改扩展名绕过加密”——已修复

下载端已经不再根据 `.enc` 后缀决定是否解密，而是读取文件内容 Magic：

```csharp
if (XyExportCrypto.DetectFormat(payload) == XyExportCipherFormat.Plain)
    throw ...
```

明文文件会被拒绝下载。

## 4. “多实例会直接重复领取导出任务”——主要问题已修复

Worker 现在使用数据库条件更新：

```csharp
UPDATE ...
SET Status = Processing
WHERE Id = @id
  AND Status = Approved
```

只有受影响行数等于 1 的实例获得执行权。这比单纯依赖 `Concurrent=false` 正确得多，可以防止多个 Pod 同时领取同一个 `Approved` 任务。完成和失败状态也使用了 CAS 条件。

但是，后面仍有一个不同的故障恢复问题。

## 5. CSV 公式注入——已处理

当前消毒器覆盖了：

```text
=
+
-
@
Tab
CR
LF
```

并针对合法负数和正数保留了豁免逻辑，也有相应单元测试。

## 6. 无密钥 SHA-256 伪匿名——已修复

当前实现已经改为：

* HMAC-SHA256；
* 128 bit 输出；
* 按用途由 HKDF 派生独立子密钥；
* 水印也由普通 SHA-256 改为 HMAC-SHA256。

这一部分密码学设计基本合理。

## 7. 权限角色数组可变——已修复

角色集合已经由公开的 `static readonly string[]` 改为 `FrozenSet<string>`，不再存在运行时修改数组内容的问题。

## 8. 默认账号密码——已清空

`.env.development` 当前不再预填默认账号和密码。

---

# 二、当前仍存在的 P1 问题

## P1-1：伪匿名算法合格，但导出字段重新引入了可关联标识

这是当前最重要的隐私设计问题。

参与者导出同时包含：

```text
SubjectKey
ParticipantNo
ProjectId
SchoolId
ClassId
GradeName
Gender
AgeRange
IsMinor
ConsentStatus
GuardianConsentStatus
RctGroupId
RiskLevel
```

训练 Session 和 Trial 导出也同时包含：

```text
SubjectKey
ParticipantNo
精确开始时间
精确结束时间
精确 Trial 时间
StimulusId
InvalidReason
```

量表导出还包含：

```text
ParticipantNo
Feedback
SubmittedTime
```



问题不在于 `SubjectKey` 可逆——HMAC 本身已经解决了枚举问题。问题在于导出文件又保留了稳定的 `ParticipantNo`、学校/班级、精确时间和自由文本。

例如，某班级样本较小时：

```text
SchoolId + ClassId + Gender + AgeRange + 精确训练时间
```

可能足以将一条记录与现实人员重新关联。自由文本 `Feedback` 还可能直接包含姓名、教师、家庭情况或事件描述。

代码注释将这些字段称为“科研最小必要字段”，但从数据最小化角度看，这个结论过于乐观。

### 建议

至少拆分为两种导出策略：

```text
ResearchDeidentified
SubjectAccessRequest
```

`ResearchDeidentified` 默认删除或泛化：

```text
ParticipantNo
SchoolId
ClassId
精确时间戳
自由文本 Feedback
RiskLevel
ConsentStatus
GuardianConsentStatus
```

需要纵向关联时仅保留：

```text
SubjectKey
相对天数
研究时间点 T0/T1/T2
年龄区间
必要的实验组编码
必要结果变量
```

学校、班级、风险等级等字段必须由导出审批策略逐项授权，而不是作为所有科研导出的默认列。

---

## P1-2：“删除申请”实际上只是部分去标识化

删除申请审批通过后，代码调用：

```csharp
AnonymizeParticipant(participant);
```

随后将请求标记为 `Completed`，审计描述是“个人数据删除申请已完成去标识化”。

实际清理内容包括：

* `UserId = 0`
* 替换 `ParticipantNo`
* 清空年级、性别、年龄段
* 撤回同意状态
* 清空部分系统用户字段
* 禁用训练计划

但没有看到该流程处理：

* `SchoolId`
* `ClassId`
* 参与者主键 `Id`
* 训练 Session
* Trial 明细
* 量表回答
* 量表自由文本 `Feedback`
* 风险预警
* 同意记录及监护人记录
* 审计事件
* 积分台账

所有这些关联表仍可通过稳定的 `ParticipantId` 继续串联。

这并不一定意味着业务必须物理删除所有科研数据。某些研究数据可能因科研完整性、法定留存或伦理审批需要继续保存。但此时它应该被定义为：

> 撤回直接身份绑定并保留去标识化科研记录。

而不应把它描述成完整意义上的“个人数据删除已完成”。

### 建议

明确设计三种不同操作：

```text
WithdrawConsent
DeactivateAccount
ErasePersonalData
```

其中 `ErasePersonalData` 应拥有逐表策略：

```text
DirectIdentifier      -> 删除
FreeText              -> 删除或人工审查
OperationalRecord     -> 删除或不可逆匿名化
ResearchOutcome       -> 根据伦理/留存规则匿名保留
AuditRecord           -> 最小化保留
```

应增加自动化测试，证明删除后无法再通过用户、班级、时间、自由文本或外部映射重新识别。

---

## P1-3：审批状态机可以被重复执行和回退

### 导出审批

当前 `ApproveExport` 的逻辑是：

```csharp
var entity = GetById(id);
entity.Status = Approved or Rejected;
UpdateColumns(Status);
```

没有要求旧状态必须是 `Pending`。

因此理论上可以：

```text
Completed -> Approved
Rejected  -> Approved
Processing -> Rejected
Completed -> Rejected
```

特别是：

```text
Completed -> Approved
```

会让 Worker 再生成一次导出文件。旧文件又没有在重新生成前删除，可能形成孤儿文件和重复审计。

### 数据申请审批

`ApproveDataRequest` 同样没有验证当前状态，审批通过后会再次执行：

```text
Export  -> 再创建一个导出任务
Delete  -> 再执行一次匿名化
Withdraw -> 再次执行退出逻辑
```



### 修复方式

所有状态转换都必须是带旧状态条件的数据库 CAS：

```csharp
var affected = await db.Updateable<XyExportJob>()
    .SetColumns(x => x.Status == XyReviewStatusEnum.Approved)
    .Where(x =>
        x.Id == input.Id &&
        x.Status == XyReviewStatusEnum.Pending)
    .ExecuteCommandAsync();

if (affected != 1)
    throw Oops.Oh("任务状态已变化，不能重复审批");
```

还应保存：

```text
ApprovedBy
ApprovedTime
ApprovalRemark
RowVersion
```

建议把合法状态转换集中成状态机：

```text
Pending -> Approved
Pending -> Rejected
Approved -> Processing
Processing -> Completed
Processing -> Failed
Completed -> Expired
```

禁止任意反向写状态。

---

## P1-4：下载审计记录可以被接口人为制造

当前同时存在两个路径：

### 真正下载文件

```http
GET export/download/{id}
```

它读取并返回文件，同时写入下载日志。

### 单独记录下载

```http
POST download-log
```

这个接口不传输文件，但也会直接插入一条 `XyExportDownloadLog`。

因此具有合规权限的客户端可以反复调用：

```http
POST download-log
```

制造任意数量的“已下载”记录，即使从未真正获得文件。

这意味着下载日志不能作为可靠的证据回答：

> 谁在什么时间真正获得了哪一份导出文件？

### 建议

删除公开的 `download-log` 写接口。

只有实际下载路径能够写权威审计：

```text
Authorization passed
    ↓
File successfully opened and verified
    ↓
Download response started
    ↓
Server-side audit appended
```

如果前端确实需要埋点，应写入不同的表和事件名称，例如：

```text
ExportDownloadButtonClicked
```

不能与权威下载审计混用。

---

## P1-5：审计 IP 地址可以被伪造

当前逻辑直接读取客户端请求头：

```csharp
var forwardedFor = Request.Headers["X-Forwarded-For"];
return forwardedFor.Split(',')[0];
```



如果前置网关没有严格删除和重建该头，客户端可以直接发送：

```http
X-Forwarded-For: 1.2.3.4
```

使审计日志记录任意 IP。

ASP.NET Core 官方推荐通过 Forwarded Headers Middleware 处理，并限制 `KnownProxies`、`KnownNetworks` 和转发层数，而不是由业务代码直接信任原始头。([Microsoft Learn][2])

### 建议

业务代码只读取：

```csharp
HttpContext.Connection.RemoteIpAddress
```

然后在基础设施层配置：

```csharp
services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor;
    options.ForwardLimit = 1;
    options.KnownProxies.Add(proxyIp);
});
```

并确保 Nginx、Ingress 或负载均衡器覆盖而不是追加不可信的外部 XFF。

---

## P1-6：Worker 能防重复领取，但不能从进程崩溃中恢复

当前 Worker 原子执行：

```text
Approved -> Processing
```

这是正确的。

但如果进程在以下阶段崩溃：

```text
已标记 Processing
文件尚未完成
完成状态尚未写回
```

任务会永久停留在 `Processing`。

原因是：

1. Worker 只扫描 `Approved`；
2. `XyExportJob` 没有 `WorkerId`；
3. 没有 `LeaseUntil`；
4. 没有心跳；
5. 没有 `AttemptCount`；
6. 没有超时重领逻辑。

### 建议的数据模型

```text
Status
WorkerId
LeaseUntil
StartedTime
HeartbeatTime
AttemptCount
LastErrorCode
LastErrorTime
CompletedTime
OutputHash
```

领取条件：

```sql
WHERE Status = 'Approved'
   OR (
       Status = 'Processing'
       AND LeaseUntil < CURRENT_TIMESTAMP
      )
```

领取后定期延长 lease。失败达到最大次数后进入：

```text
DeadLetter / FailedPermanent
```

而不是无限重试或永久卡死。

---

# 三、当前 P2 问题

## P2-1：导出仍然是完整内存模型，500,000 行熔断并不足够

当前导出链路：

```text
ToListAsync
    ↓
List<anonymous object>
    ↓
List<Dictionary<string, object>>
    ↓
StringBuilder
    ↓
完整 string
    ↓
UTF-8 byte[]
    ↓
cipher byte[]
    ↓
WriteAllBytesAsync
```



下载端又执行：

```text
ReadAllBytesAsync
    ↓
完整解密 byte[]
    ↓
FileContentResult
```



即使 Trial 上限为 500,000 行，峰值内存也不只是最终 CSV 大小。运行时会同时持有 ORM 结果、字典、UTF-16 字符串、UTF-8 明文和密文。

而且当前 `MaxExportRows = 500_000` 只应用于 Trial 导出。参与者、Session、量表、个人数据等路径没有统一行数或字节数限制。

### 建议

短期增加：

```text
所有数据集统一 Count 限制
预计明文字节数限制
单实例导出并发限制
单任务执行超时
```

长期改为：

```text
数据库分页/游标
    ↓
CSV StreamWriter
    ↓
分块 AEAD
    ↓
临时文件
    ↓
原子发布
```

标准单次 `AesGcm.Encrypt` 要求完整输入和同长度输出缓冲区，因此大文件需要定义分块帧，每块使用唯一 Nonce，并把文件 ID、块序号和任务上下文放入 AAD。([Microsoft Learn][3])

---

## P2-2：文件直接写最终路径，不是原子发布

当前代码直接：

```csharp
await File.WriteAllBytesAsync(physicalPath, encryptedBytes, cancellationToken);
```



如果进程在写入过程中退出，最终路径可能存在一个不完整文件。虽然任务大概率仍停留在 `Processing`，但磁盘会留下残缺文件；重试或人工恢复后也可能形成孤儿文件。

应改为：

```text
生成唯一 .tmp
写入并 Flush
验证长度/哈希
同卷 Move 到最终文件名
更新数据库 Completed
失败时删除 .tmp
```

同一文件系统内的 rename/move 更适合用于最终发布，而“复制后删除”并不具备同等原子性。([Microsoft Learn][4])

---

## P2-3：遗留 CBC 读取能力没有显式关闭开关

新文件强制使用 `XYENC2`，这一点没有问题。

但解密逻辑仍自动接受：

```text
XYENC1 -> AES-CBC
```

而 `XYENC1` 没有认证标签，也不验证 AAD。

如果确实存在历史文件，迁移期保留读取是合理的。但当前代码没有看到：

```text
AllowLegacyV1
LegacyReadDeadline
LegacyFileMigrationStatus
```

因此这一“临时兼容路径”可能永久存在。

### 建议

增加配置：

```json
{
  "XinYi": {
    "Export": {
      "AllowLegacyV1Read": false
    }
  }
}
```

迁移期间临时打开，并对每次 V1 读取写专门审计；迁移完成后彻底关闭。

---

## P2-4：缺少密钥版本，轮换密钥会使旧文件不可读

`XYENC2` 帧中只有：

```text
Magic
Nonce
Tag
Ciphertext
```

没有 `KeyId`。`XyExportJob` 也没有记录密钥版本。系统只从单一配置或环境变量获取当前密钥。

一旦替换：

```text
XINYI_EXPORT_AES_KEY
```

旧文件将无法解密。

虽然当前下载链接只开放 10 分钟，风险窗口不算大，但轮换时仍可能影响正在处理或刚完成的任务。

建议格式升级为：

```text
XYENC3
Version
KeyId
Nonce
Tag
Ciphertext
```

由 `KeyId` 在密钥环中选择解密密钥。

此外，当前会对任意字符串执行 SHA-256 后作为 AES 密钥。这样只保证输出长度为 256 bit，并不增加原始口令的熵。应要求配置为随机生成的 32-byte Base64 密钥，或接入 KMS/密钥库。

---

## P2-5：量表导出算法存在不必要的高复杂度

计算 Cronbach α 时：

```csharp
foreach (var responseId in ids)
{
    var byQ = answers
        .Where(a => a.ResponseId == responseId)
        .ToDictionary(...);
}
```

这会对 `answers` 重复全表扫描，复杂度接近：

```text
响应数量 × 答案数量
```



应先分组：

```csharp
var answersByResponse = answers
    .GroupBy(x => x.ResponseId)
    .ToDictionary(...);
```

另外，完整性导出先把所有 ParticipantId 和 SessionId 拉进内存，再生成大型 `IN (...)` 条件统计 Trial 和量表数量。项目较大时可能导致 SQL 参数过多或查询计划恶化。

应改为数据库侧 Join/Exists/GroupBy 聚合，而不是将 ID 列表传回应用层再拼回 SQL。

---

# 四、Trial 完整性：实现诚实，但不能称为“防被试造假”

当前代码已经明确说明：

> 浏览器持有 sessionToken，因此无法阻止控制浏览器的被试修改数据后重新签名。



因此这不是代码作者隐瞒的 bug，而是产品威胁模型的边界。

当前 HMAC 能保证：

* 非持有 token 的客户端难以伪造；
* 普通中间层不能静默修改载荷；
* 后端能验证请求和签名一致。

不能保证：

* 被试没有修改反应时；
* 被试没有修改正确率；
* 被试没有自动生成 Trial；
* 数据确实来自真实的浏览器交互事件。

科研文档中应将其描述为：

> 请求完整性和非授权伪造防护。

不要描述为：

> 防止被试修改实验数据。

需要更强保证时，应使用服务端逐 Trial challenge、单调序号、一次性 nonce、服务端时间窗、实时提交和统计异常检测。

---

# 五、CI 当前的真实覆盖范围

当前 CI 做了：

* 固定 .NET SDK 10.0.302；
* Restore；
* 构建 Application；
* 构建 Test；
* 运行 Domain 和少量 HTTP Forbidden 契约测试；
* 前端专项 ESLint；
* 前端生产构建；
* 使用 frozen lockfile。

这是有效的基础门禁。

但工作流开头明确说明：

```text
不启动全站
不连接测试数据库
排除 Live 测试
```

后端测试过滤器也只覆盖：

```text
Admin.NET.Test.XinYi.Domain
XyHttpForbiddenContractTests
```



因此当前 CI 无法证明：

* SqlSugar 查询能够被真实数据库正确翻译；
* CAS 状态更新在数据库上符合预期；
* 重复审批已被阻止；
* 删除流程能够正确处理所有关联表；
* Worker 多实例和崩溃恢复有效；
* 文件生成、数据库状态和审计记录具有一致性；
* 大型 `Contains` 查询不会超过数据库限制；
* 导出和下载的完整链路可运行。

建议新增真实数据库集成测试层，至少覆盖：

```text
ExportApprovalStateMachineTests
ExportWorkerClaimConcurrencyTests
ExportWorkerLeaseRecoveryTests
ComplianceDeletionTests
ProjectIsolationTests
ExportFileLifecycleTests
DownloadAuditIntegrityTests
```

---

# 六、做得较好的部分

当前代码已经表现出几项明显优点。

## 1. 对上一轮问题的修复不是表面改名

AES-GCM、AAD、HMAC 伪匿名、HMAC 水印、CSV 消毒、CAS、FrozenSet 都是真正落到代码和测试里的修复，不是只修改文档。

## 2. Context 拆分方向正确

`XinYi/Contexts` 已按：

```text
Compliance
Operation
ParticipantManagement
RiskManagement
ScaleAssessment
SchoolManagement
Training
```

拆分业务上下文，明显优于把所有功能塞进一个巨大 Service。([GitHub][5])

## 3. 项目级权限过滤意识较强

合规查询和下载普遍先获得当前用户可访问项目列表，再按 `ProjectId` 过滤。PI 也被限制在自身关联项目范围内。

## 4. 安全注释大多与真实实现一致

例如 Trial HMAC 的局限、AES-GCM 的 AAD 边界、多实例 CAS 的必要性，都在代码中明确解释。这比写“军工级加密”“绝对防篡改”之类不准确说明可靠得多。

---

# 七、建议整改顺序

## 第一优先级：上线前

1. 为导出审批和数据申请建立严格状态机与 CAS；
2. 删除客户端可调用的权威 `download-log` 写接口；
3. 通过可信代理中间件解析客户端 IP；
4. 为 Worker 增加 lease、心跳、超时回收和重试次数；
5. 拆分科研去标识化导出和个人数据访问导出；
6. 明确定义“删除、匿名化、撤回、科研保留”的区别；
7. 清理自由文本和准标识符的默认导出。

## 第二优先级：正式大规模数据前

1. 改为流式或分块导出；
2. 所有数据集增加行数和字节数上限；
3. 临时文件写入后原子发布；
4. 下载改为流式响应；
5. 优化 Cronbach α 数据组织；
6. 将完整性统计改为数据库侧聚合；
7. 增加真实数据库集成测试。

## 第三优先级：密钥与长期运维

1. 加入 `KeyId` 和密钥环；
2. 禁止弱口令型密钥材料；
3. 关闭遗留 `XYENC1`；
4. 建立导出文件和临时文件清理任务；
5. 增加依赖漏洞扫描、Secret scanning 和 CodeQL；
6. 将所有安全状态转换和审计事件纳入回归测试。

# 最终判断

当前仓库已经修复了上一版审查中大部分明确的密码学和基础工程问题。尤其是：

```text
AES-CBC -> AES-GCM
普通 SHA -> HMAC
扩展名判断 -> Magic 判断
进程内互斥 -> 数据库 CAS
可变数组 -> FrozenSet
缺少锁文件 -> 已提交锁文件
```

这些改动是实质性的。

但项目目前最危险的地方已经不再是“加密算法选错”，而是更难察觉的系统性问题：

> **文件被正确加密了，但导出的字段仍可能重新识别个人；任务可以被重复审批；下载审计可以被人为制造；Worker 崩溃后不能自动恢复；大数据仍被整体装入内存；所谓删除也没有覆盖完整数据关系链。**

所以新的准确结论是：

> **技术架构和密码学基础已经达到较好的 Beta 水平，但隐私语义、审批状态机、审计证据链和生产级故障恢复尚未达到正式敏感科研系统的上线标准。**

[1]: https://github.com/Zch333/LIUYUXIN/actions "Workflow runs · Zch333/LIUYUXIN · GitHub"
[2]: https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/proxy-load-balancer?view=aspnetcore-10.0&utm_source=chatgpt.com "Configure ASP.NET Core to work with proxy servers and load balancers | Microsoft Learn"
[3]: https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.aesgcm.encrypt?view=net-7.0&utm_source=chatgpt.com "AesGcm.Encrypt Method (System.Security.Cryptography) | Microsoft Learn"
[4]: https://learn.microsoft.com/en-us/dotnet/api/system.io.file.move?view=net-10.0&utm_source=chatgpt.com "File.Move Method (System.IO) | Microsoft Learn"
[5]: https://github.com/Zch333/LIUYUXIN/tree/main/Admin.NET-v2/Admin.NET/Admin.NET.Application/XinYi/Contexts "LIUYUXIN/Admin.NET-v2/Admin.NET/Admin.NET.Application/XinYi/Contexts at main · Zch333/LIUYUXIN · GitHub"
