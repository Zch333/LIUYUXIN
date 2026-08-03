using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace Admin.NET.Application;

// ============================================================================
// 心忆轻训科研导出加密纯函数核心（Functional Core）。
// 修复审阅报告 P0-1：AES-CBC 无认证标签 → AES-256-GCM（AEAD）。
// 本类不触碰文件系统 / 配置 / 数据库，完全可单元测试。
//
// 格式演进：
//   XYENC1（遗留，仅迁移期读取）: MAGIC(6) + IV长度(1) + IV(16) + CBC密文
//   XYENC2（存量读取）          : MAGIC(6) + Nonce(12) + Tag(16) + GCM密文
//   XYENC3（新写强制，分块AEAD）: 见下方帧结构
//
// XYENC2/XYENC3 通过 AAD（Associated Data）把 ExportJobId/ProjectId/DatasetType 绑定进
// 认证标签：任何文件被替换、跨任务挪用、密文/Nonce/Tag 被位翻转，解密都会
// 抛出 CryptographicException，而不是静默产出被篡改的明文。
//
// XYENC3（审阅报告 review P1-密钥轮换 / P1-OOM）：
//   Header : MAGIC(6) + KeyIdLen(1) + KeyId(utf8, ≤64) + NoncePrefix(4)
//   Chunk  : CipherLen(4 LE) + Tag(16) + Ciphertext(CipherLen)
//   Final  : CipherLen=0 的空明文块（isFinal=true 参与 AAD）
//   - 每块 Nonce = NoncePrefix(4) || chunkIndex(8 LE)，天然唯一；
//   - 每块 AAD = 完整Header || 任务AAD || chunkIndex || isFinal，
//     块乱序/截断/拼接到其他文件都会验签失败；
//   - 文件头携带 KeyId，配置侧 Key Ring 支持滚动轮换（旧文件按 KeyId 取钥）；
//   - 分块使加解密内存有界（单块缓冲），支撑流式导出/下载。
// ============================================================================

/// <summary>导出密文格式版本识别结果。</summary>
public enum XyExportCipherFormat
{
    /// <summary>无加密魔数：明文文件，生产环境必须拒绝下载。</summary>
    Plain = 0,

    /// <summary>XYENC1：遗留 AES-CBC 格式，仅允许迁移期读取。</summary>
    LegacyV1 = 1,

    /// <summary>XYENC2：AES-256-GCM 认证加密格式。</summary>
    V2 = 2,

    /// <summary>XYENC3：分块 AES-256-GCM + KeyId 文件头（新写强制）。</summary>
    V3 = 3
}

/// <summary>
/// 心忆导出文件认证加密原语。
/// 密钥派生、加解密、格式识别全部为确定性纯函数。
/// </summary>
public static class XyExportCrypto
{
    /// <summary>XYENC1 遗留魔数（仅读取迁移用）。</summary>
    public static readonly byte[] MagicV1 = Encoding.ASCII.GetBytes("XYENC1");

    /// <summary>XYENC2 魔数（存量文件读取）。</summary>
    public static readonly byte[] MagicV2 = Encoding.ASCII.GetBytes("XYENC2");

    /// <summary>XYENC3 魔数（分块 AEAD，新写强制）。</summary>
    public static readonly byte[] MagicV3 = Encoding.ASCII.GetBytes("XYENC3");

    /// <summary>XYENC3 文件头 Nonce 前缀长度（块 Nonce = 前缀4 + 块序号8）。</summary>
    public const int V3NoncePrefixSize = 4;

    /// <summary>XYENC3 文件头 KeyId 最大字节数。</summary>
    public const int V3MaxKeyIdLength = 64;

    /// <summary>XYENC3 单块明文字节上限（加密侧分块粒度，解密侧据此防御异常长度）。</summary>
    public const int V3MaxChunkPlainBytes = 8 * 1024 * 1024;

    /// <summary>AES-GCM 标准 Nonce 长度（96 bit）。</summary>
    public const int NonceSize = 12;

    /// <summary>AES-GCM 认证标签长度（128 bit）。</summary>
    public const int TagSize = 16;

    /// <summary>
    /// 从主密钥材料派生用途隔离的子密钥（HKDF-SHA256）。
    /// 用于把"文件加密 / 伪匿名 / 审计水印"三类密钥在密码学上分离，
    /// 避免单一密钥多用途导致的交叉攻击面。
    /// </summary>
    /// <param name="masterKey">主密钥（32 字节）</param>
    /// <param name="purpose">用途标签，如 "xinyi-export/pseudonym"</param>
    public static byte[] DeriveSubKey(byte[] masterKey, string purpose)
        => HKDF.DeriveKey(HashAlgorithmName.SHA256, masterKey, 32, salt: null, info: Encoding.UTF8.GetBytes(purpose));

    /// <summary>识别密文格式：仅依据文件头魔数，绝不依据扩展名（安全边界在内容而非命名）。</summary>
    public static XyExportCipherFormat DetectFormat(ReadOnlySpan<byte> payload)
    {
        if (payload.Length >= MagicV3.Length && payload[..MagicV3.Length].SequenceEqual(MagicV3))
            return XyExportCipherFormat.V3;
        if (payload.Length >= MagicV2.Length && payload[..MagicV2.Length].SequenceEqual(MagicV2))
            return XyExportCipherFormat.V2;
        if (payload.Length >= MagicV1.Length && payload[..MagicV1.Length].SequenceEqual(MagicV1))
            return XyExportCipherFormat.LegacyV1;
        return XyExportCipherFormat.Plain;
    }

    /// <summary>
    /// AES-256-GCM 加密，输出 XYENC2 帧：MAGIC + Nonce + Tag + Ciphertext。
    /// </summary>
    /// <param name="plainBytes">明文</param>
    /// <param name="key">32 字节密钥</param>
    /// <param name="associatedData">认证关联数据（导出任务上下文），可为 null</param>
    public static byte[] EncryptGcm(byte[] plainBytes, byte[] key, byte[]? associatedData)
    {
        var nonce = RandomNumberGenerator.GetBytes(NonceSize);
        var tag = new byte[TagSize];
        var cipherBytes = new byte[plainBytes.Length];

        using var aes = new AesGcm(key, TagSize);
        aes.Encrypt(nonce, plainBytes, cipherBytes, tag, associatedData);

        return [.. MagicV2, .. nonce, .. tag, .. cipherBytes];
    }

    /// <summary>
    /// 解密导出密文。按魔数路由：XYENC2 走 GCM 验签解密；XYENC1 走遗留 CBC（仅迁移期）。
    /// 任何篡改都会在 GCM 验签阶段抛出 <see cref="CryptographicException"/>。
    /// </summary>
    public static byte[] Decrypt(byte[] payload, byte[] key, byte[]? associatedData)
        => DetectFormat(payload) switch
        {
            XyExportCipherFormat.V2 => DecryptGcm(payload, key, associatedData),
            XyExportCipherFormat.LegacyV1 => DecryptLegacyCbc(payload, key),
            _ => throw new InvalidOperationException("XinYi export file is not encrypted or has unknown format.")
        };

    /// <summary>XYENC2 GCM 验签解密。</summary>
    private static byte[] DecryptGcm(byte[] payload, byte[] key, byte[]? associatedData)
    {
        var headerSize = MagicV2.Length + NonceSize + TagSize;
        if (payload.Length <= headerSize)
            throw new InvalidOperationException("XinYi export encrypted file payload is invalid.");

        var nonce = payload.AsSpan(MagicV2.Length, NonceSize);
        var tag = payload.AsSpan(MagicV2.Length + NonceSize, TagSize);
        var cipherBytes = payload.AsSpan(headerSize);

        var plainBytes = new byte[cipherBytes.Length];
        using var aes = new AesGcm(key, TagSize);
        // 验签失败（文件被篡改 / AAD 不匹配）时抛出 CryptographicException
        aes.Decrypt(nonce, cipherBytes, tag, plainBytes, associatedData);
        return plainBytes;
    }

    // ================================================================
    // XYENC3 分块 AEAD（纯函数原语；流式 IO 编排在外壳层 XyExportStreamCipher）
    // ================================================================

    /// <summary>
    /// 构建 XYENC3 文件头：MAGIC + KeyIdLen + KeyId + NoncePrefix。
    /// 文件头原样进入每个数据块的 AAD，任何头部篡改（含 KeyId 替换）都会验签失败。
    /// </summary>
    public static byte[] BuildV3Header(string keyId, byte[] noncePrefix)
    {
        if (noncePrefix is null || noncePrefix.Length != V3NoncePrefixSize)
            throw new InvalidOperationException("XinYi export V3 nonce prefix is invalid.");
        var keyIdBytes = Encoding.UTF8.GetBytes(keyId ?? string.Empty);
        if (keyIdBytes.Length is < 1 or > V3MaxKeyIdLength)
            throw new InvalidOperationException("XinYi export V3 key id is invalid.");
        return [.. MagicV3, (byte)keyIdBytes.Length, .. keyIdBytes, .. noncePrefix];
    }

    /// <summary>
    /// 从 7 字节前缀（MAGIC + KeyIdLen）计算 XYENC3 文件头总长度。
    /// 审阅报告 review P0-1：下载侧按 KeyId 查钥前只能先读到前缀，
    /// 严禁用要求"完整头部"的 GetV3HeaderSize 解析前缀（否则必然误判截断）。
    /// </summary>
    public static int GetV3HeaderSizeFromPrefix(ReadOnlySpan<byte> prefix)
    {
        if (prefix.Length < MagicV3.Length + 1)
            throw new InvalidOperationException("XinYi export V3 header is truncated.");
        if (!prefix[..MagicV3.Length].SequenceEqual(MagicV3))
            throw new InvalidOperationException("XinYi export file is not in XYENC3 format.");
        var keyIdLength = prefix[MagicV3.Length];
        if (keyIdLength is < 1 or > V3MaxKeyIdLength)
            throw new InvalidOperationException("XinYi export V3 key id length is invalid.");
        return MagicV3.Length + 1 + keyIdLength + V3NoncePrefixSize;
    }

    /// <summary>解析 XYENC3 文件头总长度（含魔数），输入不足或非法时 Fail Fast。</summary>
    public static int GetV3HeaderSize(ReadOnlySpan<byte> payload)
    {
        if (payload.Length < MagicV3.Length + 1)
            throw new InvalidOperationException("XinYi export V3 header is truncated.");
        var keyIdLength = payload[MagicV3.Length];
        if (keyIdLength is < 1 or > V3MaxKeyIdLength)
            throw new InvalidOperationException("XinYi export V3 key id length is invalid.");
        var headerSize = MagicV3.Length + 1 + keyIdLength + V3NoncePrefixSize;
        if (payload.Length < headerSize)
            throw new InvalidOperationException("XinYi export V3 header is truncated.");
        return headerSize;
    }

    /// <summary>从完整 XYENC3 文件头切片中读取 KeyId 字符串。</summary>
    public static string ReadV3KeyId(ReadOnlySpan<byte> header)
    {
        var keyIdLength = header[MagicV3.Length];
        return Encoding.UTF8.GetString(header.Slice(MagicV3.Length + 1, keyIdLength));
    }

    /// <summary>派生块 Nonce：NoncePrefix(4) || chunkIndex(8 LE)，每块唯一。</summary>
    private static byte[] DeriveV3ChunkNonce(ReadOnlySpan<byte> header, long chunkIndex)
    {
        var nonce = new byte[NonceSize];
        header[^V3NoncePrefixSize..].CopyTo(nonce);
        BinaryPrimitives.WriteInt64LittleEndian(nonce.AsSpan(V3NoncePrefixSize), chunkIndex);
        return nonce;
    }

    /// <summary>构建块级 AAD：完整文件头 || 任务 AAD || chunkIndex || isFinal。</summary>
    private static byte[] BuildV3ChunkAad(ReadOnlySpan<byte> header, byte[]? associatedData, long chunkIndex, bool isFinal)
    {
        var aadLength = header.Length + (associatedData?.Length ?? 0) + sizeof(long) + 1;
        var aad = new byte[aadLength];
        header.CopyTo(aad.AsSpan());
        associatedData?.CopyTo(aad, header.Length);
        BinaryPrimitives.WriteInt64LittleEndian(aad.AsSpan(header.Length + (associatedData?.Length ?? 0)), chunkIndex);
        aad[^1] = isFinal ? (byte)1 : (byte)0;
        return aad;
    }

    /// <summary>
    /// 加密单个数据块，输出帧：CipherLen(4 LE) + Tag(16) + Ciphertext。
    /// 末块以 isFinal=true 参与 AAD；空文件/空末块允许（CipherLen=0）。
    /// </summary>
    public static byte[] EncryptV3Chunk(ReadOnlySpan<byte> plainChunk, byte[] key, byte[] header, byte[]? associatedData, long chunkIndex, bool isFinal)
    {
        var nonce = DeriveV3ChunkNonce(header, chunkIndex);
        var chunkAad = BuildV3ChunkAad(header, associatedData, chunkIndex, isFinal);
        var tag = new byte[TagSize];
        var cipherBytes = new byte[plainChunk.Length];

        using var aes = new AesGcm(key, TagSize);
        aes.Encrypt(nonce, plainChunk, cipherBytes, tag, chunkAad);

        var frame = new byte[sizeof(int) + TagSize + cipherBytes.Length];
        BinaryPrimitives.WriteInt32LittleEndian(frame, cipherBytes.Length);
        tag.CopyTo(frame, sizeof(int));
        cipherBytes.CopyTo(frame, sizeof(int) + TagSize);
        return frame;
    }

    /// <summary>
    /// 验签解密单个数据块。CipherLen=0 的帧按 isFinal=true 验签；
    /// 任何篡改、乱序、跨文件拼接都在此抛出 <see cref="CryptographicException"/>。
    /// </summary>
    public static byte[] DecryptV3Chunk(ReadOnlySpan<byte> cipherChunk, ReadOnlySpan<byte> tag, byte[] key, byte[] header, byte[]? associatedData, long chunkIndex, bool isFinal)
    {
        var nonce = DeriveV3ChunkNonce(header, chunkIndex);
        var chunkAad = BuildV3ChunkAad(header, associatedData, chunkIndex, isFinal);
        var plainBytes = new byte[cipherChunk.Length];

        using var aes = new AesGcm(key, TagSize);
        aes.Decrypt(nonce, cipherChunk, tag, plainBytes, chunkAad);
        return plainBytes;
    }

    /// <summary>XYENC1 遗留 CBC 解密（仅迁移期读取，新文件禁止写入此格式）。</summary>
    private static byte[] DecryptLegacyCbc(byte[] payload, byte[] key)
    {
        if (payload.Length <= MagicV1.Length + 1)
            throw new InvalidOperationException("XinYi export encrypted file format is invalid.");

        var ivLength = payload[MagicV1.Length];
        var ivStart = MagicV1.Length + 1;
        var cipherStart = ivStart + ivLength;
        if (ivLength <= 0 || payload.Length <= cipherStart)
            throw new InvalidOperationException("XinYi export encrypted file payload is invalid.");

        var iv = payload[ivStart..cipherStart];
        var cipherBytes = payload[cipherStart..];

        using var aes = Aes.Create();
        aes.Key = key;
        aes.IV = iv;
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;

        using var decryptor = aes.CreateDecryptor();
        return decryptor.TransformFinalBlock(cipherBytes, 0, cipherBytes.Length);
    }
}
