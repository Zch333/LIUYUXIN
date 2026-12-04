using System.Collections.Concurrent;

namespace Admin.NET.Application;

/// <summary>
/// 心忆轻训高频只读元数据进程内 L1 缓存（带短 TTL 与写后主动失效）。
/// 面向学生端高并发访问的量表定义、题目选项与启用目录，将热点读 QPS 从 DB 下沉至内存。
/// </summary>
public static class XyMetadataCache
{
    private sealed record CacheEntry(object Value, DateTime ExpiresAtUtc);

    private static readonly ConcurrentDictionary<string, CacheEntry> Store = new();
    private static readonly TimeSpan DefaultTtl = TimeSpan.FromSeconds(30);

    public static async Task<T> GetOrAddAsync<T>(string key, Func<Task<T>> factory, TimeSpan? ttl = null)
    {
        var now = DateTime.UtcNow;
        if (Store.TryGetValue(key, out var existing) && existing.ExpiresAtUtc > now && existing.Value is T typed)
            return typed;

        var value = await factory();
        Store[key] = new CacheEntry(value!, now.Add(ttl ?? DefaultTtl));
        return value;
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
}
