using A98M.Application.Caching;
using A98M.Application.Portfolio;
using A98M.Application.Technical;
using A98M.Domain.Portfolio;
using Microsoft.EntityFrameworkCore;

namespace A98M.Infrastructure.Portfolio;

internal sealed class PortfolioReader(PortfolioContext db) : IContentCacheLoader<ProjectsQuery, ProjectPage>,
    IContentCacheLoader<FeaturedProjectsQuery, FeaturedProjectsResult>, IContentCacheLoader<ProjectSitemapQuery, ProjectSitemap>
{
    public async Task<ProjectPage> LoadAsync(ProjectsQuery query, CancellationToken ct)
    {
        if (query.Slug is null)
            return await ListAsync(query, ct);

        var route = await db.Urls.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Culture == query.Culture && x.Slug == query.Slug, ct);
        if (route is null)
            return new ProjectPage(404);
        if (route.ProjectId is null)
            return new ProjectPage(410);

        var project = await Rich(db.Projects.AsNoTracking()).SingleOrDefaultAsync(x => x.Id == route.ProjectId, ct);
        if (project is null)
            return new ProjectPage(404);
        var path = PortfolioRoutes.Page(project.Culture, project.Slug);
        if (!route.Current)
            return new ProjectPage(301, Redirect: path);

        var images = await ImagesAsync([project.CoverId], project.Seo.SocialImageId, ct);
        var card = Card(project, images, limitTechnology: false);
        var alternate = project.AlternateId is { } otherId
            ? await db.Projects.AsNoTracking().Where(x => x.Id == otherId && x.AlternateId == project.Id &&
                x.Culture != project.Culture).Select(x => new { x.Slug, x.Culture, x.Seo }).SingleOrDefaultAsync(ct)
            : null;
        var translation = alternate is null ? null : PortfolioRoutes.Page(alternate.Culture, alternate.Slug);
        var hreflang = alternate is not null && !alternate.Seo.NoIndex && !project.Seo.NoIndex ? translation : null;
        var seo = Seo(project.Seo, project.Title, project.Summary, path, hreflang, translation, false,
            Image(images, project.Seo.SocialImageId) ?? card.Cover);
        var detail = new ProjectDetail(card, project.Role, project.Markdown, project.DemoUrl, project.GithubUrl,
            project.CreatedUtc, project.UpdatedUtc);
        return new ProjectPage(200, Seo: seo, Detail: detail);
    }

    public async Task<FeaturedProjectsResult> LoadAsync(FeaturedProjectsQuery query, CancellationToken ct)
    {
        var ids = await db.Featured.AsNoTracking().Where(x => x.Culture == query.Culture)
            .OrderBy(x => x.Position).Select(x => x.ProjectId).ToArrayAsync(ct);
        var projects = await Rich(db.Projects.AsNoTracking().Where(x => ids.Contains(x.Id)))
            .ToDictionaryAsync(x => x.Id, ct);
        var images = await ImagesAsync(projects.Values.Select(x => x.CoverId), null, ct);
        return new FeaturedProjectsResult(ids.Where(projects.ContainsKey)
            .Select(id => Card(projects[id], images, limitTechnology: true)).ToArray());
    }

    public async Task<ProjectSitemap> LoadAsync(ProjectSitemapQuery query, CancellationToken ct)
    {
        var rows = await db.Projects.AsNoTracking().Select(x => new { x.Culture, x.Slug, x.UpdatedUtc, x.Seo })
            .ToListAsync(ct);
        var listings = await db.Listings.AsNoTracking().ToListAsync(ct);
        var entries = rows.Where(x => !x.Seo.NoIndex)
            .Select(x => new ProjectSitemapEntry(PortfolioRoutes.Page(x.Culture, x.Slug), x.UpdatedUtc)).ToList();
        entries.AddRange(rows.Select(x => x.Culture).Distinct()
            .Where(culture => listings.SingleOrDefault(x => x.Culture == culture)?.Seo.NoIndex != true)
            .Select(culture => new ProjectSitemapEntry(PortfolioRoutes.Page(culture))));
        return new ProjectSitemap(entries.OrderBy(x => x.Path, StringComparer.Ordinal).ToArray());
    }

    private async Task<ProjectPage> ListAsync(ProjectsQuery query, CancellationToken ct)
    {
        const int pageSize = 9;
        var matches = db.Projects.AsNoTracking().Where(x => x.Culture == query.Culture);
        var total = await matches.CountAsync(ct);
        if (query.Page < 1 || (query.Page > 1 && (query.Page - 1L) * pageSize >= total))
            return new ProjectPage(404);

        var projects = await Rich(matches.OrderBy(x => x.SortOrder).ThenBy(x => x.Id)
            .Skip((query.Page - 1) * pageSize).Take(pageSize)).ToListAsync(ct);
        var settings = (await db.Listings.AsNoTracking().SingleOrDefaultAsync(x => x.Culture == query.Culture, ct))?.Seo
            ?? new ProjectSeo();
        var images = await ImagesAsync(projects.Select(x => x.CoverId), settings.SocialImageId, ct);
        var otherCulture = ContentRoutes.OtherCulture(query.Culture);
        string? alt = null;
        if (query.Page == 1 && total > 0 && !settings.NoIndex && await db.Projects.AnyAsync(x => x.Culture == otherCulture, ct))
        {
            var other = await db.Listings.AsNoTracking().SingleOrDefaultAsync(x => x.Culture == otherCulture, ct);
            if (other?.Seo.NoIndex != true)
                alt = PortfolioRoutes.Page(otherCulture);
        }

        var path = PortfolioRoutes.Page(query.Culture) + (query.Page == 1 ? "" : $"?page={query.Page}");
        var title = query.Culture == "fa" ? "پروژه‌ها" : "Projects";
        var description = query.Culture == "fa" ? "مطالعه‌های موردی پروژه‌های نرم‌افزاری" : "Software project case studies";
        var seo = Seo(settings, title, description, path, alt, PortfolioRoutes.Page(otherCulture), total == 0,
            Image(images, settings.SocialImageId));
        if (query.Page > 1)
            seo = seo with { Title = seo.Title + (query.Culture == "fa" ? " — صفحهٔ " : " — Page ") + query.Page };
        return new ProjectPage(200, seo, Items: projects.Select(x => Card(x, images, limitTechnology: true)).ToArray(),
            Total: total);
    }

    private async Task<Dictionary<Guid, ProjectImage>> ImagesAsync(IEnumerable<Guid> coverIds, Guid? socialId,
        CancellationToken ct)
    {
        var ids = coverIds.Append(socialId ?? Guid.Empty).Where(x => x != Guid.Empty).Distinct().ToArray();
        if (ids.Length == 0)
            return [];
        var images = await db.Media.AsNoTracking()
            .Where(x => ids.Contains(x.Id) && x.HomepageCulture == null && x.RetiredUtc == null).ToListAsync(ct);
        return images.ToDictionary(x => x.Id, ProjectMediaService.Describe);
    }

    private static IQueryable<Project> Rich(IQueryable<Project> projects) =>
        projects.Include(x => x.Technologies).ThenInclude(x => x.Technology);

    private static ProjectCard Card(Project project, Dictionary<Guid, ProjectImage> images, bool limitTechnology)
    {
        var technology = project.Technologies.OrderBy(x => x.Position).Select(x => x.Technology.Name);
        return new ProjectCard(project.Slug, project.Title, project.Summary, project.CategoryLabel,
            (limitTechnology ? technology.Take(3) : technology).ToArray(), Image(images, project.CoverId));
    }

    private static ProjectImage? Image(Dictionary<Guid, ProjectImage> images, Guid? id) =>
        id is { } key ? images.GetValueOrDefault(key) : null;

    private static ProjectSeoResult Seo(ProjectSeo settings, string title, string description, string canonical,
        string? hreflang, string? translation, bool forceNoIndex, ProjectImage? socialImage) =>
        new(settings.Title ?? title, settings.Description ?? description,
            settings.SocialTitle ?? settings.Title ?? title, settings.SocialDescription ?? settings.Description ??
            description, canonical, hreflang, translation, forceNoIndex || settings.NoIndex, socialImage);
}
