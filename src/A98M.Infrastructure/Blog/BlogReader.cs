using A98M.Application.Blog;
using A98M.Application.Caching;
using A98M.Domain.Blog;
using Microsoft.EntityFrameworkCore;

namespace A98M.Infrastructure.Blog;

internal sealed class BlogReader(BlogContext db, TimeProvider clock) :
    IContentCacheLoader<BlogQuery, BlogPage>, IContentCacheLoader<BlogSitemapQuery, BlogSitemap>, IBlogPublicData,
    IBlogHomepageArticles
{
    private const int PageSize = 12;

    public async Task<BlogPage> LoadAsync(BlogQuery query, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var next = await NextPublicationAsync(now, ct);
        if (query.Kind == BlogKind.Landing)
            return await ArchiveAsync(query, null, now, next, ct);

        var route = await db.Urls.AsNoTracking().SingleOrDefaultAsync(x =>
            x.Culture == query.Culture && x.Kind == query.Kind && x.Slug == query.Slug, ct);
        if (route is null)
            return new BlogPage(404, next);
        if (route.TargetId is null)
            return new BlogPage(410, next);

        if (query.Kind == BlogKind.Article)
        {
            var article = await Rich(Visible(now)).SingleOrDefaultAsync(x => x.Id == route.TargetId, ct);
            if (article is null)
                return new BlogPage(404, next);
            if (!route.Current)
                return new BlogPage(301, next, BlogRoutes.Page(article.Culture, BlogKind.Article, article.Slug));

            return await DetailAsync(article, now, next, ct);
        }

        var term = await Terms(query.Kind).AsNoTracking().SingleOrDefaultAsync(x => x.Id == route.TargetId, ct);
        if (term is null)
            return new BlogPage(404, next);
        if (!route.Current)
            return new BlogPage(301, next, BlogRoutes.Page(term.Culture, query.Kind, term.Slug) + PageSuffix(query.Page));

        return await ArchiveAsync(query, term, now, next, ct);
    }

    public async Task<BlogSitemap> LoadAsync(BlogSitemapQuery query, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var next = await NextPublicationAsync(now, ct);
        var published = Visible(now);
        var eligible = await published.Where(x => !x.NoIndex).Select(x => new
            { x.Id, x.Culture, x.Slug, x.CanonicalArticleId, x.ModifiedUtc, x.PublishAtUtc }).ToListAsync(ct);
        var selfCanonical = eligible.Where(x => x.CanonicalArticleId == null).Select(x => x.Id).ToHashSet();
        var items = eligible.Where(x => x.CanonicalArticleId is not { } target || !selfCanonical.Contains(target))
            .Select(x => new SitemapItem(BlogRoutes.Page(x.Culture, BlogKind.Article, x.Slug),
                x.ModifiedUtc >= x.PublishAtUtc ? x.ModifiedUtc : x.PublishAtUtc)).ToList();
        var landingOverrides = await db.Landings.AsNoTracking().Where(x => x.NoIndex)
            .Select(x => x.Culture).ToListAsync(ct);
        var cultures = await published.Select(x => x.Culture).Distinct().ToListAsync(ct);
        items.AddRange(cultures.Except(landingOverrides).Select(culture => new SitemapItem(BlogRoutes.Page(culture))));

        var categories = await db.Categories.AsNoTracking().Where(term => !term.NoIndex &&
            published.Any(x => x.CategoryId == term.Id)).Select(x => new { x.Culture, x.Slug }).ToListAsync(ct);
        items.AddRange(categories.Select(x => new SitemapItem(BlogRoutes.Page(x.Culture, BlogKind.Category, x.Slug))));

        var tags = await db.Tags.AsNoTracking().Where(term => !term.NoIndex &&
            published.Any(x => x.Tags.Any(link => link.TagId == term.Id)))
            .Select(x => new { x.Culture, x.Slug }).ToListAsync(ct);
        items.AddRange(tags.Select(x => new SitemapItem(BlogRoutes.Page(x.Culture, BlogKind.Tag, x.Slug))));
        return new BlogSitemap(items.OrderBy(x => x.Path, StringComparer.Ordinal).ToArray(), next);
    }

    public async Task<HomepageArticles> ReadLatestAsync(string culture, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var next = await NextPublicationAsync(now, ct, culture);
        var articles = await Rich(Visible(now).Where(x => x.Culture == culture)
            .OrderByDescending(x => x.PublishAtUtc).ThenBy(x => x.Id).Take(3)).ToListAsync(ct);
        var images = await ImagesAsync(articles.Select(x => x.Id), ct);
        return new HomepageArticles(articles.Select(x => Card(x, images, tagLimit: 2)).ToArray(), next);
    }

    public async Task<IReadOnlyDictionary<Guid, long>> ReadViewsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct)
    {
        if (ids.Count == 0)
            return new Dictionary<Guid, long>();
        return await Visible(clock.GetUtcNow()).Where(x => ids.Contains(x.Id))
            .Select(x => new { x.Id, Count = x.Metrics == null ? 0L : x.Metrics.Count })
            .ToDictionaryAsync(x => x.Id, x => x.Count, ct);
    }

    public async Task<long?> CountViewAsync(Guid id, CancellationToken ct)
    {
        var visible = Visible(clock.GetUtcNow()).Where(x => x.Id == id);
        var matching = db.ArticleViews.Where(x => visible.Any(a => a.Id == x.ArticleId));
        if (await matching.ExecuteUpdateAsync(setters => setters.SetProperty(x => x.Count, x => x.Count + 1), ct) == 0)
            return null;
        return await matching.Select(x => (long?)x.Count).SingleOrDefaultAsync(ct);
    }

    private async Task<BlogPage> DetailAsync(BlogArticle article, DateTimeOffset now, DateTimeOffset? next,
        CancellationToken ct)
    {
        var related = await Rich(Visible(now).Where(x => x.Id != article.Id && x.CategoryId == article.CategoryId)
            .OrderByDescending(x => x.PublishAtUtc).ThenBy(x => x.Id).Take(3)).ToListAsync(ct);
        var images = await ImagesAsync(related.Select(x => x.Id).Append(article.Id), ct);
        var ownImages = images.Where(x => x.OwnerId == article.Id).ToDictionary(x => x.Image.Id, x => x.Image);
        var card = Card(article, images);
        var ownPath = BlogRoutes.Page(article.Culture, BlogKind.Article, article.Slug);
        var canonical = await CanonicalPathAsync(article, now, ct) ?? ownPath;
        string? alternate = null;
        if (!article.NoIndex && canonical == ownPath && article.AlternateId is { } alternative)
        {
            var other = await Visible(now).SingleOrDefaultAsync(x => x.Id == alternative &&
                x.Culture != article.Culture && x.AlternateId == article.Id && !x.NoIndex, ct);
            if (other is not null && await CanonicalPathAsync(other, now, ct) is null)
                alternate = BlogRoutes.Page(other.Culture, BlogKind.Article, other.Slug);
        }

        var seo = Seo(article.Seo, article.Title, article.Summary, canonical, alternate, article.NoIndex,
            FindImage(images, article.Seo.SocialImageId) ?? card.Cover);
        var modified = article.ModifiedUtc > card.Date ? article.ModifiedUtc : card.Date;
        var detail = new BlogArticlePage(card, article.Markdown, modified, ownImages,
            related.Select(x => Card(x, images)).ToArray());
        var categories = await db.Categories.AsNoTracking().Where(x => x.Culture == article.Culture &&
            Visible(now).Any(a => a.CategoryId == x.Id)).OrderBy(x => x.Name)
            .Select(x => new BlogTagLink(x.Name, x.Slug)).ToListAsync(ct);
        return new BlogPage(200, next, Seo: seo, Detail: detail, Categories: categories);
    }

    private async Task<BlogPage> ArchiveAsync(BlogQuery request, BlogTerm? term, DateTimeOffset now,
        DateTimeOffset? next, CancellationToken ct)
    {
        var visible = Visible(now);
        var query = visible.Where(x => x.Culture == request.Culture);
        if (term is BlogCategory)
            query = query.Where(x => x.CategoryId == term.Id);
        else if (term is BlogTag)
            query = query.Where(x => x.Tags.Any(tag => tag.TagId == term.Id));
        if (request.Search is { } search)
            query = query.Where(x => x.Title.Contains(search) || x.Summary.Contains(search) || x.Markdown.Contains(search));
        if (request.Category is { } category)
            query = query.Where(x => x.Category.Slug == category);
        if (request.Tag is { } tag)
            query = query.Where(x => x.Tags.Any(link => link.Tag.Slug == tag));

        var total = await query.CountAsync(ct);
        if (request.Page > 1 && (request.Page - 1L) * PageSize >= total)
            return new BlogPage(404, next);
        var ordered = request.Sort switch
        {
            "oldest" => query.OrderBy(x => x.PublishAtUtc).ThenBy(x => x.Id),
            "most-viewed" => query.OrderByDescending(x => x.Metrics.Count).ThenByDescending(x => x.PublishAtUtc).ThenBy(x => x.Id),
            _ => query.OrderByDescending(x => x.PublishAtUtc).ThenBy(x => x.Id)
        };
        var articles = await Rich(ordered.Skip((request.Page - 1) * PageSize).Take(PageSize)).ToListAsync(ct);
        var landing = term is null
            ? await db.Landings.AsNoTracking().SingleOrDefaultAsync(x => x.Culture == request.Culture, ct) : null;
        var owner = term?.Id ?? landing?.Id;
        var images = await ImagesAsync(owner is { } ownerId ? articles.Select(x => x.Id).Append(ownerId)
            : articles.Select(x => x.Id), ct);
        var configuration = term?.Seo ?? landing?.Seo ?? new BlogSeo();
        var noIndex = request.Filtered || total == 0 || (term?.NoIndex ?? landing?.NoIndex ?? false);
        var alternate = !noIndex && request.Page == 1
            ? await ArchiveAlternateAsync(request, term, visible, ct) : null;
        var title = term?.Name ?? (request.Culture == "fa" ? "بلاگ" : "Blog");
        var description = term is null
            ? request.Culture == "fa" ? "مقاله‌های فنی و یادداشت‌ها" : "Technical articles and notes"
            : request.Culture == "fa" ? $"مقاله‌های {title}" : $"Articles about {title}";
        var path = BlogRoutes.Page(request.Culture, request.Kind, term?.Slug) +
                   (request.Filtered ? FilteredSuffix(request) : PageSuffix(request.Page));
        var seo = Seo(configuration, title, description, path, alternate, noIndex,
            FindImage(images, configuration.SocialImageId));
        if (request.Page > 1)
        {
            var separator = request.Culture == "fa" ? " — صفحهٔ " : " — Page ";
            seo = seo with { Title = seo.Title + separator + request.Page };
        }

        var categories = await db.Categories.AsNoTracking().Where(x => x.Culture == request.Culture &&
            visible.Any(a => a.CategoryId == x.Id)).OrderBy(x => x.Name)
            .Select(x => new BlogTagLink(x.Name, x.Slug)).ToListAsync(ct);
        var tags = await db.Tags.AsNoTracking().Where(x => x.Culture == request.Culture &&
            visible.Any(a => a.Tags.Any(link => link.TagId == x.Id))).OrderBy(x => x.Name)
            .Select(x => new BlogTagLink(x.Name, x.Slug)).ToListAsync(ct);
        return new BlogPage(200, next, Seo: seo, Items: articles.Select(x => Card(x, images)).ToArray(),
            Total: total, Heading: title, Categories: categories, Tags: tags);
    }

    private async Task<string?> ArchiveAlternateAsync(BlogQuery request, BlogTerm? term, IQueryable<BlogArticle> visible,
        CancellationToken ct)
    {
        var otherCulture = BlogRoutes.OtherCulture(request.Culture);
        if (term is null)
        {
            var otherNoIndex = await db.Landings.AnyAsync(x => x.Culture == otherCulture && x.NoIndex, ct);
            return !otherNoIndex && await visible.AnyAsync(x => x.Culture == otherCulture, ct)
                ? BlogRoutes.Page(otherCulture) : null;
        }

        if (term.AlternateId is not { } id)
            return null;
        var other = await Terms(request.Kind).AsNoTracking().SingleOrDefaultAsync(x => x.Id == id &&
            x.Culture == otherCulture && x.AlternateId == term.Id && !x.NoIndex, ct);
        if (other is null)
            return null;

        var populated = term is BlogCategory
            ? await visible.AnyAsync(x => x.CategoryId == id, ct)
            : await visible.AnyAsync(x => x.Tags.Any(link => link.TagId == id), ct);
        return populated ? BlogRoutes.Page(otherCulture, request.Kind, other.Slug) : null;
    }

    private async Task<string?> CanonicalPathAsync(BlogArticle article, DateTimeOffset now, CancellationToken ct)
    {
        if (article.CanonicalArticleId is not { } id)
            return null;
        var slug = await Visible(now).Where(x => x.Id == id && x.Culture == article.Culture &&
            !x.NoIndex && x.CanonicalArticleId == null).Select(x => x.Slug).SingleOrDefaultAsync(ct);
        return slug is not null ? BlogRoutes.Page(article.Culture, BlogKind.Article, slug) : null;
    }

    private Task<DateTimeOffset?> NextPublicationAsync(DateTimeOffset now, CancellationToken ct, string? culture = null)
    {
        var scheduled = db.Articles.Where(x => x.Status == PublicationStatus.Published && x.PublishAtUtc > now);
        if (culture is not null)
            scheduled = scheduled.Where(x => x.Culture == culture);
        return scheduled.MinAsync(x => x.PublishAtUtc, ct);
    }

    private IQueryable<BlogArticle> Visible(DateTimeOffset now) => db.Articles.AsNoTracking()
        .Where(x => x.Status == PublicationStatus.Published && x.PublishAtUtc <= now);

    private static IQueryable<BlogArticle> Rich(IQueryable<BlogArticle> query) =>
        query.Include(x => x.Category).Include(x => x.Tags).ThenInclude(x => x.Tag);

    private IQueryable<BlogTerm> Terms(BlogKind kind) => kind == BlogKind.Category ? db.Categories : db.Tags;

    private async Task<OwnedImage[]> ImagesAsync(IEnumerable<Guid> owners, CancellationToken ct)
    {
        var ids = owners.Distinct().ToArray();
        if (ids.Length == 0)
            return [];
        var assets = await db.Media.AsNoTracking().Where(x => x.OwnerId != null && x.RetiredUtc == null &&
            ids.Contains(x.OwnerId.Value)).ToListAsync(ct);
        return assets.Select(x => new OwnedImage(x.OwnerId!.Value, BlogMediaService.Describe(x))).ToArray();
    }

    private static BlogImage? FindImage(IEnumerable<OwnedImage> images, Guid? id) =>
        id is null ? null : images.FirstOrDefault(x => x.Image.Id == id)?.Image;

    private static BlogCard Card(BlogArticle article, OwnedImage[] images, int tagLimit = int.MaxValue) => new(article.Id, article.Slug,
        article.Title, article.Summary, article.PublishAtUtc!.Value, article.Category.Name, article.Category.Slug,
        article.Tags.OrderBy(x => x.Tag.Name).Take(tagLimit).Select(x => new BlogTagLink(x.Tag.Name, x.Tag.Slug)).ToArray(),
        FindImage(images, article.CoverId));

    private static BlogSeoOutput Seo(BlogSeo settings, string title, string description, string canonical,
        string? alternate, bool noIndex, BlogImage? image) =>
        new(settings.Title ?? title, settings.Description ?? description, canonical, alternate, noIndex,
            settings.SocialTitle ?? settings.Title ?? title, settings.SocialDescription ?? settings.Description ??
            description, image);

    private static string PageSuffix(int page) => page == 1 ? "" : $"?page={page}";

    private static string FilteredSuffix(BlogQuery query)
    {
        var values = new List<string>();
        Add("q", query.Search);
        Add("category", query.Category);
        Add("tag", query.Tag);
        Add("sort", query.Sort == "newest" ? null : query.Sort);
        if (query.Page > 1)
            values.Add($"page={query.Page}");
        return "?" + string.Join("&", values);

        void Add(string name, string? value)
        {
            if (value is not null)
                values.Add(name + "=" + Uri.EscapeDataString(value));
        }
    }

    private sealed record OwnedImage(Guid OwnerId, BlogImage Image);
}
