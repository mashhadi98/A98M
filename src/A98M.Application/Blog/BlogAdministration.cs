using A98M.Domain.Blog;

namespace A98M.Application.Blog;

public sealed record ImageText(string? Alt, string? Caption);
public sealed record ArticleInput(Guid? Id, string Culture, string Title, string? Slug, string Summary, string Markdown,
    Guid CategoryId, Guid[] Tags, Guid? CoverId, Guid? AlternateId, string? CanonicalUrl, BlogSeo Seo, bool NoIndex,
    DateTimeOffset? PublishAtUtc, Guid EditToken, byte[]? Version, IReadOnlyDictionary<Guid, ImageText> Images);
public sealed record TermInput(Guid? Id, BlogKind Kind, string Culture, string Name, string? Slug, Guid? AlternateId,
    BlogSeo Seo, bool NoIndex, Guid EditToken, byte[]? Version, IReadOnlyDictionary<Guid, ImageText> Images);
public sealed record LandingInput(string Culture, BlogSeo Seo, bool NoIndex, Guid EditToken, byte[]? Version,
    IReadOnlyDictionary<Guid, ImageText> Images);
public sealed record AdminArticles(IReadOnlyList<BlogArticle> Items, int Page, int Total);
public sealed record BlogChoice(Guid Id, string Culture, string Label);
public sealed record BlogImage(Guid Id, string Alt, string? Caption, IReadOnlyList<BlogImageSize> Sizes);
public sealed record BlogImageSize(int Width, int Height);
public sealed record BlogImageFile(string Key, int Width);
public sealed record BlogChange(Guid? Id, bool CacheRefreshFailed);

public sealed class BlogValidationException(string field, string message) : Exception(message)
{
    public string Field { get; } = field;
}

public interface IBlogAdministration
{
    Task<AdminArticles> ListArticlesAsync(string? culture, string? search, string? status, int page, CancellationToken ct);
    Task<BlogArticle?> FindArticleAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<BlogTerm>> ListTermsAsync(BlogKind kind, CancellationToken ct);
    Task<IReadOnlyList<BlogChoice>> ArticleChoicesAsync(CancellationToken ct);
    Task<BlogLanding?> FindLandingAsync(string culture, CancellationToken ct);
    Task<IReadOnlyList<BlogImage>> ListImagesAsync(Guid? owner, Guid editToken, CancellationToken ct);
    Task<BlogChange> SaveArticleAsync(ArticleInput input, CancellationToken ct);
    Task<BlogChange> SaveTermAsync(TermInput input, CancellationToken ct);
    Task<BlogChange> SaveLandingAsync(LandingInput input, CancellationToken ct);
    Task<BlogChange> ChangeArticleAsync(Guid id, byte[] version, string operation, CancellationToken ct);
    Task<BlogChange> DeleteTermAsync(Guid id, BlogKind kind, byte[] version, CancellationToken ct);
}

public interface IBlogMedia
{
    Task<BlogImage> UploadAsync(Guid editToken, Stream content, CancellationToken ct);
    Task<BlogImageFile?> ResolveAsync(Guid id, int? width, bool allowPrivate, CancellationToken ct);
}
