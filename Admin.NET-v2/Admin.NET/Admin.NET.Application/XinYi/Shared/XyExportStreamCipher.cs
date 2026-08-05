using System.Buffers.Binary;
using System.Security.Cryptography;

namespace Admin.NET.Application;

// ============================================================================
// 心忆轻训 XYENC3 流式加解密外壳（Imperative Shell：文件 IO 编排）。
// 修复审阅报告 review P1-OOM：旧链路"完整明文 string → 完整 byte[] → 完整密文 byte[]"
// 多倍放大内存；下载侧 ReadAllBytes+全量解密在并发下有现实 OOM 风险。
// 本类把加密/验签/解密都改为单块缓冲的流式管线，内存占用与文件大小解耦。
// 加解密原语在 Domain/XyExportCrypto（纯函数），此处只做流编排。
// ============================================================================

/// <summary>心忆导出 XYENC3 流式加解密编排器。</summary>
public static class XyExportStreamCipher
{
    /// <summary>加密侧单块明文粒度（4 MiB）：内存峰值与文件总大小解耦。</summary>
    private const int EncryptChunkPlainBytes = 4 * 1024 * 1024;

    /// <summary>文件 IO 缓冲区大小。</summary>
    private const int IoBufferSize = 81920;

    /// <summary>
    /// 将明文 CSV 临时文件分块加密为 XYENC3 密文文件（覆盖写入目标临时路径）。
    /// </summary>
    public static async Task EncryptFileToV3Async(string plainPath, string cipherPath, XyExportKeyMaterial keyMaterial, byte[]? associatedData, CancellationToken cancellationToken)
    {
        await using var input = new FileStream(plainPath, FileMode.Open, FileAccess.Read, FileShare.None, IoBufferSize, FileOptions.Asynchronous | FileOptions.SequentialScan);
        await EncryptStreamToV3Async(input, cipherPath, keyMaterial, associatedData, cancellationToken);
    }

    /// <summary>
    /// 从任意明源流分块加密为 XYENC3 密文文件（审阅报告 review P0-3）。
    /// 导出管道形态：CSV 生产者 → 有界内存管道 → 本方法 → 密文临时文件，
    /// 明文全程不落盘，主机崩溃也不会残留明文临时文件。
    /// </summary>
    public static async Task EncryptStreamToV3Async(Stream plaintext, string cipherPath, XyExportKeyMaterial keyMaterial, byte[]? associatedData, CancellationToken cancellationToken)
    {
        var noncePrefix = RandomNumberGenerator.GetBytes(XyExportCrypto.V3NoncePrefixSize);
        var header = XyExportCrypto.BuildV3Header(keyMaterial.KeyId, noncePrefix);

        await using var output = new FileStream(cipherPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, IoBufferSize, FileOptions.Asynchronous | FileOptions.WriteThrough);

        await output.WriteAsync(header, cancellationToken);

        var buffer = new byte[EncryptChunkPlainBytes];
        long chunkIndex = 0;
        int read;
        while ((read = await plaintext.ReadAsync(buffer, cancellationToken)) > 0)
        {
            // 审阅报告 review P0-2：数据块一律 isFinal=false。
            // 终止语义只由"CipherLen=0 的空块 + isFinal=true"表达，
            // 与解密侧 isFinal := (cipherLength == 0) 严格对齐——
            // 绝不允许在非空块上置 isFinal（AAD 不一致必然验签失败）。
            var frame = XyExportCrypto.EncryptV3Chunk(buffer.AsSpan(0, read), keyMaterial.Key, header, associatedData, chunkIndex++, isFinal: false);
            await output.WriteAsync(frame, cancellationToken);
        }

        // 无条件追加空终止帧（空明文也适用），保证下载侧总能以验签的末块结束
        var finalFrame = XyExportCrypto.EncryptV3Chunk(ReadOnlySpan<byte>.Empty, keyMaterial.Key, header, associatedData, chunkIndex, isFinal: true);
        await output.WriteAsync(finalFrame, cancellationToken);

        await output.FlushAsync(cancellationToken);
        output.Flush(flushToDisk: true);
    }

    /// <summary>
    /// 全量验签预检（pre-verify）：逐块验签并丢弃明文。
    /// 保证下载审计"验签成功才记录"的权威语义在流式模式下不弱化——
    /// 响应开始之前即确认整个文件未被篡改、未截断、无尾随垃圾。
    /// </summary>
    public static async Task VerifyV3FileAsync(string cipherPath, byte[] key, byte[]? associatedData, CancellationToken cancellationToken)
    {
        await using var stream = new FileStream(cipherPath, FileMode.Open, FileAccess.Read, FileShare.Read, IoBufferSize, FileOptions.Asynchronous | FileOptions.SequentialScan);
        var header = await ReadV3HeaderAsync(stream, cancellationToken);

        var (sawFinal, _) = await DecryptFramesAsync(stream, header, key, associatedData, discardPlain: true, cancellationToken);
        if (!sawFinal)
            throw new CryptographicException("XinYi export V3 file is truncated: final frame is missing.");
        if (stream.Position != stream.Length)
            throw new CryptographicException("XinYi export V3 file has trailing bytes after final frame.");
    }

    /// <summary>
    /// 打开 XYENC3 流式解密句柄（调用方负责 Dispose）。
    /// 每读取一个明文块即完成该块验签；块乱序/篡改在读取到对应块时抛出。
    /// 调用方必须先经 <see cref="VerifyV3FileAsync"/> 预检后再对外提供本流。
    /// </summary>
    public static Stream OpenV3DecryptStream(string cipherPath, byte[] key, byte[]? associatedData, CancellationToken cancellationToken)
    {
        var stream = new FileStream(cipherPath, FileMode.Open, FileAccess.Read, FileShare.Read, IoBufferSize, FileOptions.Asynchronous | FileOptions.SequentialScan);
        var header = ReadV3HeaderAsync(stream, cancellationToken).GetAwaiter().GetResult();
        return new XyV3DecryptStream(stream, header, key, associatedData, cancellationToken);
    }

    /// <summary>读取并校验 XYENC3 文件头（含魔数校验）。</summary>
    private static async Task<byte[]> ReadV3HeaderAsync(Stream stream, CancellationToken cancellationToken)
    {
        var magic = new byte[XyExportCrypto.MagicV3.Length];
        await ReadExactAsync(stream, magic, cancellationToken);
        if (!magic.AsSpan().SequenceEqual(XyExportCrypto.MagicV3))
            throw new InvalidOperationException("XinYi export file is not in XYENC3 format.");

        var keyIdLengthByte = new byte[1];
        await ReadExactAsync(stream, keyIdLengthByte, cancellationToken);
        var keyIdLength = keyIdLengthByte[0];
        if (keyIdLength is < 1 or > XyExportCrypto.V3MaxKeyIdLength)
            throw new InvalidOperationException("XinYi export V3 key id length is invalid.");

        var rest = new byte[keyIdLength + XyExportCrypto.V3NoncePrefixSize];
        await ReadExactAsync(stream, rest, cancellationToken);

        return [.. magic, .. keyIdLengthByte, .. rest];
    }

    /// <summary>
    /// 逐块读取帧并验签解密。返回 (是否读到末块, 拼接明文总长)。
    /// discardPlain=true 时丢弃明文（验签预检），否则通过 onPlain 回调输出。
    /// </summary>
    private static async Task<(bool SawFinal, long PlainLength)> DecryptFramesAsync(
        Stream stream, byte[] header, byte[] key, byte[]? associatedData, bool discardPlain, CancellationToken cancellationToken,
        Func<byte[], Task>? onPlain = null)
    {
        var lengthBuffer = new byte[sizeof(int)];
        long chunkIndex = 0;
        long plainLength = 0;

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!await TryReadExactAsync(stream, lengthBuffer, cancellationToken))
                return (false, plainLength); // 帧边界前 EOF：缺末块

            var cipherLength = BinaryPrimitives.ReadInt32LittleEndian(lengthBuffer);
            if (cipherLength < 0 || cipherLength > XyExportCrypto.V3MaxChunkPlainBytes)
                throw new InvalidOperationException("XinYi export V3 chunk length is invalid.");

            var tag = new byte[XyExportCrypto.TagSize];
            await ReadExactAsync(stream, tag, cancellationToken);
            var cipherBytes = new byte[cipherLength];
            await ReadExactAsync(stream, cipherBytes, cancellationToken);

            var isFinal = cipherLength == 0;
            var plainBytes = XyExportCrypto.DecryptV3Chunk(cipherBytes, tag, key, header, associatedData, chunkIndex++, isFinal);
            plainLength += plainBytes.Length;
            if (!discardPlain && onPlain != null && plainBytes.Length > 0)
                await onPlain(plainBytes);

            if (isFinal) return (true, plainLength);
        }
    }

    /// <summary>读满缓冲区；流提前结束视为截断（Fail Fast）。</summary>
    private static async Task ReadExactAsync(Stream stream, byte[] buffer, CancellationToken cancellationToken)
    {
        if (!await TryReadExactAsync(stream, buffer, cancellationToken))
            throw new EndOfStreamException("XinYi export V3 file is truncated.");
    }

    /// <summary>尝试读满缓冲区；在缓冲区起始处即遇 EOF 返回 false。</summary>
    private static async Task<bool> TryReadExactAsync(Stream stream, byte[] buffer, CancellationToken cancellationToken)
    {
        var offset = 0;
        while (offset < buffer.Length)
        {
            var read = await stream.ReadAsync(buffer.AsMemory(offset), cancellationToken);
            if (read == 0)
            {
                if (offset == 0) return false;
                throw new EndOfStreamException("XinYi export V3 file is truncated.");
            }
            offset += read;
        }
        return true;
    }

    /// <summary>
    /// XYENC3 流式解密只读流：惰性逐块验签解密，单块明文缓冲，内存有界。
    /// 客户端断连时通过 CancellationToken 中止后续块读取。
    /// </summary>
    private sealed class XyV3DecryptStream : Stream
    {
        private readonly Stream _inner;
        private readonly byte[] _header;
        private readonly byte[] _key;
        private readonly byte[]? _associatedData;
        private readonly CancellationToken _cancellationToken;
        private readonly byte[] _lengthBuffer = new byte[sizeof(int)];

        private byte[]? _plainChunk;
        private int _plainOffset;
        private long _chunkIndex;
        private bool _endOfStream;

        public XyV3DecryptStream(Stream inner, byte[] header, byte[] key, byte[]? associatedData, CancellationToken cancellationToken)
        {
            _inner = inner;
            _header = header;
            _key = key;
            _associatedData = associatedData;
            _cancellationToken = cancellationToken;
        }

        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            if (_endOfStream) return 0;

            while (_plainChunk == null || _plainOffset >= _plainChunk.Length)
            {
                if (!await LoadNextChunkAsync(cancellationToken)) return 0;
            }

            var available = _plainChunk.Length - _plainOffset;
            var count = Math.Min(available, buffer.Length);
            _plainChunk.AsMemory(_plainOffset, count).CopyTo(buffer);
            _plainOffset += count;
            return count;
        }

        public override int Read(byte[] buffer, int offset, int count)
            => ReadAsync(buffer.AsMemory(offset, count), _cancellationToken).AsTask().GetAwaiter().GetResult();

        /// <summary>读取并解密下一帧；末块验签后标记流结束。返回 false 表示已无更多明文。</summary>
        private async Task<bool> LoadNextChunkAsync(CancellationToken cancellationToken)
        {
            var linked = CancellationTokenSource.CreateLinkedTokenSource(_cancellationToken, cancellationToken);
            var token = linked.Token;

            if (!await TryReadExactAsync(_inner, _lengthBuffer, token))
                throw new EndOfStreamException("XinYi export V3 file is truncated: final frame is missing.");

            var cipherLength = BinaryPrimitives.ReadInt32LittleEndian(_lengthBuffer);
            if (cipherLength < 0 || cipherLength > XyExportCrypto.V3MaxChunkPlainBytes)
                throw new InvalidOperationException("XinYi export V3 chunk length is invalid.");

            var tag = new byte[XyExportCrypto.TagSize];
            await ReadExactAsync(_inner, tag, token);
            var cipherBytes = new byte[cipherLength];
            await ReadExactAsync(_inner, cipherBytes, token);

            var isFinal = cipherLength == 0;
            var plainBytes = XyExportCrypto.DecryptV3Chunk(cipherBytes, tag, _key, _header, _associatedData, _chunkIndex++, isFinal);
            if (isFinal)
            {
                _endOfStream = true;
                return false;
            }

            _plainChunk = plainBytes;
            _plainOffset = 0;
            return true;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _inner.Dispose();
            base.Dispose(disposing);
        }

        public override void Flush() { }
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
