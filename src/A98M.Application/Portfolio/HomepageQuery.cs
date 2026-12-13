using A98M.Application.Blog;
using A98M.Application.Caching;
using A98M.Domain.Portfolio;

namespace A98M.Application.Portfolio;

public sealed record HomepageQuery(string Culture) : IContentCacheQuery<HomepageResult>
{
    public string CacheKey => Culture;
    public IReadOnlyCollection<ContentCacheGroup> Groups =>
        [ContentGroup(Culture), .. PortfolioCache.Groups, .. BlogCache.Groups, .. ExperienceCache.Groups(Culture)];

    public static ContentCacheGroup ContentGroup(string culture) => new("Portfolio", "homepage", culture);
}

public sealed record HomepageResult(string Culture, HomepageHero Hero, HomepageSection<ExpertiseCard> Expertise,
    HomepageSection<ProjectCard> CaseStudies, HomepageSection<BlogCard> FeaturedArticles,
    HomepageSection<ExperienceItem> CareerJourney, HomepageSection<ServiceCard> Services,
    HomepageAbout AboutMe, IReadOnlyList<AboutStat> AboutStats, HomepageContact ContactCta,
    DateTimeOffset? ExpiresAtUtc, ProjectImage? HeroPortrait) : IContentCacheExpiry;

public sealed record HomepageSection<T>(HomepageCopy Copy, IReadOnlyList<T> Items);
public sealed record ExpertiseCard(string Title, string Summary, string Icon, IReadOnlyList<string> Tags, string? LinkUrl);
public sealed record ServiceCard(string Title, string Summary, string Icon);
public sealed record AboutStat(string Label, string Value);
