using Admin.NET.Application;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Admin.NET.Test.XinYi.Domain;

/// <summary>
/// 导出下载追踪流（XyExportDownloadTrackingStream）不变量测试。
/// 审计终态回写依赖数据库（独立 DI 作用域），属于基础设施侧；
/// 本测试锁定对流式响应至关重要的安全不变量：
/// 1. 内容透传完整（不改变下载字节流）；
/// 2. 终态回写失败（如 DB 不可用）绝不中断响应流关闭（审计不能反向影响下载）；
/// 3. Dispose/DisposeAsync 重复调用幂等（ASP.NET 不同执行路径可能触发多次）。
/// </summary>
public class XyExportDownloadTrackingStreamTests
{
    /// <summary>终态回写必然失败的 ScopeFactory（无 SqlSugarClient 注册）。</summary>
    private sealed class ThrowingScopeFactory : IServiceScopeFactory
    {
        public IServiceScope CreateScope() => new ThrowingScope();

        private sealed class ThrowingScope : IServiceScope
        {
            public IServiceProvider ServiceProvider { get; } = new EmptyProvider();

            public void Dispose()
            {
            }
        }

        private sealed class EmptyProvider : IServiceProvider
        {
            // GetRequiredService<ISqlSugarClient>() 必然得到 null 并抛 InvalidOperationException
            public object? GetService(Type serviceType) => null;
        }
    }

    private static XyExportDownloadTrackingStream Wrap(Stream inner)
        => new(inner, logId: 1, new ThrowingScopeFactory(), NullLogger.Instance);

    [Fact]
    public async Task FullRead_TransfersAllBytes_DoesNotThrowOnDispose()
    {
        var payload = Enumerable.Range(0, 10_000).Select(u => (byte)(u % 251)).ToArray();
        var tracked = Wrap(new MemoryStream(payload));

        var output = new MemoryStream();
        await tracked.CopyToAsync(output);
        Assert.Equal(payload, output.ToArray());

        // 完整读取到 EOF → 终结为 Completed；DB 不可用时回写失败必须静默（只记日志）
        await tracked.DisposeAsync();
        await tracked.DisposeAsync(); // 幂等：重复关闭不抛
    }

    [Fact]
    public async Task PartialRead_Dispose_DoesNotThrow()
    {
        var payload = new byte[4096];
        new Random(42).NextBytes(payload);
        var tracked = Wrap(new MemoryStream(payload));

        // 只读一部分就关闭（模拟客户端断连）→ 终结为 Aborted；回写失败必须静默
        var buffer = new byte[128];
        var read = await tracked.ReadAsync(buffer);
        Assert.Equal(128, read);

        await tracked.DisposeAsync();
    }

    [Fact]
    public void SyncDispose_Repeated_DoesNotThrow()
    {
        var tracked = Wrap(new MemoryStream(new byte[] { 1, 2, 3 }));
        tracked.Dispose();
        tracked.Dispose(); // 幂等
    }

    [Fact]
    public async Task SeekAndWrite_AreNotSupported()
    {
        var tracked = Wrap(new MemoryStream(new byte[] { 1 }));
        Assert.False(tracked.CanSeek);
        Assert.False(tracked.CanWrite);
        Assert.Throws<NotSupportedException>(() => tracked.Seek(0, SeekOrigin.Begin));
        Assert.Throws<NotSupportedException>(() => tracked.Position);
        await Assert.ThrowsAsync<NotSupportedException>(async () => await tracked.WriteAsync(new byte[] { 1 }, 0, 1));
        await tracked.DisposeAsync();
    }
}
