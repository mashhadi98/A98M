using System.Text.Json;
using A98M.Application.Blog;
using A98M.Application.Caching;
using A98M.Application.Portfolio;
using A98M.Application.Technical;
using A98M.Infrastructure.Blog;
using A98M.Web.Blog;
using A98M.Web.Portfolio;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace A98M.Web.Controllers;

public sealed class PortfolioController(IContentCache cache, IProjectMedia media, IFileStore files,
    BlogBodyRenderer renderer, IOptions<BlogOptions> site) : Controller
{
    private string Origin => site.Value.Origin.TrimEnd('/');

    [AcceptVerbs("GET", "HEAD", Route = "/{culture:siteCulture}/projects")]
    public async Task<IActionResult> Index(string culture, int page = 1, CancellationToken ct = default)
    {
        if (!ModelState.IsValid || page < 1)
            return NotFound();

        var data = await cache.GetOrCreateAsync<ProjectsQuery, ProjectPage>(new ProjectsQuery(culture, page), ct);
        if (data.Status != 200)
            return StatusCode(data.Status);

        SetHead(culture, data.Seo!);
        return View(new ProjectArchiveModel(culture, page, data));
    }

    [AcceptVerbs("GET", "HEAD", Route = "/{culture:siteCulture}/projects/{slug}")]
    public async Task<IActionResult> Detail(string culture, string slug, CancellationToken ct)
    {
        if (slug.Length > 160)
            return NotFound();

        var normalized = ContentRoutes.NormalizeSlug(slug);
        var data = await cache.GetOrCreateAsync<ProjectsQuery, ProjectPage>(new ProjectsQuery(culture, Slug: normalized), ct);
        if (data.Status == 301)
            return RedirectPermanent(data.Redirect!);
        if (data.Status != 200)
            return StatusCode(data.Status);
        if (normalized != slug)
            return RedirectPermanent(PortfolioRoutes.Page(culture, normalized));

        var project = data.Detail!;
        SetHead(culture, data.Seo!, StructuredData(culture, project, data.Seo!.Canonical));
        var body = renderer.Render(project.Markdown, new Dictionary<Guid, BlogImage>());
        return View(new ProjectDetailModel(culture, project, body));
    }

    [AcceptVerbs("GET", "HEAD", Route = "/media/projects/{id:guid}")]
    [AcceptVerbs("GET", "HEAD", Route = "/media/projects/{id:guid}/{width:int}.webp")]
    public async Task<IActionResult> Image(Guid id, int? width, CancellationToken ct)
    {
        var key = await media.ResolveAsync(id, width, false, ct);
        if (key is null)
            return NotFound();

        try
        {
            Response.Headers.CacheControl = "public, no-cache";
            return File(files.OpenRead(key), "image/webp");
        }
        catch (FileNotFoundException)
        {
            return NotFound();
        }
    }

    private void SetHead(string culture, ProjectSeoResult seo, string? json = null)
    {
        var image = seo.SocialImage is { } source ? ProjectViewModels.ToSharedImage(source) : null;
        ViewData["BlogHead"] = new BlogHead(new BlogSeoOutput(seo.Title, seo.Description, seo.Canonical,
            seo.HreflangAlternate, seo.NoIndex, seo.SocialTitle, seo.SocialDescription, image), culture, Origin, json,
            ImagePath: (id, width) => PortfolioRoutes.Image(id, width), TranslationPath: seo.Translation);
    }

    private string StructuredData(string culture, ProjectDetail project, string canonical)
    {
        var work = new Dictionary<string, object?>
        {
            ["@context"] = "https://schema.org",
            ["@type"] = "CreativeWork",
            ["name"] = project.Card.Title,
            ["description"] = project.Card.Summary,
            ["url"] = Origin + canonical,
            ["inLanguage"] = culture,
            ["datePublished"] = BlogDates.Iso(project.CreatedUtc),
            ["dateModified"] = BlogDates.Iso(project.UpdatedUtc)
        };
        if (project.Card.Cover is { } cover)
            work["image"] = cover.Sizes.Select(size => Origin + PortfolioRoutes.Image(cover.Id, size.Width)).ToArray();

        var breadcrumbs = new Dictionary<string, object>
        {
            ["@context"] = "https://schema.org",
            ["@type"] = "BreadcrumbList",
            ["itemListElement"] = new object[]
            {
                BreadcrumbItem(1, culture == "fa" ? "پروژه‌ها" : "Projects", PortfolioRoutes.Page(culture)),
                BreadcrumbItem(2, project.Card.Title, canonical)
            }
        };
        return JsonSerializer.Serialize(new object[] { work, breadcrumbs });
    }

    private Dictionary<string, object> BreadcrumbItem(int position, string name, string path) => new()
    {
        ["@type"] = "ListItem", ["position"] = position, ["name"] = name, ["item"] = Origin + path
    };
}
