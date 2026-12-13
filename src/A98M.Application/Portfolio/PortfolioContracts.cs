using A98M.Application.Caching;
using A98M.Domain.Portfolio;

namespace A98M.Application.Portfolio;

public static class PortfolioRoutes
{
    public static string Page(string culture, string? slug = null) =>
        $"/{culture}/projects" + (slug is null ? "" : "/" + Uri.EscapeDataString(slug));

    public static string Image(Guid id, int? width = null, bool admin = false) =>
        (admin ? "/Admin/Projects/Media/" : "/media/projects/") + id.ToString("D") +
        (width is null ? "" : $"/{width}.webp");
}

public sealed record ProjectInput(Guid? Id, string Culture, string Title, string? Slug, string Summary,
    string? CategoryLabel, string Role, string Markdown, string? DemoUrl, string? GithubUrl, IReadOnlyList<string> Technologies,
    Guid? CoverId, Guid? AlternateId, ProjectSeo Seo, Guid EditToken, byte[]? Version,
    IReadOnlyDictionary<Guid, ProjectImageText> Images);
public sealed record ListingInput(string Culture, ProjectSeo Seo, Guid EditToken, byte[]? Version,
    IReadOnlyDictionary<Guid, ProjectImageText> Images);
public sealed record ProjectImageText(string? Alt, string? Caption);
public sealed record ProjectImageSize(int Width, int Height);
public sealed record ProjectImage(Guid Id, string Alt, string? Caption, IReadOnlyList<ProjectImageSize> Sizes);
public sealed record ProjectChoice(Guid Id, string Culture, string Title);
public sealed record ProjectList(int Page, int Total, IReadOnlyList<Project> Items);
public sealed record ProjectOrder(string Culture, IReadOnlyList<ProjectChoice> All, IReadOnlyList<Guid> Featured,
    string ListVersion, string FeaturedVersion);
public sealed record ProjectChange(Guid? Id, bool CacheRefreshFailed);

public sealed class ProjectValidationException(string field, string message) : Exception(message)
{
    public string Field { get; } = field;
}

public interface IProjectAdministration
{
    Task<ProjectList> ListAsync(string? culture, string? search, int page, CancellationToken ct);
    Task<Project?> FindAsync(Guid id, CancellationToken ct);
    Task<ProjectListing?> FindListingAsync(string culture, CancellationToken ct);
    Task<IReadOnlyList<ProjectChoice>> ChoicesAsync(CancellationToken ct);
    Task<IReadOnlyList<string>> TechnologyNamesAsync(CancellationToken ct);
    Task<ProjectOrder> OrderAsync(string culture, CancellationToken ct);
    Task<ProjectChange> SaveAsync(ProjectInput input, CancellationToken ct);
    Task<ProjectChange> SaveListingAsync(ListingInput input, CancellationToken ct);
    Task<ProjectChange> DeleteAsync(Guid id, byte[] version, CancellationToken ct);
    Task<ProjectChange> SaveOrderAsync(string culture, IReadOnlyList<Guid> ids, string version, bool featured,
        CancellationToken ct);
}

public interface IProjectMedia
{
    Task<IReadOnlyList<ProjectImage>> ListAsync(Guid? owner, Guid editToken, CancellationToken ct);
    Task<ProjectImage> UploadAsync(Guid editToken, Stream content, CancellationToken ct);
    Task<string?> ResolveAsync(Guid id, int? width, bool allowPrivate, CancellationToken ct);
}

public static class PortfolioCache
{
    // Alternates and sitemap can depend on both languages.
    public static IReadOnlyCollection<ContentCacheGroup> Groups { get; } = [new("Portfolio", "public")];
}

public sealed record ProjectsQuery(string Culture, int Page = 1, string? Slug = null) : IContentCacheQuery<ProjectPage>
{
    public string CacheKey => $"{Culture}:{Page}:{Slug}";
    public IReadOnlyCollection<ContentCacheGroup> Groups => PortfolioCache.Groups;
}

public sealed record FeaturedProjectsQuery(string Culture) : IContentCacheQuery<FeaturedProjectsResult>
{
    public string CacheKey => Culture;
    public IReadOnlyCollection<ContentCacheGroup> Groups => PortfolioCache.Groups;
}

public sealed record ProjectSitemapQuery : IContentCacheQuery<ProjectSitemap>
{
    public string CacheKey => "sitemap";
    public IReadOnlyCollection<ContentCacheGroup> Groups => PortfolioCache.Groups;
}

public sealed record ProjectCard(string Slug, string Title, string Summary, string? CategoryLabel,
    IReadOnlyList<string> Technologies, ProjectImage? Cover);
public sealed record ProjectDetail(ProjectCard Card, string Role, string Markdown, string? DemoUrl, string? GithubUrl,
    DateTimeOffset CreatedUtc, DateTimeOffset UpdatedUtc);
public sealed record FeaturedProjectsResult(IReadOnlyList<ProjectCard> Items);
public sealed record ProjectSeoResult(string Title, string Description, string SocialTitle, string SocialDescription,
    string Canonical, string? HreflangAlternate, string? Translation, bool NoIndex, ProjectImage? SocialImage);
public sealed record ProjectPage(int Status, ProjectSeoResult? Seo = null, string? Redirect = null,
    ProjectDetail? Detail = null, IReadOnlyList<ProjectCard>? Items = null, int Total = 0);
public sealed record ProjectSitemapEntry(string Path, DateTimeOffset? LastModified = null);
public sealed record ProjectSitemap(IReadOnlyList<ProjectSitemapEntry> Items);
