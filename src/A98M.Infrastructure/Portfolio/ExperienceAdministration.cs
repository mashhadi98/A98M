using A98M.Application.Caching;
using A98M.Application.Portfolio;
using A98M.Application.Technical;
using A98M.Domain.Portfolio;
using Microsoft.EntityFrameworkCore;

namespace A98M.Infrastructure.Portfolio;

internal sealed class ExperienceAdministration(
    PortfolioContext db, PortfolioTechnologies technologies, IContentCache cache) : IExperienceAdministration
{
    private const int PageSize = 20;

    public async Task<ExperienceList> ListAsync(string? culture, string? search, int page, CancellationToken ct)
    {
        var query = db.WorkExperiences.AsNoTracking().AsQueryable();
        if (culture is "fa" or "en")
            query = query.Where(item => item.Culture == culture);
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(item => item.Title.Contains(search) || item.Company.Contains(search));

        var total = await query.CountAsync(ct);
        page = Math.Clamp(page, 1, Math.Max(1, (int)Math.Ceiling(total / (double)PageSize)));
        var items = await ExperienceReader.NewestFirst(query).Skip((page - 1) * PageSize).Take(PageSize).ToListAsync(ct);
        return new ExperienceList(page, total, items);
    }

    public Task<WorkExperience?> FindAsync(Guid id, CancellationToken ct) => db.WorkExperiences.AsNoTracking()
        .Include(item => item.Technologies).ThenInclude(link => link.Technology)
        .SingleOrDefaultAsync(item => item.Id == id, ct);

    public Task<IReadOnlyList<string>> TechnologyNamesAsync(CancellationToken ct) => technologies.NamesAsync(ct);

    public Task<ExperienceChange> SaveAsync(ExperienceInput input, CancellationToken ct) => WriteAsync(async () =>
    {
        if (!ContentRoutes.IsCulture(input.Culture))
            throw new ExperienceValidationException("Culture", "Choose Persian or English.");
        if (!ExperienceCalendar.IsMonth(input.Culture, input.StartMonth))
            throw new ExperienceValidationException("StartYear", "Enter a valid start month and year.");
        if (input.EndMonth is { } end &&
            (!ExperienceCalendar.IsMonth(input.Culture, end) || end < input.StartMonth))
            throw new ExperienceValidationException("EndYear", "The end month must be on or after the start month.");

        WorkExperience item;
        if (input.Id is { } id)
        {
            item = await db.WorkExperiences.Include(x => x.Technologies).SingleOrDefaultAsync(x => x.Id == id, ct)
                ?? throw Missing();
            CheckVersion(item.Version, input.Version);
            if (item.Culture != input.Culture)
                throw new ExperienceValidationException("Culture", "The language of an existing experience cannot be changed.");

            // Advance the row version even if only technology links change.
            db.Entry(item).Property(x => x.Summary).IsModified = true;
        }
        else
        {
            var idForNew = Guid.NewGuid();
            var lastOrder = await db.WorkExperiences.Where(x => x.Culture == input.Culture)
                .MaxAsync(x => (int?)x.SortOrder, ct) ?? -1;
            item = new WorkExperience
            {
                Id = idForNew, Culture = input.Culture, AnchorKey = ExperienceRoutes.Anchor(idForNew),
                SortOrder = lastOrder + 1
            };
            db.WorkExperiences.Add(item);
        }

        item.Company = ReadText(input.Company, "Company", 160, required: true)!;
        item.Title = ReadText(input.Title, "Title", 160, required: true)!;
        item.Summary = ReadText(input.Summary, "Summary", 500, required: true)!;
        item.MarkdownDetails = ReadText(input.MarkdownDetails, "MarkdownDetails", 200_000);
        item.StartMonth = input.StartMonth;
        item.EndMonth = input.EndMonth;
        await SetTechnologiesAsync(item, input.Technologies, ct);
        return item;
    }, ct);

    public Task<ExperienceChange> DeleteAsync(Guid id, byte[] version, CancellationToken ct) => WriteAsync(async () =>
    {
        var item = await db.WorkExperiences.SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw Missing();
        CheckVersion(item.Version, version);
        db.WorkExperiences.Remove(item);
        return item;
    }, ct);

    private async Task<ExperienceChange> WriteAsync(Func<Task<WorkExperience>> change, CancellationToken ct)
    {
        WorkExperience item;
        await using (var transaction = await db.AcquireWriteAsync(ct))
        {
            item = await change();
            try
            {
                await db.SaveChangesAsync(ct);
                await transaction.CommitAsync(ct);
            }
            catch (DbUpdateConcurrencyException)
            {
                throw Changed();
            }
        }

        var refreshed = await cache.RefreshAfterCommitAsync(ExperienceCache.Groups(item.Culture));
        return new ExperienceChange(item.Id, refreshed.Failed > 0);
    }

    private async Task SetTechnologiesAsync(WorkExperience item, IReadOnlyList<string> labels, CancellationToken ct)
    {
        var requested = await technologies.ResolveAsync(labels,
            () => new ExperienceValidationException("Technologies", "Use at most 100 characters per technology."), ct);
        var links = item.Technologies.ToDictionary(x => x.TechnologyId);
        for (var index = 0; index < requested.Count; index++)
        {
            var technology = requested[index];
            if (links.Remove(technology.Id, out var link))
                link.Position = index;
            else
                item.Technologies.Add(new ExperienceTechnology
                {
                    ExperienceId = item.Id, Technology = technology, TechnologyId = technology.Id, Position = index
                });
        }

        db.ExperienceTechnologies.RemoveRange(links.Values);
    }

    private static string? ReadText(string? value, string field, int limit, bool required = false)
    {
        var text = value?.Trim();
        if (text?.Length > limit)
            throw new ExperienceValidationException(field, $"Use at most {limit} characters.");
        if (!string.IsNullOrEmpty(text))
            return text;
        if (required)
            throw new ExperienceValidationException(field, "This field is required.");
        return null;
    }

    private static void CheckVersion(byte[] current, byte[]? sent)
    {
        if (sent is null || !current.AsSpan().SequenceEqual(sent))
            throw Changed();
    }

    private static ExperienceValidationException Missing() => new("", "This experience no longer exists.");
    private static ExperienceValidationException Changed() =>
        new("", "This experience changed in another session. Reload before saving.");
}
