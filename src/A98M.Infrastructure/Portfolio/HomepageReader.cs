using A98M.Application.Blog;
using A98M.Application.Caching;
using A98M.Application.Portfolio;
using A98M.Application.Technical;
using A98M.Domain.Portfolio;
using Microsoft.EntityFrameworkCore;

namespace A98M.Infrastructure.Portfolio;

internal sealed class HomepageReader(PortfolioContext db,
    IContentCacheLoader<FeaturedProjectsQuery, FeaturedProjectsResult> projects,
    IContentCacheLoader<CareerJourneyQuery, ExperienceResult> experiences, IBlogHomepageArticles articles,
    HomepagePortraitService portraits)
    : IContentCacheLoader<HomepageQuery, HomepageResult>
{
    public async Task<HomepageResult> LoadAsync(HomepageQuery query, CancellationToken ct)
    {
        var culture = query.Culture;
        if (!ContentRoutes.IsCulture(culture))
            throw new ArgumentException("Choose a supported homepage language.", nameof(query));

        var sections = await db.HomepageContents.AsNoTracking().Where(x => x.Culture == culture)
            .ToDictionaryAsync(x => x.SectionKey, ct);
        var expertise = await db.HomepageExpertiseCards.AsNoTracking().Where(x => x.Culture == culture)
            .OrderBy(x => x.SortOrder).ToListAsync(ct);
        var services = await db.HomepageServiceCards.AsNoTracking().Where(x => x.Culture == culture)
            .OrderBy(x => x.SortOrder).Select(x => new ServiceCard(x.Title, x.Summary, x.Icon)).ToListAsync(ct);
        var stats = await db.HomepageStats.AsNoTracking().Where(x => x.Culture == culture)
            .OrderBy(x => x.SortOrder).Select(x => new AboutStat(x.Label, x.Value)).ToListAsync(ct);

        var featured = await projects.LoadAsync(new(culture), ct);
        var career = await experiences.LoadAsync(new(culture), ct);
        var latest = await articles.ReadLatestAsync(culture, ct);
        var hero = Fields(HomepageSectionKey.Hero, new HomepageHero());
        var portrait = await portraits.ReadAttachedAsync(sections.GetValueOrDefault(HomepageSectionKey.Hero), hero.PortraitId, ct);

        return new HomepageResult(culture, hero,
            new(Copy(HomepageSectionKey.Expertise), expertise
                .Select(x => new ExpertiseCard(x.Title, x.Summary, x.Icon, x.ReadTags(), x.LinkUrl)).ToArray()),
            new(Copy(HomepageSectionKey.CaseStudies), featured.Items),
            new(Copy(HomepageSectionKey.FeaturedArticles), latest.Items),
            new(Copy(HomepageSectionKey.CareerJourney), career.Items),
            new(Copy(HomepageSectionKey.Services), services),
            Fields(HomepageSectionKey.AboutMe, new HomepageAbout()), stats,
            Fields(HomepageSectionKey.ContactCta, new HomepageContact()), latest.NextPublicationAtUtc, portrait);

        T Fields<T>(HomepageSectionKey key, T empty) where T : HomepageCopy =>
            sections.GetValueOrDefault(key)?.ReadFields<T>() ?? empty;

        HomepageCopy Copy(HomepageSectionKey key) => Fields(key, new HomepageCopy());
    }
}
