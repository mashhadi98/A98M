using A98M.Application.Caching;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace A98M.Infrastructure.Caching;

public sealed class ContentCacheOptions
{
    public TimeSpan DefaultTtl { get; init; } = TimeSpan.FromMinutes(5);
}

internal sealed class MemoryContentCache(
    IServiceScopeFactory scopes,
    IOptions<ContentCacheOptions> options,
    TimeProvider clock,
    ILogger<MemoryContentCache> logger) : IContentCache, IDisposable
{
    private const int Capacity = 1024;
    private readonly MemoryCache _entries = new(new MemoryCacheOptions { TrackStatistics = false });
    private readonly object _gate = new();
    private readonly Dictionary<QueryKey, Entry> _active = [];
    private readonly Dictionary<QueryKey, Refreshing> _refreshing = [];
    private readonly Dictionary<ContentCacheGroup, long> _versions = [];

    public async Task<TResult> GetOrCreateAsync<TQuery, TResult>(TQuery query, CancellationToken cancellationToken)
        where TQuery : IContentCacheQuery<TResult>
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(query.CacheKey);
        cancellationToken.ThrowIfCancellationRequested();

        var key = new QueryKey(typeof(TQuery), typeof(TResult), query.CacheKey);
        var groups = query.Groups.Distinct().ToArray();
        if (groups.Length == 0)
            throw new ArgumentException("A cached query must declare its content dependencies.", nameof(query));

        var descriptor = new QueryDescriptor(key, groups, async (services, token) =>
            await services.GetRequiredService<IContentCacheLoader<TQuery, TResult>>().LoadAsync(query, token));

        long[] versions;
        lock (_gate)
        {
            if (_entries.TryGetValue(key, out Entry? cached))
            {
                if (cached!.Value is not IContentCacheExpiry { ExpiresAtUtc: { } expiration } ||
                    expiration > clock.GetUtcNow())
                    return (TResult)cached.Value!;

                _entries.Remove(key);
                _active.Remove(key);
            }

            versions = GetVersions(groups);
        }

        var value = await LoadAsync(descriptor, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();

        lock (_gate)
        {
            StoreIfCurrent(descriptor, versions, value);
        }

        return (TResult)value!;
    }

    public async Task<ContentCacheRefreshResult> RefreshAfterCommitAsync(
        IReadOnlyCollection<ContentCacheGroup> changedGroups)
    {
        var changed = changedGroups.ToHashSet();
        RefreshWork[] work;

        lock (_gate)
        {
            foreach (var group in changed)
                _versions[group] = _versions.GetValueOrDefault(group) + 1;

            var affected = _active.Values
                .Where(entry => entry.Query.Groups.Any(changed.Contains)
                    && _entries.TryGetValue(entry.Query.Key, out _))
                .Select(entry => entry.Query)
                .Concat(_refreshing.Values.Select(item => item.Query).Where(query => query.Groups.Any(changed.Contains)))
                .DistinctBy(query => query.Key)
                .ToArray();

            work = affected.Select(query => new RefreshWork(query, GetVersions(query.Groups))).ToArray();
            foreach (var query in affected)
            {
                _active.Remove(query.Key);
                _entries.Remove(query.Key);

                if (_refreshing.TryGetValue(query.Key, out var refreshing))
                    refreshing.Count++;
                else
                    _refreshing.Add(query.Key, new Refreshing(query));
            }
        }

        var refreshed = 0;
        var failed = 0;
        try
        {
            await Parallel.ForEachAsync(work, new ParallelOptions { MaxDegreeOfParallelism = 4 }, async (item, token) =>
            {
                lock (_gate)
                {
                    if (!IsCurrent(item.Query.Groups, item.Versions))
                        return;
                }

                try
                {
                    var value = await LoadAsync(item.Query, token);
                    lock (_gate)
                    {
                        if (StoreIfCurrent(item.Query, item.Versions, value))
                            Interlocked.Increment(ref refreshed);
                    }
                }
                catch (Exception exception)
                {
                    lock (_gate)
                    {
                        if (!IsCurrent(item.Query.Groups, item.Versions))
                            return;
                    }

                    Interlocked.Increment(ref failed);
                    logger.LogWarning("Content cache refresh failed for {QueryType} with {FailureType}",
                        item.Query.Key.QueryType.Name, exception.GetType().Name);
                }
            });
        }
        finally
        {
            lock (_gate)
            {
                foreach (var item in work)
                {
                    var key = item.Query.Key;
                    if (--_refreshing[key].Count == 0)
                        _refreshing.Remove(key);
                }
            }
        }

        return new ContentCacheRefreshResult(refreshed, failed);
    }

    private async Task<object?> LoadAsync(QueryDescriptor query, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        return await query.Load(scope.ServiceProvider, cancellationToken);
    }

    private long[] GetVersions(ContentCacheGroup[] groups) =>
        groups.Select(group => _versions.GetValueOrDefault(group)).ToArray();

    private bool IsCurrent(ContentCacheGroup[] groups, long[] versions)
    {
        for (var index = 0; index < groups.Length; index++)
        {
            if (_versions.GetValueOrDefault(groups[index]) != versions[index])
                return false;
        }

        return true;
    }

    private bool StoreIfCurrent(QueryDescriptor query, long[] versions, object? value)
    {
        if (!IsCurrent(query.Groups, versions))
            return false;

        var ttl = options.Value.DefaultTtl;
        if (value is IContentCacheExpiry { ExpiresAtUtc: { } expiry })
        {
            var untilExpiry = expiry - clock.GetUtcNow();
            if (untilExpiry <= TimeSpan.Zero)
                return false;
            if (untilExpiry < ttl)
                ttl = untilExpiry;
        }

        if (!_active.ContainsKey(query.Key) && !_refreshing.ContainsKey(query.Key))
        {
            // Reserve capacity for keys being refreshed, even while their values are absent.
            var occupied = _active.Count + _refreshing.Keys.Count(key => !_active.ContainsKey(key));
            if (occupied >= Capacity)
            {
                var victim = _active.Values.FirstOrDefault(entry => !_refreshing.ContainsKey(entry.Query.Key));
                if (victim is null)
                    return false;

                _active.Remove(victim.Query.Key);
                _entries.Remove(victim.Query.Key);
            }
        }

        var entry = new Entry(query, value);
        _active[query.Key] = entry;
        var entryOptions = new MemoryCacheEntryOptions { AbsoluteExpirationRelativeToNow = ttl };
        entryOptions.RegisterPostEvictionCallback((_, oldValue, _, _) =>
        {
            lock (_gate)
            {
                if (_active.TryGetValue(query.Key, out var current) && ReferenceEquals(current, oldValue))
                    _active.Remove(query.Key);
            }
        });
        _entries.Set(query.Key, entry, entryOptions);
        return true;
    }

    public void Dispose() => _entries.Dispose();

    private readonly record struct QueryKey(Type QueryType, Type ResultType, string Inputs);
    private sealed record QueryDescriptor(QueryKey Key, ContentCacheGroup[] Groups,
        Func<IServiceProvider, CancellationToken, Task<object?>> Load);
    private sealed record Entry(QueryDescriptor Query, object? Value);
    private sealed record RefreshWork(QueryDescriptor Query, long[] Versions);
    private sealed class Refreshing(QueryDescriptor query)
    {
        public QueryDescriptor Query { get; } = query;
        public int Count { get; set; } = 1;
    }
}

