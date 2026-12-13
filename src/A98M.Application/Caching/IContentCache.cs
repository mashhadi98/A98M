namespace A98M.Application.Caching;

// Groups identify a collection in a module, optionally narrowed to a locale.
public readonly record struct ContentCacheGroup(string Module, string Collection, string? Culture = null);

public interface IContentCacheQuery<TResult>
{
    // Canonical key for all inputs that affect the result. The query object must be immutable.
    string CacheKey { get; }
    IReadOnlyCollection<ContentCacheGroup> Groups { get; }
}

public interface IContentCacheLoader<in TQuery, TResult> where TQuery : IContentCacheQuery<TResult>
{
    Task<TResult> LoadAsync(TQuery query, CancellationToken cancellationToken);
}

public interface IContentCacheExpiry
{
    DateTimeOffset? ExpiresAtUtc { get; }
}

public interface IContentCache
{
    Task<TResult> GetOrCreateAsync<TQuery, TResult>(TQuery query, CancellationToken cancellationToken = default)
        where TQuery : IContentCacheQuery<TResult>;

    Task<ContentCacheRefreshResult> RefreshAfterCommitAsync(IReadOnlyCollection<ContentCacheGroup> changedGroups);
}

public readonly record struct ContentCacheRefreshResult(int Refreshed, int Failed);

