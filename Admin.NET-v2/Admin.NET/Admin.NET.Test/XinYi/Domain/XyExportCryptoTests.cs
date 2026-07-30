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
}
