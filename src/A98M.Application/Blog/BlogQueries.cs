using System.Text;
using System.Text.RegularExpressions;
using A98M.Application.Caching;
using A98M.Domain.Blog;

namespace A98M.Application.Blog;

public static partial class BlogRoutes
{
    public static bool IsCulture(string culture) => culture is "fa" or "en";
    public static string OtherCulture(string culture) => culture == "fa" ? "en" : "fa";
    public static string NormalizeSlug(string input)
    {
        var normalized = input.Normalize(NormalizationForm.FormKC).ToLowerInvariant().Replace('ي', 'ی').Replace('ك', 'ک');
        return SlugSeparator().Replace(normalized, "-").Trim('-');
    }

    [GeneratedRegex(@"[^\p{L}\p{M}\p{Nd}]+", RegexOptions.CultureInvariant)]
    private static partial Regex SlugSeparator();

    public static string Page(string culture, BlogKind kind = BlogKind.Landing, string? slug = null) =>
        kind switch
        {
            BlogKind.Article => $"/{culture}/blog/{Uri.EscapeDataString(slug!)}",
            BlogKind.Category => $"/{culture}/blog/category/{Uri.EscapeDataString(slug!)}",
            BlogKind.Tag => $"/{culture}/blog/tag/{Uri.EscapeDataString(slug!)}",
            _ => $"/{culture}/blog"
        };

    public static string Image(Guid id, int? width = null, bool admin = false) =>
        (admin ? "/Admin/Blog/Media/" : "/media/blog/") + id.ToString("D") +
        (width is null ? "" : $"/{width}.webp");
}

public sealed record BlogQuery(string Culture, BlogKind Kind, string? Slug = null, int Page = 1,
    string? Search = null, string? Category = null, string? Tag = null, string Sort = "newest")
    : IContentCacheQuery<BlogPage>
{
    public string CacheKey => System.Text.Json.JsonSerializer.Serialize(new
    {
        Culture, Kind, Slug, Page, Search, Category, Tag, Sort
    });
    public IReadOnlyCollection<ContentCacheGroup> Groups => BlogCache.Groups;
    public bool Filtered => Search is not null || Category is not null || Tag is not null || Sort != "newest";
}

public sealed record BlogSitemapQuery : IContentCacheQuery<BlogSitemap>
{
    public string CacheKey => "sitemap";
    public IReadOnlyCollection<ContentCacheGroup> Groups => BlogCache.Groups;
}

public static class BlogCache
{
    // Alternates and sitemap consume both languages.
    public static IReadOnlyCollection<ContentCacheGroup> Groups { get; } = [new("Blog", "public")];
}

public sealed record BlogCard(Guid Id, string Slug, string Title, string Summary, DateTimeOffset Date,
    string Category, string CategorySlug, IReadOnlyList<BlogTagLink> Tags, BlogImage? Cover);
public sealed record BlogTagLink(string Name, string Slug);
public sealed record BlogSeoOutput(string Title, string Description, string CanonicalPath, string? AlternatePath,
    bool NoIndex, string SocialTitle, string SocialDescription, BlogImage? Image);
public sealed record BlogArticlePage(BlogCard Article, string Markdown, DateTimeOffset Modified,
    IReadOnlyDictionary<Guid, BlogImage> Images, IReadOnlyList<BlogCard> Related);
public sealed record BlogPage(int StatusCode, DateTimeOffset? ExpiresAtUtc, string? Redirect = null,
    BlogSeoOutput? Seo = null, BlogArticlePage? Detail = null, IReadOnlyList<BlogCard>? Items = null,
    int Total = 0, string? Heading = null, IReadOnlyList<BlogTagLink>? Categories = null,
    IReadOnlyList<BlogTagLink>? Tags = null) : IContentCacheExpiry;
public sealed record SitemapItem(string Path, DateTimeOffset? LastModified = null);
public sealed record BlogSitemap(IReadOnlyList<SitemapItem> Items, DateTimeOffset? ExpiresAtUtc) : IContentCacheExpiry;

public interface IBlogPublicData
{
    Task<IReadOnlyDictionary<Guid, long>> ReadViewsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct);
    Task<long?> CountViewAsync(Guid id, CancellationToken ct);
}
