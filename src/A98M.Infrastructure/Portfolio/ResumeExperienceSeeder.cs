using System.Globalization;
using A98M.Application.Caching;
using A98M.Application.Portfolio;
using A98M.Domain.Portfolio;
using A98M.Infrastructure.Seeding;
using Microsoft.EntityFrameworkCore;

namespace A98M.Infrastructure.Portfolio;

internal sealed class ResumeExperienceSeeder(PortfolioContext db, PortfolioTechnologies technologies, IContentCache cache)
    : IModuleSeeder
{
    public async Task SeedAsync(CancellationToken ct)
    {
        var changed = new HashSet<string>();
        await using (var transaction = await db.AcquireWriteAsync(ct))
        {
            var existing = await db.WorkExperiences.ToListAsync(ct);
            var pending = new List<ResumeExperienceSeed>();

            foreach (var seed in ResumeExperienceSeed.Entries)
            {
                var companyKeys = seed.Aliases.Append(seed.Company).Select(CompanyKey).ToArray();
                var matches = existing.Where(item => item.Culture == seed.Culture &&
                    (item.Id == seed.Id || companyKeys.Contains(CompanyKey(item.Company))))
                    .ToArray();
                if (matches.Length == 0)
                    pending.Add(seed);
                else if (matches.Length == 1 && seed.End is null && matches[0].EndMonth is not null)
                {
                    // The owner confirmed that the current role is still ongoing.
                    matches[0].EndMonth = null;
                    changed.Add(seed.Culture);
                }
            }

            if (pending.Count > 0)
            {
                var labels = pending.SelectMany(seed => seed.Technologies).ToArray();
                var resolved = (await technologies.ResolveAsync(labels,
                    () => new InvalidOperationException("A résumé technology exceeds the maximum length."), ct))
                    .ToDictionary(item => item.NormalizedName);
                var orders = existing.GroupBy(item => item.Culture)
                    .ToDictionary(group => group.Key, group => group.Max(item => item.SortOrder) + 1);
                foreach (var seed in pending)
                {
                    var order = orders.GetValueOrDefault(seed.Culture);
                    orders[seed.Culture] = order + 1;
                    db.WorkExperiences.Add(new WorkExperience
                    {
                        Id = seed.Id,
                        Culture = seed.Culture,
                        Company = seed.Company,
                        Title = seed.Title,
                        StartMonth = ReadMonth(seed.Culture, seed.Start),
                        EndMonth = seed.End is { } end ? ReadMonth(seed.Culture, end) : null,
                        Summary = seed.Summary,
                        MarkdownDetails = seed.Details,
                        SortOrder = order,
                        AnchorKey = ExperienceRoutes.Anchor(seed.Id),
                        Technologies = seed.Technologies.Select((label, index) => new ExperienceTechnology
                        {
                            ExperienceId = seed.Id, Technology = resolved[label.ToUpperInvariant()], Position = index
                        }).ToList()
                    });
                    changed.Add(seed.Culture);
                }
            }

            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }

        foreach (var culture in changed)
            await cache.RefreshAfterCommitAsync(ExperienceCache.Groups(culture));
    }

    private static string CompanyKey(string company) =>
        string.Concat(company.Replace('ي', 'ی').Replace('ك', 'ک').Where(char.IsLetterOrDigit)).ToUpperInvariant();

    private static DateOnly ReadMonth(string culture, (int Year, int Month) value)
    {
        if (ExperienceCalendar.TryMonth(culture, value.Year.ToString(CultureInfo.InvariantCulture), value.Month, out var date))
            return date;
        throw new InvalidOperationException("The résumé seed contains an invalid month.");
    }
}
