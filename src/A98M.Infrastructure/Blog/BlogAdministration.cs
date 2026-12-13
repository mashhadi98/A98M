using A98M.Application.Blog;
using A98M.Application.Caching;
using A98M.Domain.Blog;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using static A98M.Infrastructure.Blog.BlogContentRules;

namespace A98M.Infrastructure.Blog;

internal sealed class BlogAdministration(
    BlogContext db, TimeProvider clock, IContentCache cache, IOptions<BlogOptions> options) : IBlogAdministration
{
    private const int PageSize = 20;

    public async Task<AdminArticles> ListArticlesAsync(string? culture, string? search, string? status, int page,
        CancellationToken ct)
    {
        var query = db.Articles.AsNoTracking().AsQueryable();
        if (culture is "fa" or "en")
            query = query.Where(article => article.Culture == culture);
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(article => article.Title.Contains(search) || article.Summary.Contains(search));
        var now = clock.GetUtcNow();
        query = status switch
        {
            "published" => query.Where(x => x.Status == PublicationStatus.Published && x.PublishAtUtc <= now),
            "scheduled" => query.Where(x => x.Status == PublicationStatus.Published && x.PublishAtUtc > now),
            "draft" => query.Where(x => x.Status == PublicationStatus.Draft),
            "unpublished" => query.Where(x => x.Status == PublicationStatus.Unpublished),
            _ => query
        };
        var total = await query.CountAsync(ct);
        page = Math.Clamp(page, 1, Math.Max(1, (int)Math.Ceiling(total / (double)PageSize)));
        var items = await query.OrderByDescending(x => x.CreatedUtc).ThenBy(x => x.Id)
            .Skip((page - 1) * PageSize).Take(PageSize).ToListAsync(ct);
        return new AdminArticles(items, page, total);
    }

    public Task<BlogArticle?> FindArticleAsync(Guid id, CancellationToken ct) =>
        db.Articles.AsNoTracking().Include(x => x.Tags).SingleOrDefaultAsync(x => x.Id == id, ct);

    public async Task<IReadOnlyList<BlogTerm>> ListTermsAsync(BlogKind kind, CancellationToken ct) =>
        await Terms(kind).AsNoTracking().OrderBy(x => x.Culture).ThenBy(x => x.Name).ToListAsync(ct);

    public async Task<IReadOnlyList<BlogChoice>> ArticleChoicesAsync(CancellationToken ct) =>
        await db.Articles.AsNoTracking().OrderBy(x => x.Title)
            .Select(x => new BlogChoice(x.Id, x.Culture, x.Title)).ToListAsync(ct);

    public Task<BlogLanding?> FindLandingAsync(string culture, CancellationToken ct) =>
        db.Landings.AsNoTracking().SingleOrDefaultAsync(x => x.Culture == culture, ct);

    public async Task<IReadOnlyList<BlogImage>> ListImagesAsync(Guid? owner, Guid editToken, CancellationToken ct)
    {
        var expires = clock.GetUtcNow().AddHours(-24);
        var assets = await db.Media.AsNoTracking().Where(x => x.RetiredUtc == null &&
            ((owner != null && x.OwnerId == owner) ||
             (x.OwnerId == null && x.EditToken == editToken && x.CreatedUtc > expires)))
            .OrderBy(x => x.CreatedUtc).ToListAsync(ct);
        return assets.Select(BlogMediaService.Describe).ToArray();
    }

    public Task<BlogChange> SaveArticleAsync(ArticleInput input, CancellationToken ct) => WriteAsync(async () =>
    {
        var now = clock.GetUtcNow();
        ValidateCulture(input.Culture);
        var article = input.Id is { } id
            ? await db.Articles.Include(x => x.Tags).SingleOrDefaultAsync(x => x.Id == id, ct)
            : new BlogArticle { Id = Guid.NewGuid(), Culture = input.Culture, CreatedUtc = now };
        if (article is null)
            throw Missing();
        if (input.Id is null)
        {
            article.Metrics = new BlogArticleViews { ArticleId = article.Id };
            db.Articles.Add(article);
        }
        else
            CheckVersion(article.Version, input.Version);

        if (article.Culture != input.Culture)
            throw new BlogValidationException("Culture", "The language of an existing article cannot be changed.");
        var title = Required(input.Title, "Title", 220);
        var slug = Slug(input.Slug, title, BlogKind.Article);
        var (markdown, inlineImages) = ReadMarkdown(input.Markdown);
        if (!await db.Categories.AnyAsync(x => x.Id == input.CategoryId && x.Culture == article.Culture, ct))
            throw new BlogValidationException("CategoryId", "Choose a category in the article language.");
        var tags = input.Tags.Distinct().ToArray();
        if (await db.Tags.CountAsync(x => tags.Contains(x.Id) && x.Culture == article.Culture, ct) != tags.Length)
            throw new BlogValidationException("Tags", "Choose tags in the article language.");

        var dateLocked = article.PublicationDateLocked(now);
        if (dateLocked && input.PublishAtUtc is { } requested && requested != article.PublishAtUtc)
            throw new BlogValidationException("PublishTime", "The date of first publication cannot be changed.");
        if (!dateLocked)
        {
            // Editing a scheduled post also works if the selected minute has just passed.
            if (input.PublishAtUtc < now && input.PublishAtUtc != article.PublishAtUtc)
                throw new BlogValidationException("PublishTime", "Choose a future date or leave the field blank.");
            article.PublishAtUtc = input.PublishAtUtc?.ToUniversalTime() ?? now;
        }
        if (input.CoverId is not { } cover)
            throw new BlogValidationException("CoverId", "Select a cover image with alternative text.");

        var seo = CleanSeo(input.Seo);
        var imageIds = inlineImages.Append(cover).ToHashSet();
        if (seo.SocialImageId is { } socialId)
            imageIds.Add(socialId);
        await BindImagesAsync(article.Id, BlogKind.Article, input.EditToken, imageIds, input.Images, now, ct);
        await SetUrlAsync(article.Culture, BlogKind.Article, article.Id, article.Slug, slug, dateLocked, ct);
        await PairAsync(article, article.Id, article.Culture, input.AlternateId,
            key => db.Articles.SingleOrDefaultAsync(x => x.Id == key, ct),
            x => x.Culture, x => x.AlternateId, (x, value) => x.AlternateId = value);
        article.CanonicalArticleId = await CanonicalTargetAsync(input.CanonicalUrl, article, now, ct);
        article.Slug = slug;
        article.Title = title;
        article.Summary = Required(input.Summary, "Summary", 500);
        article.Markdown = markdown;
        article.CategoryId = input.CategoryId;
        article.CoverId = cover;
        article.Seo = seo;
        article.NoIndex = input.NoIndex;
        article.ModifiedUtc = now;
        if (article.Status != PublicationStatus.Unpublished)
            article.Status = PublicationStatus.Published;
        db.ArticleTags.RemoveRange(article.Tags.Where(link => !tags.Contains(link.TagId)));
        var existingTags = article.Tags.Select(x => x.TagId).ToHashSet();
        foreach (var tag in tags.Where(tag => !existingTags.Contains(tag)))
            article.Tags.Add(new BlogArticleTag { ArticleId = article.Id, TagId = tag });
        return article.Id;
    }, ct);

    public Task<BlogChange> SaveTermAsync(TermInput input, CancellationToken ct) => WriteAsync(async () =>
    {
        ValidateCulture(input.Culture);
        var terms = Terms(input.Kind);
        var term = input.Id is { } id ? await terms.SingleOrDefaultAsync(x => x.Id == id, ct) : NewTerm(input.Kind);
        if (term is null)
            throw Missing();
        if (input.Id is null)
        {
            term.Id = Guid.NewGuid();
            term.Culture = input.Culture;
            db.Add(term);
        }
        else
        {
            CheckVersion(term.Version, input.Version);
        }

        if (term.Culture != input.Culture)
            throw new BlogValidationException("Culture", "The language of an existing entry cannot be changed.");
        var name = Required(input.Name, "Name", 160);
        var slug = Slug(input.Slug, name, input.Kind);
        var seo = CleanSeo(input.Seo);
        await BindImagesAsync(term.Id, input.Kind, input.EditToken, ImageSet(seo.SocialImageId), input.Images,
            clock.GetUtcNow(), ct);
        await SetUrlAsync(term.Culture, input.Kind, term.Id, term.Slug, slug, true, ct);
        await PairAsync(term, term.Id, term.Culture, input.AlternateId,
            key => terms.SingleOrDefaultAsync(x => x.Id == key, ct),
            x => x.Culture, x => x.AlternateId, (x, value) => x.AlternateId = value);
        term.Name = name;
        term.Slug = slug;
        term.Seo = seo;
        term.NoIndex = input.NoIndex;
        return term.Id;
    }, ct);

    public Task<BlogChange> SaveLandingAsync(LandingInput input, CancellationToken ct) => WriteAsync(async () =>
    {
        ValidateCulture(input.Culture);
        var landing = await db.Landings.SingleOrDefaultAsync(x => x.Culture == input.Culture, ct);
        if (landing is null)
        {
            if (input.Version is not null)
                throw Missing();
            landing = new BlogLanding { Id = Guid.NewGuid(), Culture = input.Culture };
            db.Landings.Add(landing);
        }
        else
        {
            CheckVersion(landing.Version, input.Version);
        }

        var seo = CleanSeo(input.Seo);
        await BindImagesAsync(landing.Id, BlogKind.Landing, input.EditToken, ImageSet(seo.SocialImageId),
            input.Images, clock.GetUtcNow(), ct);
        landing.Seo = seo;
        landing.NoIndex = input.NoIndex;
        return landing.Id;
    }, ct);

    public Task<BlogChange> ChangeArticleAsync(Guid id, byte[] version, string operation, CancellationToken ct) =>
        WriteAsync(async () =>
        {
            var article = await db.Articles.SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw Missing();
            CheckVersion(article.Version, version);
            var now = clock.GetUtcNow();
            if (operation == "delete")
            {
                await PairAsync(article, article.Id, article.Culture, null,
                    key => db.Articles.SingleOrDefaultAsync(x => x.Id == key, ct),
                    x => x.Culture, x => x.AlternateId, (x, value) => x.AlternateId = value);
                await RetireImagesAsync(id, now, ct);
                await DeleteUrlsAsync(id, BlogKind.Article, article.PublicationDateLocked(now), ct);
                db.Articles.Remove(article);
            }
            else if (operation == "unpublish" && article.Status == PublicationStatus.Published)
            {
                article.Status = article.IsPublic(now) ? PublicationStatus.Unpublished : PublicationStatus.Draft;
                if (article.Status == PublicationStatus.Draft)
                    article.PublishAtUtc = null;
            }
            else if (operation == "publish" && article.Status == PublicationStatus.Unpublished)
            {
                article.Status = PublicationStatus.Published;
            }
            else
            {
                throw new BlogValidationException("", "This action is unavailable for the current publication status.");
            }
            return article.Id;
        }, ct);

    public Task<BlogChange> DeleteTermAsync(Guid id, BlogKind kind, byte[] version, CancellationToken ct) =>
        WriteAsync(async () =>
        {
            var terms = Terms(kind);
            var term = await terms.SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw Missing();
            CheckVersion(term.Version, version);
            var inUse = kind == BlogKind.Category
                ? await db.Articles.AnyAsync(x => x.CategoryId == id, ct)
                : await db.ArticleTags.AnyAsync(x => x.TagId == id, ct);
            if (inUse)
                throw new BlogValidationException("", "Remove this entry from its articles before deleting it.");
            await PairAsync(term, term.Id, term.Culture, null,
                key => terms.SingleOrDefaultAsync(x => x.Id == key, ct),
                x => x.Culture, x => x.AlternateId, (x, value) => x.AlternateId = value);
            await RetireImagesAsync(id, clock.GetUtcNow(), ct);
            await DeleteUrlsAsync(id, kind, true, ct);
            db.Remove(term);
            return term.Id;
        }, ct);

    private async Task<BlogChange> WriteAsync(Func<Task<Guid>> write, CancellationToken ct)
    {
        Guid id;
        await using (var transaction = await db.AcquireWriteAsync(ct))
        {
            id = await write();
            try
            {
                await db.SaveChangesAsync(ct);
                await transaction.CommitAsync(ct);
            }
            catch (DbUpdateConcurrencyException)
            {
                throw new BlogValidationException("", "This item changed in another session. Reload before saving.");
            }
        }
        var refreshed = await cache.RefreshAfterCommitAsync(BlogCache.Groups);
        return new BlogChange(id, refreshed.Failed > 0);
    }

    private async Task SetUrlAsync(string culture, BlogKind kind, Guid id, string previous, string current,
        bool keepHistory, CancellationToken ct)
    {
        if (current == previous)
            return;

        var existing = await db.Urls.FindAsync([culture, kind, current], ct);
        if (existing is not null && existing.TargetId != id)
            throw new BlogValidationException("Slug", "This slug is already in use or reserved by an earlier URL.");

        if (previous.Length > 0 && await db.Urls.FindAsync([culture, kind, previous], ct) is { } old)
        {
            if (keepHistory)
                old.Current = false;
            else
                db.Urls.Remove(old);
        }

        if (existing is null)
            db.Urls.Add(new BlogUrl { Culture = culture, Kind = kind, Slug = current, TargetId = id, Current = true });
        else
            existing.Current = true;
    }

    private async Task DeleteUrlsAsync(Guid id, BlogKind kind, bool tombstone, CancellationToken ct)
    {
        var urls = await db.Urls.Where(x => x.TargetId == id && x.Kind == kind).ToListAsync(ct);
        if (tombstone)
        {
            foreach (var url in urls)
            {
                url.TargetId = null;
                url.Current = false;
            }
        }
        else
        {
            db.Urls.RemoveRange(urls);
        }
    }

    private async Task<Guid?> CanonicalTargetAsync(string? supplied, BlogArticle article, DateTimeOffset now,
        CancellationToken ct)
    {
        var raw = Optional(supplied, "CanonicalUrl", 2048);
        if (raw is null)
            return null;

        var origin = new Uri(options.Value.Origin);
        if (!Uri.TryCreate(origin, raw, out var url) || url.GetLeftPart(UriPartial.Authority) != origin.GetLeftPart(UriPartial.Authority)
            || url.Query.Length > 0 || url.Fragment.Length > 0 || url.UserInfo.Length > 0)
            throw CanonicalError();
        var segments = url.AbsolutePath.Trim('/').Split('/');
        if (segments.Length != 3 || segments[0] != article.Culture || segments[1] != "blog")
            throw CanonicalError();

        var slug = Uri.UnescapeDataString(segments[2]);
        var target = await db.Articles.AsNoTracking().Where(x => x.Culture == article.Culture && x.Slug == slug &&
            x.Id != article.Id && x.Status == PublicationStatus.Published && x.PublishAtUtc <= now &&
            !x.NoIndex && x.CanonicalArticleId == null).Select(x => (Guid?)x.Id).SingleOrDefaultAsync(ct);
        return target ?? throw CanonicalError();
    }

    private static BlogValidationException CanonicalError() =>
        new("CanonicalUrl", "Enter the current URL of an indexable article in this language on this site.");

    private async Task BindImagesAsync(Guid ownerId, BlogKind kind, Guid token, HashSet<Guid> imageIds,
        IReadOnlyDictionary<Guid, ImageText> descriptions, DateTimeOffset now, CancellationToken ct)
    {
        var cutoff = now.AddHours(-24);
        var assets = await db.Media.Where(x => x.RetiredUtc == null &&
            (x.OwnerId == ownerId || (imageIds.Contains(x.Id) && x.OwnerId == null && x.EditToken == token &&
                                      x.CreatedUtc > cutoff))).ToListAsync(ct);
        if (assets.Count(x => imageIds.Contains(x.Id)) != imageIds.Count)
            throw new BlogValidationException("Images", "An image has expired or belongs to another item. Upload it again.");

        foreach (var asset in assets)
        {
            if (!imageIds.Contains(asset.Id))
            {
                asset.RetiredUtc = now;
                continue;
            }

            var text = descriptions.GetValueOrDefault(asset.Id);
            asset.Alt = Required(text is null ? asset.Alt : text.Alt, "Images", 250);
            asset.Caption = Optional(text is null ? asset.Caption : text.Caption, "Images", 500);
            asset.OwnerId = ownerId;
            asset.OwnerKind = kind;
        }
    }

    private Task RetireImagesAsync(Guid id, DateTimeOffset now, CancellationToken ct) =>
        db.Media.Where(x => x.OwnerId == id && x.RetiredUtc == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.RetiredUtc, now), ct);

    private static HashSet<Guid> ImageSet(Guid? image) => image is { } id ? [id] : [];
    private static BlogValidationException Missing() => new("", "This item no longer exists.");
    private static void CheckVersion(byte[] current, byte[]? submitted)
    {
        if (submitted is null || !current.AsSpan().SequenceEqual(submitted))
            throw new BlogValidationException("", "This item changed in another session. Reload before saving.");
    }

    private IQueryable<BlogTerm> Terms(BlogKind kind) => kind switch
    {
        BlogKind.Category => db.Categories,
        BlogKind.Tag => db.Tags,
        _ => throw new BlogValidationException("", "Choose a category or tag.")
    };

    private static BlogTerm NewTerm(BlogKind kind) => kind == BlogKind.Category ? new BlogCategory() : new BlogTag();

    private static async Task PairAsync<TEntity>(TEntity entry, Guid id, string culture, Guid? desired,
        Func<Guid, Task<TEntity?>> findAsync, Func<TEntity, string> locale,
        Func<TEntity, Guid?> getAlternate, Action<TEntity, Guid?> setAlternate)
        where TEntity : class
    {
        var previous = getAlternate(entry);
        if (previous == desired)
            return;

        if (desired is { } targetId)
        {
            var target = await findAsync(targetId);
            if (target is null || locale(target) == culture || (getAlternate(target) is { } other && other != id))
                throw new BlogValidationException("AlternateId", "Choose an unpaired entry in the other language.");
            setAlternate(target, id);
        }

        if (previous is { } oldId && await findAsync(oldId) is { } old && getAlternate(old) == id)
            setAlternate(old, null);
        setAlternate(entry, desired);
    }
}
