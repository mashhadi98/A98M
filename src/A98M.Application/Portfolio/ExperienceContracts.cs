using A98M.Application.Caching;
using A98M.Domain.Portfolio;

namespace A98M.Application.Portfolio;

public static class ExperienceRoutes
{
    public static string Resume(string culture) => $"/{culture}/resume";
    public static string Anchor(Guid id) => $"experience-{id:D}";
}

public sealed record ExperienceInput(Guid? Id, string Culture, string Company, string Title,
    DateOnly StartMonth, DateOnly? EndMonth, string Summary, string? MarkdownDetails,
    IReadOnlyList<string> Technologies, byte[]? Version);
public sealed record ExperienceList(int Page, int Total, IReadOnlyList<WorkExperience> Items);
public sealed record ExperienceChange(Guid Id, bool CacheRefreshFailed);

public sealed class ExperienceValidationException(string field, string message) : Exception(message)
{
    public string Field { get; } = field;
}

public interface IExperienceAdministration
{
    Task<ExperienceList> ListAsync(string? culture, string? search, int page, CancellationToken ct);
    Task<WorkExperience?> FindAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<string>> TechnologyNamesAsync(CancellationToken ct);
    Task<ExperienceChange> SaveAsync(ExperienceInput input, CancellationToken ct);
    Task<ExperienceChange> DeleteAsync(Guid id, byte[] version, CancellationToken ct);
}

public static class ExperienceCache
{
    public static IReadOnlyCollection<ContentCacheGroup> Groups(string culture) => [new("Portfolio", "experiences", culture)];
}

public sealed record CareerJourneyQuery(string Culture) : IContentCacheQuery<ExperienceResult>
{
    public string CacheKey => Culture;
    public IReadOnlyCollection<ContentCacheGroup> Groups => ExperienceCache.Groups(Culture);
}

public sealed record ResumeExperiencesQuery(string Culture) : IContentCacheQuery<ExperienceResult>
{
    public string CacheKey => Culture;
    public IReadOnlyCollection<ContentCacheGroup> Groups => ExperienceCache.Groups(Culture);
}

public sealed record ExperienceItem(string AnchorKey, string Company, string Title, DateOnly StartMonth,
    DateOnly? EndMonth, string Summary, string? MarkdownDetails, IReadOnlyList<string> Technologies);
public sealed record ExperienceResult(IReadOnlyList<ExperienceItem> Items);
