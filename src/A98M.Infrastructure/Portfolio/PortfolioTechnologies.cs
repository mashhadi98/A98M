using System.Text;
using A98M.Domain.Portfolio;
using Microsoft.EntityFrameworkCore;

namespace A98M.Infrastructure.Portfolio;

internal sealed class PortfolioTechnologies(PortfolioContext db)
{
    public async Task<IReadOnlyList<string>> NamesAsync(CancellationToken ct) =>
        await db.Technologies.AsNoTracking().OrderBy(x => x.Name).Select(x => x.Name).ToListAsync(ct);

    // Both callers hold the Portfolio write lock while resolving or creating shared names.
    public async Task<IReadOnlyList<Technology>> ResolveAsync(IReadOnlyList<string> labels,
        Func<Exception> invalidName, CancellationToken ct)
    {
        var names = labels.Where(label => !string.IsNullOrWhiteSpace(label))
            .Select(label => string.Join(' ', label.Normalize(NormalizationForm.FormKC)
                .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)))
            .Where(name => name.Length > 0).DistinctBy(name => name.ToUpperInvariant()).ToArray();
        var keys = names.Select(name => name.ToUpperInvariant()).ToArray();
        if (names.Any(name => name.Length > 100) || keys.Any(key => key.Length > 100))
            throw invalidName();

        var technologies = await db.Technologies.Where(x => keys.Contains(x.NormalizedName))
            .ToDictionaryAsync(x => x.NormalizedName, ct);
        var resolved = new List<Technology>(names.Length);
        for (var position = 0; position < names.Length; position++)
        {
            if (!technologies.TryGetValue(keys[position], out var technology))
            {
                technology = new Technology { Id = Guid.NewGuid(), Name = names[position], NormalizedName = keys[position] };
                db.Technologies.Add(technology);
            }
            resolved.Add(technology);
        }
        return resolved;
    }
}
