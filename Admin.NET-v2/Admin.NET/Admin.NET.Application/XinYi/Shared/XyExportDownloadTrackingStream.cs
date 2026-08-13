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
    // 内部包装的解密下载流（XYENC3 分块流）
    private readonly Stream _inner;
    // 下载审计日志主键（XyExportDownloadLog.Id），用于终态回写时定位记录
    private readonly long _logId;
    // DI 作用域工厂：流传输发生在 Action 返回之后，请求作用域的仓储可能已释放
    // 必须创建独立作用域来保证终态回写时数据库连接仍然可用
    private readonly IServiceScopeFactory _scopeFactory;
    // 日志记录器：用于记录终态回写失败等异常（不上抛，避免中断流关闭）
    private readonly ILogger _logger;
    // 已传输字节数：Interlocked 原子累加，线程安全
    private long _transferredBytes;
    // EOF 标记：Volatile 读写，1 表示已读到文件末尾（完整传输的证据）
    private int _eofReached;
    // 内部流释放标记：Interlocked 原子操作，防止重复 Dispose
    private int _innerDisposed;
    // 终态回写标记：Interlocked 原子操作，保证 CAS 幂等（重复 Dispose 不会覆盖）
    private int _finalized;

    // 构造函数：注入内部流、审计日志 ID、DI 作用域工厂、日志记录器
    // 所有依赖都做 null 检查，Fail Fast 防止空引用异常
    public XyExportDownloadTrackingStream(Stream inner, long logId, IServiceScopeFactory scopeFactory, ILogger logger)
    {
        // 内部解密流：XYENC3 分块边解密边下发，避免全量明文驻留内存
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
        // 审计日志 ID：终态回写时更新对应记录的状态为 Completed/Aborted
        _logId = logId;
        // DI 作用域工厂：用于创建独立作用域执行终态回写
        _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
        // 日志记录器：终态回写失败时记录警告，不影响流关闭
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

    // Track 方法：拦截每次 Read 调用，追踪传输进度
    // read > 0：正常读取到数据，累加已传输字节数
    // read == 0：读到 EOF（文件末尾），标记完整传输
    // Interlocked.Add 保证多线程环境下的原子性（虽然 ASP.NET 通常单线程读取，但保持防御性）
    // Volatile.Write 保证 EOF 标记的可见性（防止编译器优化导致其他线程看不到更新）
    private int Track(int read)
    {
        if (read > 0) Interlocked.Add(ref _transferredBytes, read);
        else if (read == 0) Volatile.Write(ref _eofReached, 1); // 读到 EOF：完整传输的证据
        return read;
    }

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    // Dispose 方法：同步释放路径
    // ASP.NET Core 无 SynchronizationContext，同步等待异步方法不会死锁
    // FileStreamResult 执行器优先调用 DisposeAsync，Dispose 作为兜底
    // finally 块确保终态回写必然执行，即使 DisposeInner 抛出异常
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            try
            {
                // 先释放内部流（XYENC3 解密流）
                DisposeInner();
            }
            finally
            {
                // 终态回写：Started → Completed/Aborted
                // ASP.NET 无 SynchronizationContext，同步等待不会死锁
                // FileStreamResult 执行器走 DisposeAsync 时该调用因 Interlocked 幂等直接返回
                FinalizeAsync().GetAwaiter().GetResult();
            }
        }
        base.Dispose(disposing);
    }

    public override async ValueTask DisposeAsync()
    {
        try
        {
            await DisposeInnerAsync().ConfigureAwait(false);
        }
        finally
        {
            await FinalizeAsync().ConfigureAwait(false);
            GC.SuppressFinalize(this);
        }
    }

    private void DisposeInner()
    {
        if (Interlocked.Exchange(ref _innerDisposed, 1) == 0) _inner.Dispose();
    }

    private ValueTask DisposeInnerAsync()
    {
        if (Interlocked.Exchange(ref _innerDisposed, 1) != 0) return ValueTask.CompletedTask;
        return _inner.DisposeAsync();
    }

    /// <summary>
    /// 终态回写：Started → Completed/Aborted（CAS 幂等，重复 Dispose 不会覆盖）。
    /// 不响应下载方的取消令牌——终结审计必须在客户端断开后依然落库。
    /// 回写失败只记日志不上抛：审计终结不能中断响应流的正常关闭。
    /// </summary>
    // FinalizeAsync 方法：终态回写，将审计记录从 Started 终结为 Completed/Aborted
    // Interlocked.Exchange 实现 CAS（Compare-And-Swap）幂等：重复调用直接返回
    // 不响应下载方的取消令牌：终结审计必须在客户端断开后依然落库
    // 回写失败只记日志不上抛：审计终结不能中断响应流的正常关闭
    private async Task FinalizeAsync()
    {
        // CAS 幂等：_finalized 从 0 原子交换为 1，若已是 1 则直接返回
        // 这保证了重复 Dispose/DisposeAsync 不会重复回写审计记录
        if (Interlocked.Exchange(ref _finalized, 1) != 0) return;

        try
        {
            // 创建独立 DI 作用域：流传输发生在 Action 返回之后，请求作用域的仓储可能已释放
            // 必须创建新作用域来保证数据库连接仍然可用
            using var scope = _scopeFactory.CreateScope();
            // CopyNew 创建独立的 SqlSugar 客户端实例，避免共享上下文导致的线程安全问题
            var db = scope.ServiceProvider.GetRequiredService<ISqlSugarClient>().CopyNew();
            // 终态回写：根据是否读到 EOF 判定为 Completed（完整传输）或 Aborted（中途断开）
            // Volatile.Read 保证读到最新的 EOF 标记
            // Interlocked.Read 保证读到最新的已传输字节数
            await db.Updateable<XyExportDownloadLog>()
                .SetColumns(u => new XyExportDownloadLog
                {
                    // Status：读到 EOF → Completed（完整下发）；未读到 EOF → Aborted（客户端断连/取消）
                    Status = Volatile.Read(ref _eofReached) != 0
                        ? XyExportDownloadStatusEnum.Completed
                        : XyExportDownloadStatusEnum.Aborted,
                    // 完成时间：终态回写时刻
                    CompletedTime = DateTime.Now,
                    // 已传输字节数：用于分析传输中断位置
                    TransferredBytes = Interlocked.Read(ref _transferredBytes)
                })
                // CAS 条件：只更新 Status == Started 的记录，防止并发覆盖
                // 若多个 Dispose 路径同时执行，只有一个能成功更新
                .Where(u => u.Id == _logId && u.Status == XyExportDownloadStatusEnum.Started)
                .ExecuteCommandAsync();
        }
        catch (Exception ex)
        {
            // 终态回写失败只记日志不上抛：审计终结不能中断响应流的正常关闭
            // 即使审计失败，文件下载也应该正常完成
            _logger.LogWarning(ex, "心忆导出下载审计终结回写失败 LogId={LogId}", _logId);
        }
    }
}
