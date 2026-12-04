using System.Threading;
using System.Threading.Tasks;
using Admin.NET.Application;
using Xunit;

namespace Admin.NET.Test.XinYi.Domain;

public class XyMetadataCacheTests
{
    [Fact]
    public async Task GetOrAddAsync_CoalescesConcurrentStampede()
    {
        var key = $"test:stampede:{System.Guid.NewGuid():N}";
        var calls = 0;
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var tasks = new Task<string>[16];
        for (var i = 0; i < tasks.Length; i++)
        {
            tasks[i] = XyMetadataCache.GetOrAddAsync(key, async () =>
            {
                Interlocked.Increment(ref calls);
                await gate.Task;
                return "cached-value";
            }, System.TimeSpan.FromMinutes(1));
        }

        gate.SetResult();
        var results = await Task.WhenAll(tasks);

        Assert.Equal(1, calls);
        Assert.All(results, r => Assert.Equal("cached-value", r));
    }

    [Fact]
    public async Task InvalidatePrefix_ForcesReloadOnNextRead()
    {
        var prefix = $"test:inv:{System.Guid.NewGuid():N}:";
        var key = prefix + "item";
        var version = 0;

        var first = await XyMetadataCache.GetOrAddAsync(key, () => Task.FromResult(++version), System.TimeSpan.FromMinutes(5));
        var second = await XyMetadataCache.GetOrAddAsync(key, () => Task.FromResult(++version), System.TimeSpan.FromMinutes(5));
        XyMetadataCache.InvalidatePrefix(prefix);
        var third = await XyMetadataCache.GetOrAddAsync(key, () => Task.FromResult(++version), System.TimeSpan.FromMinutes(5));

        Assert.Equal(1, first);
        Assert.Equal(1, second);
        Assert.Equal(2, third);
    }
}
