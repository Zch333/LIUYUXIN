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
//   XYENC2（新写强制）          : MAGIC(6) + Nonce(12) + Tag(16) + GCM密文
//
// XYENC2 通过 AAD（Associated Data）把 ExportJobId/ProjectId/DatasetType 绑定进
// 认证标签：任何文件被替换、跨任务挪用、密文/Nonce/Tag 被位翻转，解密都会
// 抛出 CryptographicException，而不是静默产出被篡改的明文。
// ============================================================================

/// <summary>导出密文格式版本识别结果。</summary>
public enum XyExportCipherFormat
{
    /// <summary>无加密魔数：明文文件，生产环境必须拒绝下载。</summary>
    Plain = 0,

    /// <summary>XYENC1：遗留 AES-CBC 格式，仅允许迁移期读取。</summary>
    LegacyV1 = 1,

    /// <summary>XYENC2：AES-256-GCM 认证加密格式。</summary>
    V2 = 2
}

/// <summary>
/// 心忆导出文件认证加密原语。
/// 密钥派生、加解密、格式识别全部为确定性纯函数。
/// </summary>
public static class XyExportCrypto
{
    /// <summary>XYENC1 遗留魔数（仅读取迁移用）。</summary>
    public static readonly byte[] MagicV1 = Encoding.ASCII.GetBytes("XYENC1");

    /// <summary>XYENC2 魔数（新文件强制）。</summary>
    public static readonly byte[] MagicV2 = Encoding.ASCII.GetBytes("XYENC2");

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
