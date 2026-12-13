using System.Text;
using System.Text.Json;
using System.Xml.Linq;
using A98M.Application.Blog;
using A98M.Application.Caching;
using A98M.Application.Portfolio;
using A98M.Application.Technical;
using A98M.Domain.Blog;
using A98M.Infrastructure.Blog;
using A98M.Web.Blog;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace A98M.Web.Controllers;

public sealed class BlogController(IContentCache cache, IBlogPublicData publicData,
    IContentCacheLoader<BlogQuery, BlogPage> liveReader, IBlogMedia media, IFileStore files, BlogBodyRenderer renderer,
    IOptions<BlogOptions> options) : Controller
{
    private string Origin => options.Value.Origin.TrimEnd('/');

    [AcceptVerbs("GET", "HEAD", Route = "/{culture:siteCulture}/blog")]
    public Task<IActionResult> Index(string culture, int page = 1, string? q = null, string? category = null,
        string? tag = null, string? sort = null, CancellationToken ct = default) =>
        ArchiveAsync(culture, BlogKind.Landing, null, page, q, category, tag, sort, ct);

    [AcceptVerbs("GET", "HEAD", Route = "/{culture:siteCulture}/blog/category/{slug}")]
    public Task<IActionResult> Category(string culture, string slug, int page = 1, string? q = null,
        string? tag = null, string? sort = null, CancellationToken ct = default) =>
        ArchiveAsync(culture, BlogKind.Category, slug, page, q, null, tag, sort, ct);

    [AcceptVerbs("GET", "HEAD", Route = "/{culture:siteCulture}/blog/tag/{slug}")]
    public Task<IActionResult> Tag(string culture, string slug, int page = 1, string? q = null,
        string? category = null, string? sort = null, CancellationToken ct = default) =>
        ArchiveAsync(culture, BlogKind.Tag, slug, page, q, category, null, sort, ct);

    [AcceptVerbs("GET", "HEAD", Route = "/{culture:siteCulture}/blog/{slug}")]
    public async Task<IActionResult> Detail(string culture, string slug, CancellationToken ct)
    {
        if (slug.Length > 160)
            return NotFound();
        var normalized = BlogRoutes.NormalizeSlug(slug);
        var page = await cache.GetOrCreateAsync<BlogQuery, BlogPage>(new BlogQuery(culture, BlogKind.Article, normalized), ct);
        if (page.StatusCode != 200)
            return PublicResult(page);
        if (normalized != slug)
            return RedirectPermanent(BlogRoutes.Page(culture, BlogKind.Article, normalized));

        var article = page.Detail!;
        var views = HttpMethods.IsHead(Request.Method)
            ? (await publicData.ReadViewsAsync([article.Article.Id], ct)).GetValueOrDefault(article.Article.Id)
            : await publicData.CountViewAsync(article.Article.Id, ct);
        if (views is null)
            return NotFound();

        var body = renderer.Render(article.Markdown, article.Images);
        var route = BlogRoutes.Page(culture, BlogKind.Article, article.Article.Slug);
        var breadcrumbs = Breadcrumbs(
            (culture == "fa" ? "بلاگ" : "Blog", BlogRoutes.Page(culture)),
            (article.Article.Category, BlogRoutes.Page(culture, BlogKind.Category, article.Article.CategorySlug)),
            (article.Article.Title, route));
        var articleData = new Dictionary<string, object?>
        {
            ["@context"] = "https://schema.org",
            ["@type"] = "BlogPosting",
            ["headline"] = article.Article.Title,
            ["description"] = article.Article.Summary,
            ["inLanguage"] = culture,
            ["mainEntityOfPage"] = Origin + page.Seo!.CanonicalPath,
            ["datePublished"] = BlogDates.Iso(article.Article.Date),
            ["dateModified"] = BlogDates.Iso(article.Modified)
        };
        if (article.Article.Cover is { } cover)
            articleData["image"] = cover.Sizes.Select(x => Origin + BlogRoutes.Image(cover.Id, x.Width)).ToArray();

        ViewData["BlogHead"] = new BlogHead(page.Seo!, culture, Origin, JsonSerializer.Serialize(new object[]
        {
            articleData, breadcrumbs
        }), BlogDates.Iso(article.Article.Date), BlogDates.Iso(article.Modified));
        return View(new BlogDetailModel(culture, article, body, views.Value, page.Categories ?? []));
    }

    [AcceptVerbs("GET", "HEAD", Route = "/sitemap.xml")]
    public async Task<IActionResult> Sitemap(CancellationToken ct)
    {
        var map = await cache.GetOrCreateAsync<BlogSitemapQuery, BlogSitemap>(new(), ct);
        var projects = await cache.GetOrCreateAsync<ProjectSitemapQuery, ProjectSitemap>(new(), ct);
        var items = map.Items.Concat(projects.Items.Select(x => new SitemapItem(x.Path, x.LastModified)))
            .OrderBy(x => x.Path, StringComparer.Ordinal);
        XNamespace ns = "http://www.sitemaps.org/schemas/sitemap/0.9";
        var root = new XElement(ns + "urlset", items.Select(item => new XElement(ns + "url",
            new XElement(ns + "loc", Origin + item.Path),
            item.LastModified is { } date ? new XElement(ns + "lastmod", BlogDates.Iso(date)) : null)));
        return Content(root.ToString(SaveOptions.DisableFormatting), "application/xml; charset=utf-8");
    }

    [AcceptVerbs("GET", "HEAD", Route = "/robots.txt")]
    public IActionResult Robots() => Content($"User-agent: *\nAllow: /\nSitemap: {Origin}/sitemap.xml\n",
        "text/plain; charset=utf-8");

    [AcceptVerbs("GET", "HEAD", Route = "/media/blog/{id:guid}")]
    [AcceptVerbs("GET", "HEAD", Route = "/media/blog/{id:guid}/{width:int}.webp")]
    public async Task<IActionResult> Image(Guid id, int? width, CancellationToken ct)
    {
        var image = await media.ResolveAsync(id, width, false, ct);
        if (image is null)
            return NotFound();
        try
        {
            Response.Headers.CacheControl = "public, no-cache";
            return File(files.OpenRead(image.Key), "image/webp");
        }
        catch (FileNotFoundException)
        {
            return NotFound();
        }
    }

    private async Task<IActionResult> ArchiveAsync(string culture, BlogKind kind, string? slug, int number, string? q,
        string? category, string? tag, string? sort, CancellationToken ct)
    {
        if (!ModelState.IsValid || number < 1 || slug?.Length > 160 || q?.Length > 120 ||
            category?.Length > 160 || tag?.Length > 160)
            return NotFound();

        var normalized = slug is null ? null : BlogRoutes.NormalizeSlug(slug);
        var query = new BlogQuery(culture, kind, normalized, number, NormalizeSearch(q), OptionalSlug(category),
            OptionalSlug(tag), sort is "oldest" or "most-viewed" ? sort : "newest");
        var page = query.Sort == "most-viewed"
            ? await liveReader.LoadAsync(query, ct)
            : await cache.GetOrCreateAsync<BlogQuery, BlogPage>(query, ct);
        if (page.StatusCode != 200)
            return PublicResult(page);
        if (normalized != slug)
            return RedirectPermanent(BlogRoutes.Page(culture, kind, normalized) + Request.QueryString);

        var seo = page.Seo!;
        var json = kind != BlogKind.Landing
            ? JsonSerializer.Serialize(Breadcrumbs((culture == "fa" ? "بلاگ" : "Blog", BlogRoutes.Page(culture)),
                (page.Heading!, BlogRoutes.Page(culture, kind, normalized)))) : null;
        ViewData["BlogHead"] = new BlogHead(seo, culture, Origin, json);
        var ids = page.Items!.Select(x => x.Id).ToArray();
        return View("Archive", new BlogArchiveModel(query, page, await publicData.ReadViewsAsync(ids, ct)));
    }

    private IActionResult PublicResult(BlogPage page) => page.StatusCode == 301
        ? RedirectPermanent(page.Redirect!) : StatusCode(page.StatusCode);

    private Dictionary<string, object> Breadcrumbs(params (string Name, string Path)[] items) => new()
    {
        ["@context"] = "https://schema.org",
        ["@type"] = "BreadcrumbList",
        ["itemListElement"] = items.Select((item, index) => new Dictionary<string, object>
        {
            ["@type"] = "ListItem", ["position"] = index + 1, ["name"] = item.Name, ["item"] = Origin + item.Path
        }).ToArray()
    };

    private static string? NormalizeSearch(string? value) => string.IsNullOrWhiteSpace(value)
        ? null : value.Trim().Normalize(NormalizationForm.FormKC);

    private static string? OptionalSlug(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : BlogRoutes.NormalizeSlug(value);
}
