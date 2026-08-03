using System.Security.Cryptography;
using System.Text;
using Admin.NET.Application;
using Xunit;

namespace Admin.NET.Test.XinYi.Domain;

/// <summary>
/// XYENC3 文件级协议端到端测试（审阅报告 review P1）。
/// 覆盖 EncryptFileToV3Async → VerifyV3FileAsync → OpenV3DecryptStream 完整链路，
/// 锁死两个历史 P0 的回归：
///   - 非空文件必须携带合法 CipherLen=0 终止帧（否则必然验签失败）；
///   - 文件头前缀必须能被 7 字节前缀解析器正确展开。
/// 测试仅依赖临时文件 IO，不触碰 Furion App 上下文。
/// </summary>
public class XyExportStreamCipherTests : IDisposable
{
    private static readonly byte[] Key = SHA256.HashData(Encoding.UTF8.GetBytes("file-level-test-key"));
    private static readonly byte[] Aad = Encoding.UTF8.GetBytes("ExportJobId=1;ProjectId=2;DatasetType=TrialLongTable");
    private static readonly XyExportKeyMaterial KeyMaterial = new("2026-07", Key);

    /// <summary>与生产实现一致的分块粒度（4 MiB）。</summary>
    private const int ChunkSize = 4 * 1024 * 1024;

    private readonly string _workDir = Path.Combine(Path.GetTempPath(), $"xyenc3-test-{Guid.NewGuid():N}");

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_workDir)) Directory.Delete(_workDir, recursive: true);
        }
        catch (IOException)
        {
        }
    }

    private (string PlainPath, string CipherPath) NewFilePair()
    {
        Directory.CreateDirectory(_workDir);
        return (Path.Combine(_workDir, $"{Guid.NewGuid():N}.plain"),
            Path.Combine(_workDir, $"{Guid.NewGuid():N}.enc"));
    }

    private static async Task EncryptAsync(string plainPath, string cipherPath, byte[]? aad = null)
        => await XyExportStreamCipher.EncryptFileToV3Async(plainPath, cipherPath, KeyMaterial, aad ?? Aad, CancellationToken.None);

    /// <summary>完整下载链路：预验签 → 流式解密 → 全量读取。</summary>
    private static async Task<byte[]> DownloadAsync(string cipherPath, byte[]? key = null, byte[]? aad = null)
    {
        await XyExportStreamCipher.VerifyV3FileAsync(cipherPath, key ?? Key, aad ?? Aad, CancellationToken.None);
        await using var stream = XyExportStreamCipher.OpenV3DecryptStream(cipherPath, key ?? Key, aad ?? Aad, CancellationToken.None);
        using var output = new MemoryStream();
        await stream.CopyToAsync(output);
        return output.ToArray();
    }

    private async Task AssertRoundTripAsync(byte[] plain)
    {
        var (plainPath, cipherPath) = NewFilePair();
        await File.WriteAllBytesAsync(plainPath, plain);
        await EncryptAsync(plainPath, cipherPath);

        Assert.Equal(plain, await DownloadAsync(cipherPath));
    }

    [Fact]
    public async Task V3File_Empty_RoundTrips()
        => await AssertRoundTripAsync([]);

    [Fact]
    public async Task V3File_OneByte_RoundTrips()
        => await AssertRoundTripAsync([0x42]);

    [Fact]
    public async Task V3File_OneChunk_RoundTrips()
        => await AssertRoundTripAsync(Encoding.UTF8.GetBytes("心忆轻训导出内容,xinyi,export\r\n1,2,3\r\n"));

    [Fact]
    public async Task V3File_ExactlyChunkSize_RoundTrips()
    {
        var plain = new byte[ChunkSize];
        RandomNumberGenerator.Fill(plain);
        await AssertRoundTripAsync(plain);
    }

    [Fact]
    public async Task V3File_MultipleChunks_RoundTrips()
    {
        var plain = new byte[ChunkSize + 123];
        RandomNumberGenerator.Fill(plain);
        await AssertRoundTripAsync(plain);
    }

    [Fact]
    public async Task V3File_TruncatedFinalFrame_IsRejected()
    {
        var (plainPath, cipherPath) = NewFilePair();
        await File.WriteAllBytesAsync(plainPath, Encoding.UTF8.GetBytes("some export payload"));
        await EncryptAsync(plainPath, cipherPath);

        // 剥掉末尾空终止帧（4 字节长度 + 16 字节 Tag），模拟截断文件
        var bytes = await File.ReadAllBytesAsync(cipherPath);
        await File.WriteAllBytesAsync(cipherPath, bytes[..^(sizeof(int) + XyExportCrypto.TagSize)]);

        await Assert.ThrowsAnyAsync<CryptographicException>(() => DownloadAsync(cipherPath));
    }

    [Fact]
    public async Task V3File_TrailingBytes_AreRejected()
    {
        var (plainPath, cipherPath) = NewFilePair();
        await File.WriteAllBytesAsync(plainPath, Encoding.UTF8.GetBytes("payload"));
        await EncryptAsync(plainPath, cipherPath);

        // 终止帧之后追加垃圾字节：预验签必须拒绝（防拼接攻击）
        await using (var stream = new FileStream(cipherPath, FileMode.Append, FileAccess.Write))
        {
            await stream.WriteAsync(new byte[] { 0xDE, 0xAD, 0xBE, 0xEF });
        }

        await Assert.ThrowsAnyAsync<CryptographicException>(() => DownloadAsync(cipherPath));
    }

    [Fact]
    public async Task V3File_WrongAad_IsRejected()
    {
        var (plainPath, cipherPath) = NewFilePair();
        await File.WriteAllBytesAsync(plainPath, Encoding.UTF8.GetBytes("payload"));
        await EncryptAsync(plainPath, cipherPath);

        var wrongAad = Encoding.UTF8.GetBytes("ExportJobId=999;ProjectId=2;DatasetType=TrialLongTable");
        await Assert.ThrowsAnyAsync<CryptographicException>(() => DownloadAsync(cipherPath, aad: wrongAad));
    }

    [Fact]
    public async Task V3File_WrongKey_IsRejected()
    {
        var (plainPath, cipherPath) = NewFilePair();
        await File.WriteAllBytesAsync(plainPath, Encoding.UTF8.GetBytes("payload"));
        await EncryptAsync(plainPath, cipherPath);

        var wrongKey = SHA256.HashData(Encoding.UTF8.GetBytes("another-key"));
        await Assert.ThrowsAnyAsync<CryptographicException>(() => DownloadAsync(cipherPath, key: wrongKey));
    }

    [Fact]
    public async Task V3File_KeyId_IsResolvedFromHeader()
    {
        var (plainPath, cipherPath) = NewFilePair();
        await File.WriteAllBytesAsync(plainPath, Encoding.UTF8.GetBytes("payload"));
        await EncryptAsync(plainPath, cipherPath);

        // 模拟下载侧"先读前缀 → 展开完整头 → 取 KeyId"的查钥路径
        await using var stream = new FileStream(cipherPath, FileMode.Open, FileAccess.Read, FileShare.Read);
        var prefix = new byte[XyExportCrypto.MagicV3.Length + 1];
        var offset = 0;
        while (offset < prefix.Length)
            offset += await stream.ReadAsync(prefix.AsMemory(offset));

        var headerSize = XyExportCrypto.GetV3HeaderSizeFromPrefix(prefix);
        var header = new byte[headerSize];
        prefix.CopyTo(header, 0);
        var headerOffset = prefix.Length;
        while (headerOffset < headerSize)
            headerOffset += await stream.ReadAsync(header.AsMemory(headerOffset));

        Assert.Equal("2026-07", XyExportCrypto.ReadV3KeyId(header));
        Assert.Equal(XyExportCipherFormat.V3, XyExportCrypto.DetectFormat(header));
    }
}
