using System.Security.Cryptography;
using System.Text;
using Admin.NET.Application;
using Xunit;

namespace Admin.NET.Test.XinYi.Domain;

/// <summary>
/// 导出认证加密（XYENC2 AES-GCM）单元测试。
/// 锁定审阅报告 P0-1/P0-2 修复：密文篡改必须验签失败、明文格式必须可识别、AAD 不匹配必须拒绝。
/// </summary>
public class XyExportCryptoTests
{
    private static readonly byte[] Key = SHA256.HashData(Encoding.UTF8.GetBytes("test-master-key"));
    private static readonly byte[] Aad = Encoding.UTF8.GetBytes("ExportJobId=1;ProjectId=10;DatasetType=triallongtable");

    [Fact]
    public void EncryptGcm_ProducesXyenc2Frame_AndRoundTrips()
    {
        var plain = Encoding.UTF8.GetBytes("SubjectKey,Score\nabc,42\r\n");

        var payload = XyExportCrypto.EncryptGcm(plain, Key, Aad);

        Assert.Equal(XyExportCipherFormat.V2, XyExportCrypto.DetectFormat(payload));
        Assert.Equal(plain, XyExportCrypto.Decrypt(payload, Key, Aad));
    }

    [Fact]
    public void Decrypt_TamperedCiphertext_ThrowsCryptographicException()
    {
        var payload = XyExportCrypto.EncryptGcm(Encoding.UTF8.GetBytes("sensitive,data"), Key, Aad);
        // 翻转密文最后一个字节（CBC 可延展攻击在 GCM 下必须失败）
        payload[^1] ^= 0xFF;

        Assert.ThrowsAny<CryptographicException>(() => XyExportCrypto.Decrypt(payload, Key, Aad));
    }

    [Fact]
    public void Decrypt_TamperedNonce_ThrowsCryptographicException()
    {
        var payload = XyExportCrypto.EncryptGcm(Encoding.UTF8.GetBytes("sensitive,data"), Key, Aad);
        // 翻转 Nonce 首字节
        payload[XyExportCrypto.MagicV2.Length] ^= 0x01;

        Assert.ThrowsAny<CryptographicException>(() => XyExportCrypto.Decrypt(payload, Key, Aad));
    }

    [Fact]
    public void Decrypt_MismatchedAad_ThrowsCryptographicException()
    {
        var payload = XyExportCrypto.EncryptGcm(Encoding.UTF8.GetBytes("sensitive,data"), Key, Aad);
        // 用另一个导出任务的 AAD 解密：跨任务挪用必须验签失败
        var wrongAad = Encoding.UTF8.GetBytes("ExportJobId=2;ProjectId=10;DatasetType=triallongtable");

        Assert.ThrowsAny<CryptographicException>(() => XyExportCrypto.Decrypt(payload, Key, wrongAad));
    }

    [Fact]
    public void Decrypt_WrongKey_ThrowsCryptographicException()
    {
        var payload = XyExportCrypto.EncryptGcm(Encoding.UTF8.GetBytes("sensitive,data"), Key, Aad);
        var wrongKey = SHA256.HashData(Encoding.UTF8.GetBytes("another-key"));

        Assert.ThrowsAny<CryptographicException>(() => XyExportCrypto.Decrypt(payload, wrongKey, Aad));
    }

    [Fact]
    public void DetectFormat_PlainPayload_ReturnsPlain()
    {
        var plain = Encoding.UTF8.GetBytes("a,b,c\r\n1,2,3\r\n");

        Assert.Equal(XyExportCipherFormat.Plain, XyExportCrypto.DetectFormat(plain));
    }

    [Fact]
    public void Decrypt_PlainPayload_ThrowsInvalidOperationException()
    {
        var plain = Encoding.UTF8.GetBytes("not encrypted at all");

        Assert.Throws<InvalidOperationException>(() => XyExportCrypto.Decrypt(plain, Key, Aad));
    }

    [Fact]
    public void DeriveSubKey_DifferentPurposes_ProduceDifferentKeys()
    {
        var key1 = XyExportCrypto.DeriveSubKey(Key, "xinyi-export/pseudonym");
        var key2 = XyExportCrypto.DeriveSubKey(Key, "xinyi-export/watermark");

        Assert.Equal(32, key1.Length);
        Assert.Equal(32, key2.Length);
        Assert.NotEqual(key1, key2);
    }

    [Fact]
    public void DeriveSubKey_SameInputs_IsDeterministic()
    {
        var key1 = XyExportCrypto.DeriveSubKey(Key, "xinyi-export/pseudonym");
        var key2 = XyExportCrypto.DeriveSubKey(Key, "xinyi-export/pseudonym");

        Assert.Equal(key1, key2);
    }

    // ================================================================
    // XYENC3 分块 AEAD（review P1-密钥轮换 / P1-OOM）
    // ================================================================

    private static byte[] BuildV3Header(byte[] noncePrefix)
        => XyExportCrypto.BuildV3Header("2026-07", noncePrefix);

    [Fact]
    public void V3Header_RoundTrips_KeyIdAndSize()
    {
        var header = BuildV3Header([0x01, 0x02, 0x03, 0x04]);

        Assert.Equal(XyExportCipherFormat.V3, XyExportCrypto.DetectFormat(header));
        Assert.Equal(header.Length, XyExportCrypto.GetV3HeaderSize(header));
        Assert.Equal("2026-07", XyExportCrypto.ReadV3KeyId(header));
    }

    [Fact]
    public void V3Chunk_RoundTrips_PerChunk()
    {
        var header = BuildV3Header([0x0A, 0x0B, 0x0C, 0x0D]);
        var plain = Encoding.UTF8.GetBytes("chunk-payload-0");

        var frame = XyExportCrypto.EncryptV3Chunk(plain, Key, header, Aad, chunkIndex: 0, isFinal: false);
        var cipherLength = System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(frame);
        var tag = frame.AsSpan(sizeof(int), XyExportCrypto.TagSize);
        var cipher = frame.AsSpan(sizeof(int) + XyExportCrypto.TagSize);

        Assert.Equal(plain.Length, cipherLength);
        Assert.Equal(plain, XyExportCrypto.DecryptV3Chunk(cipher, tag, Key, header, Aad, chunkIndex: 0, isFinal: false));
    }

    [Fact]
    public void V3Chunk_ReorderedChunks_FailAuthentication()
    {
        var header = BuildV3Header([0x11, 0x12, 0x13, 0x14]);
        var frame0 = XyExportCrypto.EncryptV3Chunk(Encoding.UTF8.GetBytes("first"), Key, header, Aad, 0, false);
        // 用块序号 1 解密块 0：乱序拼接必须验签失败
        var tag = frame0.AsSpan(sizeof(int), XyExportCrypto.TagSize).ToArray();
        var cipher = frame0.AsSpan(sizeof(int) + XyExportCrypto.TagSize).ToArray();

        Assert.ThrowsAny<CryptographicException>(() =>
            XyExportCrypto.DecryptV3Chunk(cipher, tag, Key, header, Aad, chunkIndex: 1, isFinal: false));
    }

    [Fact]
    public void V3Chunk_TamperedFinalFlag_FailsAuthentication()
    {
        var header = BuildV3Header([0x21, 0x22, 0x23, 0x24]);
        var frame = XyExportCrypto.EncryptV3Chunk(Encoding.UTF8.GetBytes("data"), Key, header, Aad, 0, isFinal: false);
        var tag = frame.AsSpan(sizeof(int), XyExportCrypto.TagSize).ToArray();
        var cipher = frame.AsSpan(sizeof(int) + XyExportCrypto.TagSize).ToArray();

        // 同一帧按 isFinal=true 验签必须失败（防截断伪造末块）
        Assert.ThrowsAny<CryptographicException>(() =>
            XyExportCrypto.DecryptV3Chunk(cipher, tag, Key, header, Aad, 0, isFinal: true));
    }

    [Fact]
    public void V3Chunk_MismatchedKeyIdInHeader_FailsAuthentication()
    {
        var header = BuildV3Header([0x31, 0x32, 0x33, 0x34]);
        var plain = Encoding.UTF8.GetBytes("key-bound");
        var frame = XyExportCrypto.EncryptV3Chunk(plain, Key, header, Aad, 0, false);
        var tag = frame.AsSpan(sizeof(int), XyExportCrypto.TagSize).ToArray();
        var cipher = frame.AsSpan(sizeof(int) + XyExportCrypto.TagSize).ToArray();

        // 攻击者改写文件头 KeyId 指向另一密钥：文件头参与块 AAD，验签必须失败
        var forgedHeader = XyExportCrypto.BuildV3Header("2099-01", [0x31, 0x32, 0x33, 0x34]);
        Assert.ThrowsAny<CryptographicException>(() =>
            XyExportCrypto.DecryptV3Chunk(cipher, tag, Key, forgedHeader, Aad, 0, false));
    }

    [Fact]
    public void V3Chunk_TamperedCiphertext_FailsAuthentication()
    {
        var header = BuildV3Header([0x41, 0x42, 0x43, 0x44]);
        var frame = XyExportCrypto.EncryptV3Chunk(Encoding.UTF8.GetBytes("sensitive"), Key, header, Aad, 0, false);
        frame[^1] ^= 0xFF;
        var tag = frame.AsSpan(sizeof(int), XyExportCrypto.TagSize).ToArray();
        var cipher = frame.AsSpan(sizeof(int) + XyExportCrypto.TagSize).ToArray();

        Assert.ThrowsAny<CryptographicException>(() =>
            XyExportCrypto.DecryptV3Chunk(cipher, tag, Key, header, Aad, 0, false));
    }

    [Fact]
    public void V3Chunk_EmptyFinalChunk_RoundTrips()
    {
        var header = BuildV3Header([0x51, 0x52, 0x53, 0x54]);
        var frame = XyExportCrypto.EncryptV3Chunk(ReadOnlySpan<byte>.Empty, Key, header, Aad, 3, isFinal: true);
        var tag = frame.AsSpan(sizeof(int), XyExportCrypto.TagSize);
        var cipher = frame.AsSpan(sizeof(int) + XyExportCrypto.TagSize);

        Assert.Equal(0, System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(frame));
        Assert.Empty(XyExportCrypto.DecryptV3Chunk(cipher, tag, Key, header, Aad, 3, isFinal: true));
    }

    [Fact]
    public void V3Header_InvalidKeyIdLength_FailFast()
    {
        Assert.Throws<InvalidOperationException>(() => XyExportCrypto.BuildV3Header(string.Empty, [1, 2, 3, 4]));
        Assert.Throws<InvalidOperationException>(() => XyExportCrypto.BuildV3Header(new string('k', 65), [1, 2, 3, 4]));
        Assert.Throws<InvalidOperationException>(() => XyExportCrypto.BuildV3Header("k", [1, 2, 3]));
    }
}
