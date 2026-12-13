using A98M.Application.Caching;
using A98M.Application.Portfolio;
using A98M.Domain.Portfolio;
using Microsoft.EntityFrameworkCore;

namespace A98M.Infrastructure.Portfolio;

internal sealed class ExperienceReader(PortfolioContext db) :
    IContentCacheLoader<CareerJourneyQuery, ExperienceResult>,
    IContentCacheLoader<ResumeExperiencesQuery, ExperienceResult>
{
    public Task<ExperienceResult> LoadAsync(CareerJourneyQuery query, CancellationToken ct) =>
        ReadAsync(query.Culture, resume: false, ct);

    public Task<ExperienceResult> LoadAsync(ResumeExperiencesQuery query, CancellationToken ct) =>
        ReadAsync(query.Culture, resume: true, ct);

    internal static IOrderedQueryable<WorkExperience> NewestFirst(IQueryable<WorkExperience> query) =>
        query.OrderByDescending(item => item.StartMonth).ThenBy(item => item.SortOrder).ThenBy(item => item.Id);

    private async Task<ExperienceResult> ReadAsync(string culture, bool resume, CancellationToken ct)
    {
        var ordered = NewestFirst(db.WorkExperiences.AsNoTracking().Where(item => item.Culture == culture));
        var selected = resume ? ordered : ordered.Take(2);
        var limit = resume ? int.MaxValue : 3;
        var items = await selected.Select(item =>
            new ExperienceItem(item.AnchorKey, item.Company, item.Title, item.StartMonth, item.EndMonth, item.Summary,
                resume ? item.MarkdownDetails : null, item.Technologies.OrderBy(link => link.Position)
                    .Take(limit).Select(link => link.Technology.Name).ToArray())).ToListAsync(ct);
        return new ExperienceResult(items.ToArray());
    }
}
