using System.Collections.Concurrent;

namespace Admin.NET.Application;

/// <summary>
/// 心忆轻训高频只读元数据进程内 L1 缓存（带短 TTL、并发防击穿与写后主动失效）。
/// 面向学生端高并发访问的量表定义、题目选项、启用目录与积分规则，将热点读 QPS 从 DB 下沉至内存。
/// </summary>
public static class XyMetadataCache
{
    private sealed record CacheEntry(object? Value, DateTime ExpiresAtUtc);

    private static readonly ConcurrentDictionary<string, CacheEntry> Store = new();
    private static readonly ConcurrentDictionary<string, Lazy<Task<object?>>> InFlight = new();
    private static readonly TimeSpan DefaultTtl = TimeSpan.FromSeconds(30);

    public static async Task<T> GetOrAddAsync<T>(string key, Func<Task<T>> factory, TimeSpan? ttl = null)
    {
        var now = DateTime.UtcNow;
        if (Store.TryGetValue(key, out var existing) && existing.ExpiresAtUtc > now && existing.Value is T typed)
            return typed;

        // 并发防击穿：同一 key 的冷缓存并发读共享单次 DB 查询
        var lazyTask = InFlight.GetOrAdd(key, _ => new Lazy<Task<object?>>(async () =>
        {
            var value = await factory();
            Store[key] = new CacheEntry(value, DateTime.UtcNow.Add(ttl ?? DefaultTtl));
            return value;
        }));

        try
        {
            var result = await lazyTask.Value;
            return (T)result!;
        }
        finally
        {
            InFlight.TryRemove(new KeyValuePair<string, Lazy<Task<object?>>>(key, lazyTask));
        }
    }

    public static void InvalidatePrefix(string prefix)
    {
        foreach (var key in Store.Keys)
        {
            if (key.StartsWith(prefix, StringComparison.Ordinal))
                Store.TryRemove(key, out _);
        }
    }

    public static void InvalidateScales() => InvalidatePrefix("xy:meta:scale:");
    public static void InvalidatePointRules() => InvalidatePrefix("xy:meta:point_rules");
}
