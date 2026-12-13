using System.Collections.Concurrent;
using A98M.Application.Caching;
using A98M.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace A98M.Integration.Tests;

public sealed class ContentCacheTests
{
    private static readonly ContentCacheGroup Persian = new("test", "public-items", "fa");
    private static readonly ContentCacheGroup English = new("test", "public-items", "en");

    [Fact]
    public async Task RefreshesEveryCachedVariantForChangedCulture()
    {
        await using var fixture = Create();
        TestQuery[] changed = [new(Persian, "detail"), new(Persian, "search:p=3"), new(Persian, "search:p=5")];
        var unchanged = new TestQuery(English, "search:p=3");
        foreach (var query in changed.Append(unchanged))
            Assert.Equal(1, await fixture.ReadAsync(query));

        Assert.Equal(1, await fixture.ReadAsync(changed[0]));
        Assert.Equal(4, fixture.Store.Loads);
        fixture.Store.Write(Persian, 2);

        var refresh = await fixture.Cache.RefreshAfterCommitAsync([Persian]);

        Assert.Equal(new ContentCacheRefreshResult(3, 0), refresh);
        foreach (var query in changed)
            Assert.Equal(2, await fixture.ReadAsync(query));

        Assert.Equal(1, await fixture.ReadAsync(unchanged));
        Assert.Equal(7, fixture.Store.Loads);
    }

    [Fact]
    public async Task UsesConfiguredAbsoluteExpiration()
    {
        await using var fixture = Create("00:00:00.400");
        var query = new TestQuery(Persian, "expiry");
        Assert.Equal(1, await fixture.ReadAsync(query));
        fixture.Store.Write(Persian, 2);
        Assert.Equal(1, await fixture.ReadAsync(query));

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        while (await fixture.ReadAsync(query) == 1)
            await Task.Delay(20, timeout.Token);

        Assert.Equal(2, fixture.Store.Loads);
    }

    [Fact]
    public async Task AnInFlightReadCannotRepopulateAnInvalidatedEntry()
    {
        await using var fixture = Create();
        var query = new TestQuery(Persian, "cold");
        var pause = new Pause();
        fixture.Store.OnNextLoad = pause.WaitAsync;
        var oldRead = fixture.ReadAsync(query);
        await pause.Started.Task.WaitAsync(TimeSpan.FromSeconds(5));

        try
        {
            fixture.Store.Write(Persian, 2);
            await fixture.Cache.RefreshAfterCommitAsync([Persian]);
            Assert.Equal(2, await fixture.ReadAsync(query));
        }
        finally
        {
            pause.Release.TrySetResult();
        }

        Assert.Equal(1, await oldRead);
        Assert.Equal(2, await fixture.ReadAsync(query));
    }

    [Fact]
    public async Task ASecondWriteRefreshesKeysAlreadyBeingRefreshed()
    {
        await using var fixture = Create();
        var query = new TestQuery(Persian, "detail");
        Assert.Equal(1, await fixture.ReadAsync(query));
        fixture.Store.Write(Persian, 2);
        var pause = new Pause();
        fixture.Store.OnNextLoad = pause.WaitAsync;
        var firstRefresh = fixture.Cache.RefreshAfterCommitAsync([Persian]);
        await pause.Started.Task.WaitAsync(TimeSpan.FromSeconds(5));

        try
        {
            fixture.Store.Write(Persian, 3);
            Assert.Equal(new ContentCacheRefreshResult(1, 0),
                await fixture.Cache.RefreshAfterCommitAsync([Persian]));
        }
        finally
        {
            pause.Release.TrySetResult();
        }

        await firstRefresh;
        Assert.Equal(3, await fixture.ReadAsync(query));
        Assert.Equal(3, fixture.Store.Loads);
    }

    [Fact]
    public async Task AFailedRefreshLeavesTheKeyColdForRetry()
    {
        await using var fixture = Create();
        var query = new TestQuery(Persian, "detail");
        Assert.Equal(1, await fixture.ReadAsync(query));
        fixture.Store.Write(Persian, 2);
        fixture.Store.OnNextLoad = () => throw new InvalidOperationException("Test read failure.");

        Assert.Equal(new ContentCacheRefreshResult(0, 1),
            await fixture.Cache.RefreshAfterCommitAsync([Persian]));
        Assert.Equal(2, await fixture.ReadAsync(query));
        Assert.Equal(3, fixture.Store.Loads);
    }

    private static CacheHarness Create(string ttl = "00:05:00")
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddA98MTechnicalServices(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["ContentCache:DefaultTtl"] = ttl }).Build(), _ => Path.GetTempPath());
        services.AddSingleton<QueryStore>();
        services.AddScoped<IContentCacheLoader<TestQuery, int>, QueryLoader>();
        return new CacheHarness(services.BuildServiceProvider());
    }

    private sealed class CacheHarness(ServiceProvider services) : IAsyncDisposable
    {
        public QueryStore Store => services.GetRequiredService<QueryStore>();
        public IContentCache Cache => services.GetRequiredService<IContentCache>();
        public Task<int> ReadAsync(TestQuery query) => Cache.GetOrCreateAsync<TestQuery, int>(query);
        public ValueTask DisposeAsync() => services.DisposeAsync();
    }

    private sealed record TestQuery(ContentCacheGroup Group, string Variant) : IContentCacheQuery<int>
    {
        public string CacheKey => $"{Group.Culture}:{Variant}";
        public IReadOnlyCollection<ContentCacheGroup> Groups => [Group];
    }

    private sealed class QueryStore
    {
        private readonly ConcurrentDictionary<ContentCacheGroup, int> _versions = new();
        private int _loads;

        public Func<Task>? OnNextLoad;
        public int Loads => Volatile.Read(ref _loads);

        public void Write(ContentCacheGroup group, int revision) => _versions[group] = revision;

        public async Task<int> ReadAsync(ContentCacheGroup group)
        {
            Interlocked.Increment(ref _loads);
            var revision = _versions.GetValueOrDefault(group, 1);
            var next = Interlocked.Exchange(ref OnNextLoad, null);
            if (next is not null)
                await next();

            return revision;
        }
    }

    private sealed class QueryLoader(QueryStore store) : IContentCacheLoader<TestQuery, int>
    {
        public Task<int> LoadAsync(TestQuery query, CancellationToken cancellationToken) => store.ReadAsync(query.Group);
    }

    private sealed class Pause
    {
        public TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public async Task WaitAsync()
        {
            Started.SetResult();
            await Release.Task.WaitAsync(TimeSpan.FromSeconds(10));
        }
    }
}

