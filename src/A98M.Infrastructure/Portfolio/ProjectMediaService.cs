using A98M.Application.Portfolio;
using A98M.Application.Technical;
using A98M.Domain.Portfolio;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace A98M.Infrastructure.Portfolio;

internal sealed class ProjectMediaService(PortfolioContext db, IImageProcessor processor, IFileStore files,
    TimeProvider clock, ILogger<ProjectMediaService> logger) : IProjectMedia
{
    public async Task<IReadOnlyList<ProjectImage>> ListAsync(Guid? owner, Guid editToken, CancellationToken ct)
    {
        var cutoff = clock.GetUtcNow().AddHours(-24);
        var images = await db.Media.AsNoTracking().Where(x => x.HomepageCulture == null && x.RetiredUtc == null &&
            ((owner != null && (x.ProjectId == owner || x.ListingId == owner)) ||
             (x.ProjectId == null && x.ListingId == null && x.EditToken == editToken && x.CreatedUtc > cutoff)))
            .OrderBy(x => x.CreatedUtc).ToListAsync(ct);
        return images.Select(Describe).ToArray();
    }

    public Task<ProjectImage> UploadAsync(Guid editToken, Stream content, CancellationToken ct) =>
        StageAsync(null, editToken, content, ct);

    internal async Task<ProjectImage> StageAsync(string? homepageCulture, Guid editToken, Stream content, CancellationToken ct)
    {
        if (editToken == Guid.Empty)
            throw new ProjectValidationException("Images", "Reload the edit form before uploading.");

        var variants = await processor.CreateWebpVariantsAsync(content, ct);
        var image = new ProjectMedia
        {
            Id = Guid.NewGuid(), EditToken = editToken, HomepageCulture = homepageCulture, CreatedUtc = clock.GetUtcNow()
        };
        try
        {
            foreach (var variant in variants)
            {
                using var buffer = new MemoryStream(variant.Content, writable: false);
                var key = await files.SaveAsync(buffer, ct);
                image.Variants.Add(new ProjectMediaVariant { Width = variant.Width, Height = variant.Height, FileKey = key });
            }

            await using var transaction = await db.AcquireWriteAsync(ct);
            var pending = await db.Media.CountAsync(x => x.EditToken == editToken && x.HomepageCulture == homepageCulture &&
                x.ProjectId == null && x.ListingId == null && x.HomepageContentId == null && x.RetiredUtc == null, ct);
            if (pending >= 40)
                throw new ProjectValidationException("Images", "Save the current edit before uploading more images.");
            db.Media.Add(image);
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }
        catch
        {
            DeleteFiles(image);
            throw;
        }

        return Describe(image);
    }

    public async Task<string?> ResolveAsync(Guid id, int? width, bool allowPrivate, CancellationToken ct)
    {
        var image = await db.Media.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == id && x.HomepageCulture == null && x.RetiredUtc == null, ct);
        if (image is null)
            return null;

        var visible = image.ProjectId is { } projectId
            ? await db.Projects.AnyAsync(x => x.Id == projectId, ct)
            : image.ListingId is { } listingId && await db.Listings.AnyAsync(x => x.Id == listingId, ct);
        if (!visible && !(allowPrivate && image.ProjectId is null && image.ListingId is null &&
                         image.CreatedUtc > clock.GetUtcNow().AddHours(-24)))
            return null;

        return VariantFile(image, width);
    }

    internal async Task AttachAsync(Guid owner, bool isListing, Guid editToken, HashSet<Guid> selected,
        IReadOnlyDictionary<Guid, ProjectImageText> descriptions, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var cutoff = now.AddHours(-24);
        var images = await db.Media.Where(x => x.HomepageCulture == null && x.RetiredUtc == null &&
            ((isListing ? x.ListingId == owner : x.ProjectId == owner) ||
             (selected.Contains(x.Id) && x.ProjectId == null && x.ListingId == null &&
              x.EditToken == editToken && x.CreatedUtc > cutoff))).ToListAsync(ct);

        if (images.Count(x => selected.Contains(x.Id)) != selected.Count)
            throw new ProjectValidationException("Images", "An image has expired or belongs to another entry. Upload it again.");

        foreach (var image in images)
        {
            if (!selected.Contains(image.Id))
            {
                image.RetiredUtc = now;
                continue;
            }

            var text = descriptions.GetValueOrDefault(image.Id);
            image.Alt = ProjectAdministration.Required(text is null ? image.Alt : text.Alt, "Images", 250);
            image.Caption = ProjectAdministration.Optional(text is null ? image.Caption : text.Caption, "Images", 500);
            image.ProjectId = isListing ? null : owner;
            image.ListingId = isListing ? owner : null;
        }
    }

    internal Task RetireProjectAsync(Guid id, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        return db.Media.Where(x => x.ProjectId == id && x.RetiredUtc == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.RetiredUtc, now), ct);
    }

    internal async Task CleanBatchAsync(CancellationToken ct)
    {
        if ((await db.Database.GetPendingMigrationsAsync(ct)).Any())
            return;

        var cutoff = clock.GetUtcNow().AddHours(-24);
        await using var transaction = await db.AcquireWriteAsync(ct);
        var candidates = await db.Media.Where(x => x.RetiredUtc != null ||
            (x.ProjectId == null && x.ListingId == null && x.HomepageContentId == null && x.CreatedUtc <= cutoff))
            .OrderBy(x => x.CreatedUtc).Take(100).ToListAsync(ct);
        foreach (var image in candidates)
        {
            ct.ThrowIfCancellationRequested();
            if (DeleteFiles(image))
                db.Media.Remove(image);
        }
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    private bool DeleteFiles(ProjectMedia image)
    {
        try
        {
            foreach (var variant in image.Variants)
                files.Delete(variant.FileKey);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning("Portfolio media file could not be removed ({FailureType})", exception.GetType().Name);
            return false;
        }
    }

    internal static ProjectImage Describe(ProjectMedia image) => new(image.Id, image.Alt, image.Caption,
        image.Variants.OrderBy(x => x.Width).Select(x => new ProjectImageSize(x.Width, x.Height)).ToArray());

    internal static string? VariantFile(ProjectMedia image, int? width) =>
        (width is null ? image.Variants.MaxBy(x => x.Width) :
            image.Variants.SingleOrDefault(x => x.Width == width))?.FileKey;
}

internal sealed class PortfolioMediaMaintenance(IServiceScopeFactory scopes, TimeProvider clock,
    ILogger<PortfolioMediaMaintenance> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1), clock);
        do
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<ProjectMediaService>().CleanBatchAsync(stoppingToken);
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning("Portfolio media cleanup will retry after {FailureType}", exception.GetType().Name);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
