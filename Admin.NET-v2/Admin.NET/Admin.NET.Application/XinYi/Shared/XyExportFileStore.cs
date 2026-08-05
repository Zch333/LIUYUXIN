using System.IO.Pipelines;
using System.Security.Cryptography;
using System.Text;

namespace Admin.NET.Application;

// ============================================================================
// 心忆轻训科研数据导出文件的加密存储与安全读取帮助类。
// 安全合规背景：
//   科研数据导出包含被试的敏感个人信息（如姓名、焦虑量表得分、训练Trial级数据），
//   根据《个人信息保护法》和《数据安全法》，这些数据在磁盘上必须加密存储。
//   本类实现文件级 AES-256-GCM 认证加密 + 透明解密 + 路径穿越防护。
//
// 格式策略：
//   XYENC3（分块 AEAD + KeyId，新写强制）：流式写入/验签/解密，内存有界；
//   XYENC2（单消息 GCM，存量读取）；XYENC1（CBC，仅迁移期开关读取）；
//   明文文件一律拒绝下载。
// ============================================================================

/// <summary>
/// 导出文件下载流值对象（Value Object）。
/// Content 为已验签的流式解密句柄，调用方（ASP.NET）负责传输完成后 Dispose。
/// </summary>
public sealed record XyExportDownloadStream(
    Stream Content,      // 解密后的明文流（XYENC3 分块流式 / 存量格式的内存流）
    string FileName,     // 下载时的默认文件名（如 "research_data_2026.csv"）
    string ContentType   // MIME 类型（如 "text/csv; charset=utf-8"）
);

/// <summary>
/// 心忆导出文件私有存储助手。
/// 集中处理：文件路径验证（防止路径穿越）、XYENC3 流式认证加密写入、
/// 透明解密读取、过期清理。加解密原语在 Domain 层 XyExportCrypto（纯函数），
/// 密钥解析在 XyExportKeyRing（Key Ring 多钥轮换）。
///
/// 🛡️ 设计策略：
/// - MAGIC 头：XYENC3（新写强制）/ XYENC2（存量读取）/ XYENC1（仅迁移期读取），按内容魔数识别而非扩展名
/// - AES-256-GCM 认证加密：任何篡改/替换/挪用都会使验签失败（CryptographicException）
/// - AAD 绑定：ExportJobId/ProjectId/DatasetType 作为认证关联数据，防跨任务挪用
/// - UTF-8 BOM：写入时添加 BOM 以确保 Excel 正确识别 CSV 编码
/// - 路径穿越防护：所有用户输入的路径参数都经过规范化 + 白名单校验
/// - 原子发布：先写同卷唯一 .tmp，flush 后无覆盖 move（审阅报告 review-2 P1-文件竞争）
/// </summary>
public static class XyExportFileStore
{
    /// <summary>加密文件后缀名</summary>
    private const string EncryptionSuffix = ".enc";

    /// <summary>遗留 XYENC1 读取开关的配置路径（默认 false，仅迁移期临时打开）</summary>
    private const string AllowLegacyReadConfigurationPath = "XinYi:Export:AllowLegacyV1Read";

    /// <summary>CSV 文件的 MIME 类型（含 UTF-8 编码声明）</summary>
    private const string CsvContentType = "text/csv; charset=utf-8";

    /// <summary>UTF-8 BOM（让 Excel 正确识别 CSV 编码，避免中文乱码）</summary>
    private static readonly byte[] Utf8Bom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true).GetPreamble();

    // ================================================================
    // 写入（XYENC3 流式）
    // ================================================================

    /// <summary>
    /// 流式生成 XYENC3 加密导出文件并原子发布。
    /// 流程（审阅报告 review P1-明文落盘：明文全程不写入磁盘）：
    /// 1. 校验和规范化目录路径和文件名（防路径穿越）
    /// 2. writePlainAsync 回调把明文写入有界内存管道（背压限制内存峰值，崩溃也无明文残留）
    /// 3. 管道消费侧分块 AEAD 流式加密到同卷唯一 .cipher.tmp（单块缓冲，内存有界）
    /// 4. flush 落盘后无覆盖 move 发布最终 .enc；失败时尽力删除密文临时文件
    /// </summary>
    /// <param name="relativeDirectory">相对于导出根目录的子目录路径（如 "1"）</param>
    /// <param name="fileNameWithoutEncryptionSuffix">文件名（不含后缀，须含唯一 AttemptId，方法会自动追加 .enc）</param>
    /// <param name="keyMaterial">活动密钥（KeyId 写入 XYENC3 文件头）</param>
    /// <param name="writePlainAsync">明文写入回调（流式 CSV，超限即抛）</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <param name="associatedData">AES-GCM 认证关联数据（导出任务上下文），解密时必须提供相同值</param>
    /// <returns>可公开的虚拟路径（如 "1/xy_export_1_triallongtable_20260803_a1b2.csv.enc"）</returns>
    public static async Task<string> WriteExportV3Async(
        string relativeDirectory,
        string fileNameWithoutEncryptionSuffix,
        XyExportKeyMaterial keyMaterial,
        Func<Stream, CancellationToken, Task> writePlainAsync,
        CancellationToken cancellationToken,
        byte[]? associatedData = null)
    {
        ArgumentNullException.ThrowIfNull(writePlainAsync);
        var normalizedDirectory = NormalizeRelativePath(relativeDirectory);
        var safeFileName = Path.GetFileName(fileNameWithoutEncryptionSuffix);
        if (string.IsNullOrWhiteSpace(safeFileName) || safeFileName.Contains(".."))
            throw new InvalidOperationException("Export file name is invalid.");

        var physicalDirectory = ResolvePrivateExportDirectory(normalizedDirectory);
        Directory.CreateDirectory(physicalDirectory);

        var encryptedFileName = safeFileName.EndsWith(EncryptionSuffix, StringComparison.OrdinalIgnoreCase)
            ? safeFileName
            : $"{safeFileName}{EncryptionSuffix}";
        var physicalPath = Path.Combine(physicalDirectory, encryptedFileName);
        var cipherTempPath = Path.Combine(physicalDirectory, $"{Path.GetFileNameWithoutExtension(encryptedFileName)}.{Guid.NewGuid():N}.cipher.tmp");

        var pipe = new Pipe(new PipeOptions(
            pauseWriterThreshold: 4 * 1024 * 1024,
            resumeWriterThreshold: 2 * 1024 * 1024,
            useSynchronizationContext: false));

        // 不用带取消令牌的 Task.Run：取消可能发生在 consumer 尚未调度前，导致 producer
        // 先填满有界 Pipe 后永久背压。先启动消费端，再让生产端直接进入异步状态机；任一端
        // 出错都取消另一端，并把异常传给 Pipe 的 CompleteAsync，保证失败能唤醒对端。
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var linkedToken = linkedCts.Token;

        async Task ProduceAsync()
        {
            Exception? producerError = null;
            try
            {
                // 明文仅写入有界内存管道（背压限制内存峰值）
                await writePlainAsync(pipe.Writer.AsStream(leaveOpen: true), linkedToken);
            }
            catch (Exception ex)
            {
                producerError = ex;
                linkedCts.Cancel();
                throw;
            }
            finally
            {
                await pipe.Writer.CompleteAsync(producerError);
            }
        }

        async Task ConsumeAsync()
        {
            Exception? consumerError = null;
            try
            {
                await XyExportStreamCipher.EncryptStreamToV3Async(
                    pipe.Reader.AsStream(leaveOpen: true),
                    cipherTempPath,
                    keyMaterial,
                    associatedData,
                    linkedToken);
            }
            catch (Exception ex)
            {
                consumerError = ex;
                linkedCts.Cancel();
                throw;
            }
            finally
            {
                await pipe.Reader.CompleteAsync(consumerError);
            }
        }

        // 消费端必须先获得运行机会，否则生产端可能在有界 Pipe 上等待而永远无法观察取消。
        var consumer = ConsumeAsync();
        var producer = ProduceAsync();

        try
        {
            await Task.WhenAll(producer, consumer);
            cancellationToken.ThrowIfCancellationRequested();
            // 目标路径以 AttemptId 唯一，禁止覆盖发布
            File.Move(cipherTempPath, physicalPath, overwrite: false);
            return Path.Combine(normalizedDirectory, encryptedFileName).Replace('\\', '/');
        }
        catch
        {
            DeleteIfExists(cipherTempPath);
            throw;
        }
    }

    // ================================================================
    // 读取（XYENC3 流式验签 + 存量格式兼容）
    // ================================================================

    /// <summary>
    /// 打开受控下载流：先按魔数识别格式、解析密钥，XYENC3 全量预验签通过后
    /// 返回流式解密句柄；存量 XYENC2/XYENC1 走完整缓冲解密（存量文件规模有限）。
    /// 🛡️ 安全边界：按文件内容魔数识别加密格式，绝不按扩展名；明文一律拒绝。
    /// </summary>
    /// <param name="fileUrl">文件的虚拟路径（如 "1/xy_export_1_x.csv.enc"）</param>
    /// <param name="cancellationToken">取消令牌（客户端断连即中止）</param>
    /// <param name="associatedData">AES-GCM 认证关联数据，必须与写入时一致（XYENC1 遗留文件忽略）</param>
    /// <returns>解密流与下载元数据</returns>
    public static async Task<XyExportDownloadStream> OpenVerifiedDownloadAsync(
        string fileUrl,
        CancellationToken cancellationToken,
        byte[]? associatedData = null)
    {
        var physicalPath = ResolvePrivateExportPath(fileUrl);
        if (!File.Exists(physicalPath))
            throw new FileNotFoundException("XinYi export file does not exist.");

        var fileName = Path.GetFileName(physicalPath);
        var format = DetectFileFormat(physicalPath);
        if (format == XyExportCipherFormat.Plain)
            throw new InvalidOperationException("XinYi export file is not encrypted and cannot be downloaded.");

        // 审阅报告 P2-3：遗留 XYENC1（AES-CBC，无认证标签）读取必须显式开关。
        if (format == XyExportCipherFormat.LegacyV1 && !IsLegacyV1ReadAllowed())
            throw new InvalidOperationException("XinYi legacy XYENC1 export file read is disabled. Set XinYi:Export:AllowLegacyV1Read=true only during migration.");

        var downloadName = fileName.EndsWith(EncryptionSuffix, StringComparison.OrdinalIgnoreCase)
            ? fileName[..^EncryptionSuffix.Length]
            : fileName;

        if (format == XyExportCipherFormat.V3)
        {
            // 文件头 KeyId → Key Ring 取钥；未知 KeyId Fail Fast
            var header = await ReadV3HeaderForKeyLookupAsync(physicalPath, cancellationToken);
            var key = XyExportKeyRing.ResolveKeyById(XyExportCrypto.ReadV3KeyId(header));

            // 预验签：响应开始前确认整个文件完整可信，保"验签成功才记下载审计"语义
            await XyExportStreamCipher.VerifyV3FileAsync(physicalPath, key, associatedData, cancellationToken);
            var stream = XyExportStreamCipher.OpenV3DecryptStream(physicalPath, key, associatedData, cancellationToken);
            return new XyExportDownloadStream(stream, downloadName, CsvContentType);
        }

        // 存量 XYENC2/XYENC1：单消息格式无法流式验签，保留完整缓冲解密。
        var payload = await File.ReadAllBytesAsync(physicalPath, cancellationToken);

        if (format == XyExportCipherFormat.LegacyV1)
        {
            // XYENC1 是未认证的 CBC，绝不能遍历 Key Ring：错误密钥可能通过 PKCS7
            // 填充校验并把随机明文当成合法导出。迁移期只允许一个显式密钥。
            var legacyKey = XyExportKeyRing.ResolveLegacyV1MigrationKey();
            var plainBytes = XyExportCrypto.Decrypt(payload, legacyKey, associatedData);
            return new XyExportDownloadStream(new MemoryStream(plainBytes, writable: false), downloadName, CsvContentType);
        }

        // XYENC2 使用 GCM 认证标签，只有认证成功的密钥才能产生明文，因此允许遍历
        // 受控的历史候选以支持密钥轮换。
        CryptographicException? lastAuthError = null;
        foreach (var candidateKey in XyExportKeyRing.GetDecryptionCandidates())
        {
            try
            {
                var plainBytes = XyExportCrypto.Decrypt(payload, candidateKey, associatedData);
                return new XyExportDownloadStream(new MemoryStream(plainBytes, writable: false), downloadName, CsvContentType);
            }
            catch (CryptographicException ex)
            {
                lastAuthError = ex;
            }
        }
        throw new CryptographicException(
            "XinYi legacy export file cannot be authenticated with any configured key.", lastAuthError);
    }

    /// <summary>读取文件魔数判定格式（仅读文件头，不全量加载）。</summary>
    private static XyExportCipherFormat DetectFileFormat(string physicalPath)
    {
        var header = new byte[XyExportCrypto.MagicV3.Length];
        using (var stream = new FileStream(physicalPath, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            var read = stream.Read(header, 0, header.Length);
            if (read < header.Length) return XyExportCipherFormat.Plain;
        }
        return XyExportCrypto.DetectFormat(header);
    }

    /// <summary>读取 XYENC3 完整文件头（用于 KeyId 查钥）。</summary>
    private static async Task<byte[]> ReadV3HeaderForKeyLookupAsync(string physicalPath, CancellationToken cancellationToken)
    {
        await using var stream = new FileStream(physicalPath, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, FileOptions.Asynchronous);
        // 审阅报告 review P0-1：先读 7 字节前缀（MAGIC + KeyIdLen），
        // 用专用前缀解析器计算头长度，严禁用要求完整头部的 GetV3HeaderSize（必然误判截断）。
        var prefix = new byte[XyExportCrypto.MagicV3.Length + 1];
        await ReadExactHeaderBytesAsync(stream, prefix, cancellationToken);
        var headerSize = XyExportCrypto.GetV3HeaderSizeFromPrefix(prefix);
        var header = new byte[headerSize];
        prefix.CopyTo(header, 0);
        await ReadExactHeaderBytesAsync(stream, header.AsMemory(prefix.Length), cancellationToken);
        return header;
    }

    /// <summary>读满文件头切片；流提前结束视为截断（Fail Fast）。</summary>
    private static async Task ReadExactHeaderBytesAsync(Stream stream, Memory<byte> buffer, CancellationToken cancellationToken)
    {
        var offset = 0;
        while (offset < buffer.Length)
        {
            var read = await stream.ReadAsync(buffer[offset..], cancellationToken);
            if (read == 0) throw new EndOfStreamException("XinYi export V3 header is truncated.");
            offset += read;
        }
    }

    /// <summary>删除指定路径的导出文件（清理过期文件用）。存在则删除，返回 true。</summary>
    public static bool DeleteIfExists(string fileUrl)
    {
        var physicalPath = ResolvePrivateExportPath(fileUrl);
        if (!File.Exists(physicalPath)) return false;
        File.Delete(physicalPath);
        return true;
    }

    /// <summary>
    /// 判断文件是否为加密导出文件。按文件头魔数识别，不按扩展名。
    /// 文件不存在或读取失败时返回 false。
    /// </summary>
    public static bool IsEncryptedFile(string fileUrl)
    {
        try
        {
            var physicalPath = ResolvePrivateExportPath(fileUrl);
            if (!File.Exists(physicalPath)) return false;
            return DetectFileFormat(physicalPath) != XyExportCipherFormat.Plain;
        }
        catch (IOException)
        {
            return false;
        }
    }

    // ================================================================
    // 密钥派生（主密钥解析已上收 XyExportKeyRing，支持 Key Ring 轮换）
    // ================================================================

    /// <summary>派生伪匿名专用子密钥（与文件加密密钥分离）</summary>
    public static byte[] ResolvePseudonymKey()
        => XyExportCrypto.DeriveSubKey(XyExportKeyRing.ResolveActiveKey().Key, "xinyi-export/pseudonym");

    /// <summary>派生审计水印专用子密钥（与文件加密密钥分离）</summary>
    public static byte[] ResolveWatermarkKey()
        => XyExportCrypto.DeriveSubKey(XyExportKeyRing.ResolveActiveKey().Key, "xinyi-export/watermark");

    /// <summary>获取主加密密钥（供 Worker 构建 AAD / 子密钥派生场景复用）</summary>
    public static byte[] ResolveMasterKey() => XyExportKeyRing.ResolveActiveKey().Key;

    /// <summary>
    /// 遗留 XYENC1 读取开关（审阅报告 P2-3）：默认关闭。
    /// 仅在历史 CBC 文件迁移期通过 XinYi:Export:AllowLegacyV1Read=true 临时打开。
    /// </summary>
    public static bool IsLegacyV1ReadAllowed()
        => bool.TryParse(App.Configuration?[AllowLegacyReadConfigurationPath], out var allowed) && allowed;

    // ================================================================
    // 路径安全方法
    // ================================================================

    /// <summary>根据虚拟路径解析物理完整路径</summary>
    public static string ResolvePrivateExportPath(string fileUrl)
    {
        if (string.IsNullOrWhiteSpace(fileUrl))
            throw new InvalidOperationException("Export file path is required.");

        var normalized = NormalizeRelativePath(fileUrl);
        // 禁止绝对路径
        if (Path.IsPathFullyQualified(normalized))
            throw new InvalidOperationException("Export file path must be relative.");

        var fullPath = Path.GetFullPath(Path.Combine(GetExportRoot(), normalized));
        EnsureUnderExportRoot(fullPath);
        return fullPath;
    }

    /// <summary>解析虚拟目录为物理目录路径</summary>
    private static string ResolvePrivateExportDirectory(string relativeDirectory)
    {
        var fullPath = Path.GetFullPath(Path.Combine(GetExportRoot(), NormalizeRelativePath(relativeDirectory)));
        EnsureUnderExportRoot(fullPath);
        return fullPath;
    }

    /// <summary>
    /// 规范化相对路径：反斜杠转正斜杠、去首尾、校验路径穿越。
    /// 📘 LINQ 语法：Split('/').Any(u => u is "." or "..")
    /// Any() 判断集合中是否存在任何满足条件的元素。
    /// C# 9.0 的模式匹配：is "." or ".." 使用模式组合（or 模式）。
    /// </summary>
    private static string NormalizeRelativePath(string value)
    {
        var normalized = value.Replace('\\', '/').Trim().TrimStart('/');
        // 检查路径是否包含 . 或 .. 段（路径穿越攻击）
        if (string.IsNullOrWhiteSpace(normalized) || normalized.Split('/').Any(u => u is "." or ".."))
            throw new InvalidOperationException("Export file path is invalid.");
        return normalized;
    }

    /// <summary>
    /// 获取导出文件的根目录。
    /// 位置：ContentRootPath/App_Data/xinyi-export/
    /// App.WebHostEnvironment.ContentRootPath 是 Furion 框架提供的 Web 根目录路径。
    /// </summary>
    private static string GetExportRoot()
        => Path.Combine(App.WebHostEnvironment.ContentRootPath, "App_Data", "xinyi-export");

    /// <summary>
    /// 确保解析后的完整路径在导出根目录之下，防止路径穿越攻击。
    /// 🛡️ 安全要点：如果用户传入 "../../etc/passwd" 试图写入系统目录，
    /// 此校验会捕获并拒绝。
    /// </summary>
    private static void EnsureUnderExportRoot(string fullPath)
    {
        var root = Path.GetFullPath(GetExportRoot());
        var candidate = Path.GetFullPath(fullPath);
        var relative = Path.GetRelativePath(root, candidate);
        var escapesRoot = relative == ".."
            || relative.StartsWith($"..{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
            || Path.IsPathRooted(relative);
        if (escapesRoot)
            throw new InvalidOperationException("Export file path escapes private export root.");
    }

    /// <summary>UTF-8 BOM 字节（供 Worker 流式 CSV 写文件头使用）。</summary>
    public static ReadOnlyMemory<byte> CsvBom => Utf8Bom;
}
