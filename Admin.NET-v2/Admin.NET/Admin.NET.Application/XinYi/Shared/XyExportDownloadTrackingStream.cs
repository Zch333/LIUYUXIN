using Microsoft.Extensions.Logging;
using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 导出下载完成追踪流（审阅报告 P0-2：下载审计语义）。
/// 包装已验签的解密下载流，在流关闭时把下载审计从 Started 终结为：
/// - Completed：读到了 EOF（文件完整下发）；
/// - Aborted：未读到 EOF 即关闭（客户端断连/取消/传输中断）。
/// 🛡️ 为什么不能只靠"验签通过即记下载成功"：
/// FileStreamResult 由 ASP.NET 在 Action 返回后才传输流，客户端随时可能断开。
/// 验签通过只代表"开始"，不代表"完成"——审计必须区分两者才能回答"数据是否真正离开系统"。
/// 🛡️ 终态回写使用独立 DI 作用域：流传输发生在 Action 返回之后，
/// 不能依赖请求作用域的仓储仍然可用。CAS 条件（Status == Started）保证重复 Dispose 幂等。
/// </summary>
public sealed class XyExportDownloadTrackingStream : Stream
{
    private readonly Stream _inner;
    private readonly long _logId;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger _logger;
    private long _transferredBytes;
    private bool _eofReached;
    private bool _finalized;

    public XyExportDownloadTrackingStream(Stream inner, long logId, IServiceScopeFactory scopeFactory, ILogger logger)
    {
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
        _logId = logId;
        _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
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

    public override void Flush()
    {
    }

    public override int Read(byte[] buffer, int offset, int count)
        => Track(_inner.Read(buffer, offset, count));

    public override int Read(Span<byte> buffer)
        => Track(_inner.Read(buffer));

    public override async Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        => Track(await _inner.ReadAsync(buffer, offset, count, cancellationToken).ConfigureAwait(false));

    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        => Track(await _inner.ReadAsync(buffer, cancellationToken).ConfigureAwait(false));

    private int Track(int read)
    {
        if (read > 0) _transferredBytes += read;
        else if (read == 0) _eofReached = true; // 读到 EOF：完整传输的证据
        return read;
    }

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _inner.Dispose();
            // ASP.NET 无 SynchronizationContext，同步等待不会死锁；
            // FileStreamResult 执行器走 DisposeAsync 时该调用因 _finalized 幂等直接返回。
            FinalizeAsync().GetAwaiter().GetResult();
        }
        base.Dispose(disposing);
    }

    public override async ValueTask DisposeAsync()
    {
        await _inner.DisposeAsync().ConfigureAwait(false);
        await FinalizeAsync().ConfigureAwait(false);
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// 终态回写：Started → Completed/Aborted（CAS 幂等，重复 Dispose 不会覆盖）。
    /// 不响应下载方的取消令牌——终结审计必须在客户端断开后依然落库。
    /// 回写失败只记日志不上抛：审计终结不能中断响应流的正常关闭。
    /// </summary>
    private async Task FinalizeAsync()
    {
        if (_finalized) return;
        _finalized = true;

        try
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ISqlSugarClient>().CopyNew();
            await db.Updateable<XyExportDownloadLog>()
                .SetColumns(u => new XyExportDownloadLog
                {
                    Status = _eofReached ? XyExportDownloadStatusEnum.Completed : XyExportDownloadStatusEnum.Aborted,
                    CompletedTime = DateTime.Now,
                    TransferredBytes = _transferredBytes
                })
                .Where(u => u.Id == _logId && u.Status == XyExportDownloadStatusEnum.Started)
                .ExecuteCommandAsync();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "心忆导出下载审计终结回写失败 LogId={LogId}", _logId);
        }
    }
}
