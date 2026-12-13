using System.Security.Cryptography;
using System.Text;
using A98M.Application.Caching;
using A98M.Application.Portfolio;
using A98M.Application.Technical;
using A98M.Domain.Portfolio;
using Markdig;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using Microsoft.EntityFrameworkCore;

namespace A98M.Infrastructure.Portfolio;

internal sealed class ProjectAdministration(
    PortfolioContext db, ProjectMediaService media, TimeProvider clock, IContentCache cache) : IProjectAdministration
{
    private const int PageSize = 20;
    private static readonly MarkdownPipeline MarkdownPipeline = new MarkdownPipelineBuilder().DisableHtml().UsePipeTables().Build();

    public async Task<ProjectList> ListAsync(string? culture, string? search, int page, CancellationToken ct)
    {
        var query = db.Projects.AsNoTracking().AsQueryable();
        if (culture is "fa" or "en")
            query = query.Where(x => x.Culture == culture);
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(x => x.Title.Contains(search) || x.Summary.Contains(search));
        var total = await query.CountAsync(ct);
        page = Math.Clamp(page, 1, Math.Max(1, (int)Math.Ceiling(total / (double)PageSize)));
        var projects = await query.OrderBy(x => x.Culture).ThenBy(x => x.SortOrder).ThenBy(x => x.Id)
            .Skip((page - 1) * PageSize).Take(PageSize).ToListAsync(ct);
        return new ProjectList(page, total, projects);
    }

    public Task<Project?> FindAsync(Guid id, CancellationToken ct) => db.Projects.AsNoTracking()
        .Include(x => x.Technologies).ThenInclude(x => x.Technology).SingleOrDefaultAsync(x => x.Id == id, ct);

    public Task<ProjectListing?> FindListingAsync(string culture, CancellationToken ct) =>
        db.Listings.AsNoTracking().SingleOrDefaultAsync(x => x.Culture == culture, ct);

    public async Task<IReadOnlyList<ProjectChoice>> ChoicesAsync(CancellationToken ct) =>
        await db.Projects.AsNoTracking().OrderBy(x => x.Title).ThenBy(x => x.Id)
            .Select(x => new ProjectChoice(x.Id, x.Culture, x.Title)).ToListAsync(ct);

    public async Task<IReadOnlyList<string>> TechnologyNamesAsync(CancellationToken ct) =>
        await db.Technologies.AsNoTracking().OrderBy(x => x.Name).Select(x => x.Name).ToListAsync(ct);

    public async Task<ProjectOrder> OrderAsync(string culture, CancellationToken ct)
    {
        ValidateCulture(culture);
        var all = await OrderedProjects(culture).Select(x => new ProjectChoice(x.Id, x.Culture, x.Title)).ToListAsync(ct);
        var selected = await FeaturedIdsAsync(culture, ct);
        return new ProjectOrder(culture, all, selected, Token(all.Select(x => x.Id)), Token(selected));
    }

    public Task<ProjectChange> SaveAsync(ProjectInput input, CancellationToken ct) => WriteAsync(async () =>
    {
        ValidateCulture(input.Culture);
        var now = clock.GetUtcNow();
        var project = input.Id is { } id
            ? await db.Projects.Include(x => x.Technologies).SingleOrDefaultAsync(x => x.Id == id, ct)
            : null;
        if (input.Id is null)
        {
            var lastOrder = await db.Projects.Where(x => x.Culture == input.Culture)
                .MaxAsync(x => (int?)x.SortOrder, ct) ?? -1;
            project = new Project { Id = Guid.NewGuid(), Culture = input.Culture, CreatedUtc = now, SortOrder = lastOrder + 1 };
            db.Projects.Add(project);
        }
        else
        {
            if (project is null)
                throw Missing();
            CheckVersion(project.Version, input.Version);
        }

        if (project.Culture != input.Culture)
            throw new ProjectValidationException("Culture", "The language of a published project cannot be changed.");
        project.Title = Required(input.Title, "Title", 220);
        var slug = ContentRoutes.NormalizeSlug(string.IsNullOrWhiteSpace(input.Slug) ? project.Title : input.Slug);
        if (slug.Length is 0 or > 160)
            throw new ProjectValidationException("Slug", "Enter a slug between 1 and 160 characters.");
        project.Summary = Required(input.Summary, "Summary", 500);
        project.CategoryLabel = Optional(input.CategoryLabel, "CategoryLabel", 160);
        project.Role = Required(input.Role, "Role", 160);
        project.Markdown = ValidateMarkdown(input.Markdown);
        project.DemoUrl = CleanUrl(input.DemoUrl, "DemoUrl");
        project.GithubUrl = CleanUrl(input.GithubUrl, "GithubUrl");
        project.Seo = CleanSeo(input.Seo);
        if (input.CoverId is not { } coverId)
            throw new ProjectValidationException("CoverId", "Choose a cover image with alternative text.");
        project.CoverId = coverId;
        HashSet<Guid> imageIds = [coverId];
        if (project.Seo.SocialImageId is { } socialId)
            imageIds.Add(socialId);

        await SetUrlAsync(project, slug, ct);
        await media.AttachAsync(project.Id, isListing: false, input.EditToken, imageIds, input.Images, ct);
        await SetAlternateAsync(project, input.AlternateId, ct);
        await SetTechnologiesAsync(project, input.Technologies, ct);
        project.Slug = slug;
        project.UpdatedUtc = now;
        return project.Id;
    }, ct);

    public Task<ProjectChange> DeleteAsync(Guid id, byte[] version, CancellationToken ct) => WriteAsync(async () =>
    {
        var project = await db.Projects.SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw Missing();
        CheckVersion(project.Version, version);
        await SetAlternateAsync(project, null, ct);
        var routes = await db.Urls.Where(x => x.ProjectId == id).ToListAsync(ct);
        foreach (var route in routes)
        {
            route.ProjectId = null;
            route.Current = false;
        }
        await media.RetireProjectAsync(id, ct);
        // The foreign keys remove featured selections and technology associations.
        db.Projects.Remove(project);
        return id;
    }, ct);

    public Task<ProjectChange> SaveListingAsync(ListingInput input, CancellationToken ct) => WriteAsync(async () =>
    {
        ValidateCulture(input.Culture);
        var listing = await db.Listings.SingleOrDefaultAsync(x => x.Culture == input.Culture, ct);
        if (listing is null)
        {
            if (input.Version is not null)
                throw Missing();
            listing = new ProjectListing { Id = Guid.NewGuid(), Culture = input.Culture };
            db.Listings.Add(listing);
        }
        else
        {
            CheckVersion(listing.Version, input.Version);
        }

        listing.Seo = CleanSeo(input.Seo);
        HashSet<Guid> selected = listing.Seo.SocialImageId is { } id ? [id] : [];
        await media.AttachAsync(listing.Id, isListing: true, input.EditToken, selected, input.Images, ct);
        return listing.Id;
    }, ct);

    public Task<ProjectChange> SaveOrderAsync(string culture, IReadOnlyList<Guid> ids, string version, bool featured,
        CancellationToken ct) => WriteAsync(async () =>
    {
        ValidateCulture(culture);
        var available = await OrderedProjects(culture).ToListAsync(ct);
        var byId = available.ToDictionary(x => x.Id);
        if (ids.Distinct().Count() != ids.Count || ids.Any(id => !byId.ContainsKey(id)))
            throw BadOrder();

        if (featured)
        {
            var previous = await FeaturedIdsAsync(culture, ct);
            if (ids.Count > 3 || Token(previous) != version)
                throw BadOrder();

            await db.Featured.Where(x => x.Culture == culture).ExecuteDeleteAsync(ct);
            db.Featured.AddRange(ids.Select((id, index) =>
                new FeaturedProject { Culture = culture, ProjectId = id, Position = index + 1 }));
        }
        else
        {
            if (ids.Count != available.Count || Token(available.Select(x => x.Id)) != version)
                throw BadOrder();
            for (var index = 0; index < ids.Count; index++)
                byId[ids[index]].SortOrder = index;
        }

        return null;
    }, ct);

    private async Task<ProjectChange> WriteAsync(Func<Task<Guid?>> mutation, CancellationToken ct)
    {
        Guid? id;
        await using (var transaction = await db.AcquireWriteAsync(ct))
        {
            id = await mutation();
            try
            {
                await db.SaveChangesAsync(ct);
                await transaction.CommitAsync(ct);
            }
            catch (DbUpdateConcurrencyException)
            {
                throw new ProjectValidationException("", "This item changed in another session. Reload before saving.");
            }
        }

        var refresh = await cache.RefreshAfterCommitAsync(PortfolioCache.Groups);
        return new ProjectChange(id, refresh.Failed > 0);
    }

    private async Task SetUrlAsync(Project project, string slug, CancellationToken ct)
    {
        if (project.Slug == slug)
            return;

        var route = await db.Urls.FindAsync([project.Culture, slug], ct);
        if (route is not null && route.ProjectId != project.Id)
            throw new ProjectValidationException("Slug", "This slug is already in use or reserved by an earlier URL.");
        if (project.Slug.Length > 0 && await db.Urls.FindAsync([project.Culture, project.Slug], ct) is { } old)
            old.Current = false;
        if (route is null)
            db.Urls.Add(new ProjectUrl { Culture = project.Culture, Slug = slug, ProjectId = project.Id, Current = true });
        else
            route.Current = true;
    }

    private async Task SetAlternateAsync(Project project, Guid? alternate, CancellationToken ct)
    {
        if (project.AlternateId == alternate)
            return;
        if (alternate is { } id)
        {
            var target = await db.Projects.SingleOrDefaultAsync(x => x.Id == id, ct);
            if (target is null || target.Culture == project.Culture ||
                (target.AlternateId is { } paired && paired != project.Id))
                throw new ProjectValidationException("AlternateId", "Choose an unpaired project in the other language.");
            target.AlternateId = project.Id;
        }
        if (project.AlternateId is { } previous &&
            await db.Projects.SingleOrDefaultAsync(x => x.Id == previous, ct) is { } old && old.AlternateId == project.Id)
            old.AlternateId = null;
        project.AlternateId = alternate;
    }

    private async Task SetTechnologiesAsync(Project project, IReadOnlyList<string> labels, CancellationToken ct)
    {
        var names = labels.Where(label => !string.IsNullOrWhiteSpace(label))
            .Select(label => Required(string.Join(' ', label.Normalize(NormalizationForm.FormKC)
                .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)), "Technologies", 100))
            .DistinctBy(label => label.ToUpperInvariant()).ToArray();
        var keys = names.Select(label => label.ToUpperInvariant()).ToArray();
        var technologies = await db.Technologies.Where(x => keys.Contains(x.NormalizedName))
            .ToDictionaryAsync(x => x.NormalizedName, ct);
        var used = new HashSet<Guid>();
        var links = project.Technologies.ToDictionary(x => x.TechnologyId);
        for (var position = 0; position < names.Length; position++)
        {
            if (!technologies.TryGetValue(keys[position], out var technology))
            {
                technology = new Technology { Id = Guid.NewGuid(), Name = names[position], NormalizedName = keys[position] };
                db.Technologies.Add(technology);
            }

            used.Add(technology.Id);
            if (links.TryGetValue(technology.Id, out var link))
                link.Position = position;
            else
                project.Technologies.Add(new ProjectTechnology
                {
                    ProjectId = project.Id, Technology = technology, TechnologyId = technology.Id, Position = position
                });
        }

        db.ProjectTechnologies.RemoveRange(links.Values.Where(link => !used.Contains(link.TechnologyId)));
    }

    private IOrderedQueryable<Project> OrderedProjects(string culture) =>
        db.Projects.Where(x => x.Culture == culture).OrderBy(x => x.SortOrder).ThenBy(x => x.Id);

    private Task<List<Guid>> FeaturedIdsAsync(string culture, CancellationToken ct) =>
        db.Featured.Where(x => x.Culture == culture).OrderBy(x => x.Position).Select(x => x.ProjectId).ToListAsync(ct);

    private static string Token(IEnumerable<Guid> ids) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join(',', ids))));

    private static ProjectSeo CleanSeo(ProjectSeo input) => input with
    {
        Title = Optional(input.Title, "SeoTitle", 220),
        Description = Optional(input.Description, "SeoDescription", 500),
        SocialTitle = Optional(input.SocialTitle, "SocialTitle", 220),
        SocialDescription = Optional(input.SocialDescription, "SocialDescription", 500)
    };

    internal static string ValidateMarkdown(string? body)
    {
        var text = Required(body, "Markdown", 200_000);
        if (Markdig.Markdown.Parse(text, MarkdownPipeline).Descendants<LinkInline>().Any(x => x.IsImage))
            throw new ProjectValidationException("Markdown", "Use the cover and social-image fields for project images.");
        return text;
    }

    private static string? CleanUrl(string? value, string field)
    {
        var input = Optional(value, field, 2048);
        if (input is null)
            return null;
        if (!Uri.TryCreate(input, UriKind.Absolute, out var url) || url.Scheme is not ("https" or "http") ||
            url.UserInfo.Length > 0 || url.Host.Length == 0 || url.AbsoluteUri.Length > 2048)
            throw new ProjectValidationException(field, "Enter a complete HTTP or HTTPS URL.");
        return url.AbsoluteUri;
    }

    internal static string Required(string? value, string field, int maximum) =>
        Optional(value, field, maximum) ?? throw new ProjectValidationException(field, "This field is required.");

    internal static string? Optional(string? value, string field, int maximum)
    {
        var text = value?.Trim();
        if (text?.Length > maximum)
            throw new ProjectValidationException(field, $"Use at most {maximum} characters.");
        return string.IsNullOrEmpty(text) ? null : text;
    }

    private static void ValidateCulture(string culture)
    {
        if (!ContentRoutes.IsCulture(culture))
            throw new ProjectValidationException("Culture", "Choose Persian or English.");
    }

    private static void CheckVersion(byte[] current, byte[]? sent)
    {
        if (sent is null || !current.AsSpan().SequenceEqual(sent))
            throw new ProjectValidationException("", "This item changed in another session. Reload before saving.");
    }

    private static ProjectValidationException BadOrder() =>
        new("", "The order is out of date or contains invalid selections. Reload and try again. A language can have at most three featured projects.");
    private static ProjectValidationException Missing() => new("", "This item no longer exists.");
}
