using System.Security.Cryptography;
using System.Text;

namespace Admin.NET.Application;

// ============================================================================
// 心忆轻训科研数据导出文件的加密存储与安全读取帮助类。
// 安全合规背景：
//   科研数据导出包含被试的敏感个人信息（如姓名、焦虑量表得分、训练Trial级数据），
//   根据《个人信息保护法》和《数据安全法》，这些数据在磁盘上必须加密存储。
//   本类实现了文件级 AES-256-GCM 认证加密（XYENC2）+ 透明解密 + 路径穿越防护。
//   XYENC1（AES-CBC）仅保留迁移期读取能力；明文文件一律拒绝下载。
// ============================================================================

/// <summary>
/// 导出文件下载值对象（Value Object）。
/// 📘 C# 语法：sealed record 是不可变引用类型，密封（sealed）防止继承，
/// record 提供值语义的相等比较（基于属性值而非引用地址），
/// 还有解构（Deconstruct）和 with 表达式（非破坏性复制）功能。
/// 适合用作 DTO 和方法返回值。
/// </summary>
public sealed record XyExportDownloadFile(
    byte[] Content,      // 文件内容（解密后的二进制数据）
    string FileName,     // 下载时的默认文件名（如 "research_data_2026.csv"）
    string ContentType   // MIME 类型（如 "text/csv; charset=utf-8"）
);

/// <summary>
/// 心忆导出文件私有存储助手。
/// 集中处理：文件路径验证（防止路径穿越）、AES-256-GCM 认证加密写入（XYENC2）、
/// 透明解密读取、过期清理。加解密原语在 Domain 层 XyExportCrypto（纯函数）。
///
/// 🧠 设计策略：
/// - MAGIC 头：XYENC2（新写强制）/ XYENC1（仅迁移期读取），按内容魔数识别而非扩展名
/// - AES-256-GCM 认证加密：任何篡改/替换/挪用都会使验签失败（CryptographicException）
/// - AAD 绑定：ExportJobId/ProjectId/DatasetType 作为认证关联数据，防跨任务挪用
/// - UTF-8 BOM：写入时添加 BOM 以确保 Excel 正确识别 CSV 编码
/// - 路径穿越防护：所有用户输入的路径参数都经过规范化 + 白名单校验
///
/// 📘 C# 语法：
/// - static class：静态类，不能被实例化或继承，所有成员必须是静态的
/// - private static readonly：只读静态字段，运行期初始化后不可修改
/// - Encoding.ASCII.GetBytes()：将 ASCII 字符串转为字节数组
/// - 集合表达式 [.. magic, .. iv, .. cipher]：C# 12 的展开语法，
///   相当于将多个数组合并成一个新数组，类似于 JavaScript 的展开运算符
/// </summary>
public static class XyExportFileStore
{
    /// <summary>加密文件后缀名</summary>
    private const string EncryptionSuffix = ".enc";

    /// <summary>加密密钥的备用环境变量名</summary>
    private const string KeyEnvironmentVariable = "XINYI_EXPORT_AES_KEY";

    /// <summary>加密密钥的配置路径（IConfiguration）</summary>
    private const string KeyConfigurationPath = "XinYi:Export:AesKey";

    /// <summary>遗留 XYENC1 读取开关的配置路径（默认 false，仅迁移期临时打开）</summary>
    private const string AllowLegacyReadConfigurationPath = "XinYi:Export:AllowLegacyV1Read";

    /// <summary>CSV 文件的 MIME 类型（含 UTF-8 编码声明）</summary>
    private const string CsvContentType = "text/csv; charset=utf-8";

    // ================================================================
    // 公开方法
    // ================================================================

    /// <summary>
    /// 加密明文内容并写入磁盘文件。
    /// 
    /// 流程：
    /// 1. 校验和规范化目录路径和文件名
    /// 2. 解析加密密钥（从配置或环境变量）
    /// 3. UTF-8 带 BOM 编码明文（确保 Excel 正确识别）
    /// 4. AES-256-GCM 认证加密（XYENC2，AAD 绑定导出任务上下文）
    /// 5. 写入加密文件（含魔数头 + Nonce + Tag + 密文）
    /// 
    /// 📘 async/await：异步方法避免在文件 I/O 时阻塞线程，
    /// 提高服务器在高并发下的吞吐量。
    /// CancellationToken：用于协作式取消，当请求被中止时及时释放资源。
    /// </summary>
    /// <param name="relativeDirectory">相对于导出根目录的子目录路径（如 "project_1/2026-07"）</param>
    /// <param name="fileNameWithoutEncryptionSuffix">文件名（不含后缀，方法会自动追加 .enc）</param>
    /// <param name="plainText">明文 CSV 内容</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <param name="associatedData">AES-GCM 认证关联数据（导出任务上下文），解密时必须提供相同值</param>
    /// <returns>可公开的虚拟路径（如 "project_1/2026-07/data.csv.enc"）</returns>
    public static async Task<string> EncryptAndWriteAsync(
        string relativeDirectory,
        string fileNameWithoutEncryptionSuffix,
        string plainText,
        CancellationToken cancellationToken,
        byte[]? associatedData = null)
    {
        // 参数校验：Fail Fast 原则
        if (string.IsNullOrWhiteSpace(relativeDirectory))
            throw new InvalidOperationException("Export relative directory is required.");
        if (string.IsNullOrWhiteSpace(fileNameWithoutEncryptionSuffix))
            throw new InvalidOperationException("Export file name is required.");

        // 路径安全性校验：防止路径穿越攻击
        var normalizedDirectory = NormalizeRelativePath(relativeDirectory);
        // Path.GetFileName 去除路径部分，仅保留文件名，防止 ".." 穿越
        var safeFileName = Path.GetFileName(fileNameWithoutEncryptionSuffix);
        if (string.IsNullOrWhiteSpace(safeFileName) || safeFileName.Contains(".."))
            throw new InvalidOperationException("Export file name is invalid.");

        // 确保物理目录存在
        var physicalDirectory = ResolvePrivateExportDirectory(normalizedDirectory);
        Directory.CreateDirectory(physicalDirectory);

        // 确保文件名有 .enc 后缀
        var encryptedFileName = safeFileName.EndsWith(EncryptionSuffix, StringComparison.OrdinalIgnoreCase)
            ? safeFileName
            : $"{safeFileName}{EncryptionSuffix}";
        var physicalPath = Path.Combine(physicalDirectory, encryptedFileName);

        // 认证加密写入（XYENC2）
        var plainBytes = GetUtf8BomBytes(plainText);
        var encryptedBytes = XyExportCrypto.EncryptGcm(plainBytes, ResolveEncryptionKey(), associatedData);
        await WriteAtomicAsync(physicalPath, encryptedBytes, cancellationToken);

        // 返回规范化后的虚拟路径（使用 / 分隔符，与 URL 风格一致）
        return Path.Combine(normalizedDirectory, encryptedFileName).Replace('\\', '/');
    }

    /// <summary>
    /// 原子发布写入（审阅报告 P2-2）：先写同卷唯一 .tmp，Flush 并校验长度后
    /// 同卷 Move 到最终路径。进程在写入中途崩溃只会留下 .tmp 残件，
    /// 最终路径永远要么不存在、要么是完整文件，不存在半写状态。
    /// </summary>
    private static async Task WriteAtomicAsync(string physicalPath, byte[] content, CancellationToken cancellationToken)
    {
        var tempPath = $"{physicalPath}.{Guid.NewGuid():N}.tmp";
        try
        {
            await using (var stream = new FileStream(
                tempPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 81920,
                FileOptions.Asynchronous | FileOptions.WriteThrough))
            {
                await stream.WriteAsync(content, cancellationToken);
                await stream.FlushAsync(cancellationToken);
                stream.Flush(flushToDisk: true);
                if (stream.Length != content.LongLength)
                    throw new IOException("XinYi export temp file length mismatch after write.");
            }

            File.Move(tempPath, physicalPath, overwrite: true);
        }
        catch
        {
            // 失败时尽力清理临时文件；清理失败不遮蔽主异常
            try
            {
                if (File.Exists(tempPath)) File.Delete(tempPath);
            }
            catch (IOException)
            {
            }

            throw;
        }
    }

    /// <summary>
    /// 读取加密的导出文件，验签解密后返回下载内容。
    /// 🛡️ 安全边界：按文件内容魔数识别加密格式，绝不按扩展名。
    /// 无魔数的明文文件一律拒绝下载（科研数据导出必须静态加密，扩展名不构成安全边界）。
    /// </summary>
    /// <param name="fileUrl">文件的虚拟路径（如 "project_1/2026-07/data.csv.enc"）</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <param name="associatedData">AES-GCM 认证关联数据，必须与写入时一致（XYENC1 遗留文件忽略）</param>
    /// <returns>解密后的文件内容与元数据</returns>
    public static async Task<XyExportDownloadFile> ReadForDownloadAsync(
        string fileUrl,
        CancellationToken cancellationToken,
        byte[]? associatedData = null)
    {
        // 解析物理路径
        var physicalPath = ResolvePrivateExportPath(fileUrl);
        if (!File.Exists(physicalPath))
            throw new FileNotFoundException("XinYi export file does not exist.");

        var fileName = Path.GetFileName(physicalPath);
        var payload = await File.ReadAllBytesAsync(physicalPath, cancellationToken);

        // 按魔数判定：明文文件直接拒绝（Fail Fast），杜绝绕过加密的下载通道
        var format = XyExportCrypto.DetectFormat(payload);
        if (format == XyExportCipherFormat.Plain)
            throw new InvalidOperationException("XinYi export file is not encrypted and cannot be downloaded.");

        // 审阅报告 P2-3：遗留 XYENC1（AES-CBC，无认证标签）读取必须显式开关。
        // 迁移期临时打开 XinYi:Export:AllowLegacyV1Read，迁移完成后必须彻底关闭，
        // 防止"临时兼容路径"永久存在成为无认证解密面。
        if (format == XyExportCipherFormat.LegacyV1 && !IsLegacyV1ReadAllowed())
            throw new InvalidOperationException("XinYi legacy XYENC1 export file read is disabled. Set XinYi:Export:AllowLegacyV1Read=true only during migration.");

        // 验签解密（XYENC2 任何篡改都会抛出 CryptographicException）
        var plainBytes = XyExportCrypto.Decrypt(payload, ResolveEncryptionKey(), associatedData);
        var downloadName = fileName.EndsWith(EncryptionSuffix, StringComparison.OrdinalIgnoreCase)
            ? fileName[..^EncryptionSuffix.Length]
            : fileName;
        return new XyExportDownloadFile(plainBytes, downloadName, CsvContentType);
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
            var header = new byte[XyExportCrypto.MagicV2.Length];
            using var stream = new FileStream(physicalPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            var read = stream.Read(header, 0, header.Length);
            return read == header.Length && XyExportCrypto.DetectFormat(header) != XyExportCipherFormat.Plain;
        }
        catch (IOException)
        {
            return false;
        }
    }

    /// <summary>派生伪匿名专用子密钥（与文件加密密钥分离）</summary>
    public static byte[] ResolvePseudonymKey()
        => XyExportCrypto.DeriveSubKey(ResolveEncryptionKey(), "xinyi-export/pseudonym");

    /// <summary>派生审计水印专用子密钥（与文件加密密钥分离）</summary>
    public static byte[] ResolveWatermarkKey()
        => XyExportCrypto.DeriveSubKey(ResolveEncryptionKey(), "xinyi-export/watermark");

    /// <summary>获取主加密密钥（供 Worker 构建 AAD / 子密钥派生场景复用）</summary>
    public static byte[] ResolveMasterKey() => ResolveEncryptionKey();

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
        var fullRoot = Path.GetFullPath(GetExportRoot());
        if (!fullPath.StartsWith(fullRoot, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Export file path escapes private export root.");
    }

    // ================================================================
    // 密钥解析（加解密原语已上收至 Domain/XyExportCrypto）
    // ================================================================

    /// <summary>
    /// 解析加密密钥：优先从配置文件 XinYi:Export:AesKey 获取，
    /// 未设置时从环境变量 XINYI_EXPORT_AES_KEY 获取。
    /// 审阅报告 P2-4 密钥材料硬化：推荐配置为密码学随机生成的 32 字节密钥的
    /// Base64 编码（直接使用原始字节，不损失熵）；任意字符串材料按历史行为
    /// SHA256 派生以兼容既有部署——该路径不提升口令熵，新部署禁止弱口令材料。
    /// </summary>
    private static byte[] ResolveEncryptionKey()
    {
        var keyMaterial = App.Configuration?[KeyConfigurationPath];
        if (string.IsNullOrWhiteSpace(keyMaterial))
            keyMaterial = Environment.GetEnvironmentVariable(KeyEnvironmentVariable);
        if (string.IsNullOrWhiteSpace(keyMaterial))
            throw new InvalidOperationException(
                $"XinYi export encryption key is not configured. Set {KeyConfigurationPath} or {KeyEnvironmentVariable}.");
        // 优先按 Base64 编码的 32 字节随机密钥解析；失败则按历史任意字符串材料 SHA256 派生
        if (TryDecodeBase64Key32(keyMaterial, out var rawKey)) return rawKey;
        return SHA256.HashData(Encoding.UTF8.GetBytes(keyMaterial));
    }

    /// <summary>尝试按 Base64 解码为恰好 32 字节的密钥材料。</summary>
    private static bool TryDecodeBase64Key32(string material, out byte[] key)
    {
        key = [];
        try
        {
            var decoded = Convert.FromBase64String(material.Trim());
            if (decoded.Length != 32) return false;
            key = decoded;
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    /// <summary>
    /// 将明文编码为 UTF-8 BOM 字节序列。
    /// UTF-8 BOM（Byte Order Mark = EF BB BF）可以让 Excel 正确识别 CSV 文件编码，
    /// 避免中文乱码。没有 BOM 时 Excel 默认使用系统 locale 编码（Windows 简体中文为 GBK）。
    /// </summary>
    private static byte[] GetUtf8BomBytes(string plainText)
    {
        var encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true);
        // 集合表达式（Collection Expression）：[.. a, .. b] 将 a 和 b 合并为一个新数组
        return [.. encoding.GetPreamble(), .. encoding.GetBytes(plainText)];
    }

}
