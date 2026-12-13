using A98M.Application.Caching;
using A98M.Application.Portfolio;
using A98M.Application.Technical;
using A98M.Domain.Portfolio;
using Microsoft.EntityFrameworkCore;

namespace A98M.Infrastructure.Portfolio;

internal sealed class HomepagePortraitService(PortfolioContext db, ProjectMediaService media, TimeProvider clock,
    IContentCache cache) : IHomepagePortraits
{
    public async Task<HomepagePortraitEdit> EditAsync(string culture, CancellationToken ct)
    {
        var hero = await Hero(culture).AsNoTracking().SingleOrDefaultAsync(ct);
        var portrait = await ReadAttachedAsync(hero, hero?.ReadFields<HomepageHero>()?.PortraitId, ct);
        return new HomepagePortraitEdit(hero?.Version, portrait);
    }

    public Task<ProjectImage> UploadAsync(string culture, Guid editToken, Stream content, CancellationToken ct)
    {
        ValidateCulture(culture);
        return media.StageAsync(culture, editToken, content, ct);
    }

    public async Task<ProjectImage?> PreviewAsync(string culture, Guid id, Guid editToken, CancellationToken ct)
    {
        var image = await FindVisibleAsync(culture, id, editToken, ct);
        return image is null ? null : ProjectMediaService.Describe(image);
    }

    public async Task<string?> ResolveAsync(string culture, Guid id, int width, Guid? previewToken, CancellationToken ct)
    {
        var image = await FindVisibleAsync(culture, id, previewToken, ct);
        return image is null ? null : ProjectMediaService.VariantFile(image, width);
    }

    public async Task<bool> SaveAsync(string culture, HomepagePortraitInput input, CancellationToken ct)
    {
        if (input.EditToken == Guid.Empty)
            throw new ProjectValidationException("", "Reload the edit form before saving.");

        await using (var transaction = await db.AcquireWriteAsync(ct))
        {
            var hero = await Hero(culture).SingleOrDefaultAsync(ct);
            CheckVersion(hero, input.Version);
            if (hero is null && input.PortraitId is null)
                return false;

            var now = clock.GetUtcNow();
            var cutoff = now.AddHours(-24);
            var ownerId = hero?.Id;
            var attached = await Portraits(culture)
                .Where(x => ownerId != null && x.HomepageContentId == ownerId).ToListAsync(ct);
            if (input.PortraitId is { } id)
            {
                var selected = attached.SingleOrDefault(x => x.Id == id) ??
                    await Portraits(culture).SingleOrDefaultAsync(x => x.Id == id && x.HomepageContentId == null &&
                        x.EditToken == input.EditToken && x.CreatedUtc > cutoff, ct);
                if (selected is null)
                    throw new ProjectValidationException("PortraitId", "The image is unavailable for this edit. Upload it again.");

                var alt = ProjectAdministration.Required(input.Alt, "Alt", 250);
                var caption = ProjectAdministration.Optional(input.Caption, "Caption", 500);
                if (hero is null)
                {
                    hero = new HomepageContent(culture, HomepageSectionKey.Hero, new HomepageHero(), now);
                    db.HomepageContents.Add(hero);
                }

                selected.HomepageContentId = hero.Id;
                selected.Alt = alt;
                selected.Caption = caption;
            }

            foreach (var previous in attached.Where(x => x.Id != input.PortraitId))
                previous.RetiredUtc = now;

            var copy = hero!.ReadFields<HomepageHero>() ?? new HomepageHero();
            hero.Update(copy with { PortraitId = input.PortraitId }, now);
            if (db.Entry(hero).State != EntityState.Added)
                db.Entry(hero).Property(x => x.UpdatedAtUtc).IsModified = true;

            try
            {
                await db.SaveChangesAsync(ct);
                await transaction.CommitAsync(ct);
            }
            catch (DbUpdateConcurrencyException)
            {
                throw new HomepagePortraitConflictException();
            }
        }

        var refresh = await cache.RefreshAfterCommitAsync([HomepageQuery.ContentGroup(culture)]);
        return refresh.Failed > 0;
    }

    internal async Task<ProjectImage?> ReadAttachedAsync(HomepageContent? hero, Guid? id, CancellationToken ct)
    {
        if (hero is null || id is null)
            return null;

        var image = await Portraits(hero.Culture).AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == id && x.HomepageContentId == hero.Id, ct);
        return image is null ? null : ProjectMediaService.Describe(image);
    }

    private async Task<ProjectMedia?> FindVisibleAsync(string culture, Guid id, Guid? previewToken, CancellationToken ct)
    {
        ValidateCulture(culture);
        var image = await Portraits(culture).AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        if (image is null)
            return null;

        if (image.HomepageContentId is { } ownerId)
        {
            var hero = await Hero(culture).AsNoTracking().SingleOrDefaultAsync(x => x.Id == ownerId, ct);
            return hero?.ReadFields<HomepageHero>()?.PortraitId == id ? image : null;
        }

        var staged = previewToken.HasValue && previewToken.Value == image.EditToken &&
            image.CreatedUtc > clock.GetUtcNow().AddHours(-24);
        return staged ? image : null;
    }

    private IQueryable<ProjectMedia> Portraits(string culture) =>
        db.Media.Where(x => x.HomepageCulture == culture && x.RetiredUtc == null);

    private IQueryable<HomepageContent> Hero(string culture)
    {
        ValidateCulture(culture);
        return db.HomepageContents.Where(x => x.Culture == culture && x.SectionKey == HomepageSectionKey.Hero);
    }

    private static void ValidateCulture(string culture)
    {
        if (!ContentRoutes.IsCulture(culture))
            throw new ArgumentException("Choose a supported homepage language.", nameof(culture));
    }

    private static void CheckVersion(HomepageContent? hero, byte[]? version)
    {
        if (hero is null ? version is not null : version is null || !hero.Version.SequenceEqual(version))
            throw new HomepagePortraitConflictException();
    }
}
