using A98M.Application.Blog;
using A98M.Application.Technical;
using A98M.Domain.Blog;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace A98M.Infrastructure.Blog;

internal sealed class BlogMediaService(
    BlogContext db, IImageProcessor processor, IFileStore files, TimeProvider clock) : IBlogMedia
{
    public async Task<BlogImage> UploadAsync(Guid editToken, Stream content, CancellationToken ct)
    {
        if (editToken == Guid.Empty)
            throw new BlogValidationException("Images", "Reload the edit form before uploading.");
        var variants = await processor.CreateWebpVariantsAsync(content, ct);
        var image = new BlogMedia { Id = Guid.NewGuid(), EditToken = editToken, CreatedUtc = clock.GetUtcNow() };
        try
        {
            foreach (var variant in variants)
            {
                using var buffer = new MemoryStream(variant.Content, writable: false);
                var key = await files.SaveAsync(buffer, ct);
                image.Variants.Add(new BlogMediaVariant { Width = variant.Width, Height = variant.Height, FileKey = key });
            }

            await using var transaction = await db.AcquireWriteAsync(ct);
            var pending = await db.Media.CountAsync(x => x.EditToken == editToken && x.OwnerId == null &&
                                                       x.RetiredUtc == null, ct);
            if (pending >= 40)
                throw new BlogValidationException("Images", "Save the current edit before uploading more images.");
            db.Media.Add(image);
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }
        catch
        {
            foreach (var variant in image.Variants)
                files.Delete(variant.FileKey);
            throw;
        }

        return Describe(image);
    }

    public async Task<BlogImageFile?> ResolveAsync(Guid id, int? width, bool allowPrivate, CancellationToken ct)
    {
        var image = await db.Media.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id && x.RetiredUtc == null, ct);
        if (image is null || (!allowPrivate && !await HasPublicOwnerAsync(image, ct)))
            return null;
        if (image.OwnerId is null && image.CreatedUtc <= clock.GetUtcNow().AddHours(-24))
            return null;

        var variant = width is null
            ? image.Variants.MaxBy(x => x.Width)
            : image.Variants.SingleOrDefault(x => x.Width == width);
        return variant is null ? null : new BlogImageFile(variant.FileKey, variant.Width);
    }

    private Task<bool> HasPublicOwnerAsync(BlogMedia image, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        return image.OwnerKind switch
        {
            BlogKind.Article => db.Articles.AnyAsync(x => x.Id == image.OwnerId &&
                x.Status == PublicationStatus.Published && x.PublishAtUtc <= now, ct),
            BlogKind.Category => db.Categories.AnyAsync(x => x.Id == image.OwnerId, ct),
            BlogKind.Tag => db.Tags.AnyAsync(x => x.Id == image.OwnerId, ct),
            BlogKind.Landing => db.Landings.AnyAsync(x => x.Id == image.OwnerId, ct),
            _ => Task.FromResult(false)
        };
    }

    internal static BlogImage Describe(BlogMedia image) => new(image.Id, image.Alt, image.Caption,
        image.Variants.OrderBy(x => x.Width).Select(x => new BlogImageSize(x.Width, x.Height)).ToArray());
}

internal sealed class BlogMediaMaintenance(IServiceScopeFactory scopes, TimeProvider clock,
    ILogger<BlogMediaMaintenance> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1), clock);
        do
        {
            try
            {
                await CleanBatchAsync(stoppingToken);
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning("Blog media cleanup encountered {FailureType}", exception.GetType().Name);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task CleanBatchAsync(CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<BlogContext>();
        if ((await db.Database.GetPendingMigrationsAsync(ct)).Any())
            return;

        var files = scope.ServiceProvider.GetRequiredService<IFileStore>();
        var expires = clock.GetUtcNow().AddHours(-24);
        await using var transaction = await db.AcquireWriteAsync(ct);
        var images = await db.Media.Where(x => x.RetiredUtc != null || (x.OwnerId == null && x.CreatedUtc <= expires))
            .OrderBy(x => x.CreatedUtc).Take(100).ToListAsync(ct);
        foreach (var image in images)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                foreach (var variant in image.Variants)
                    files.Delete(variant.FileKey);
                db.Media.Remove(image);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                logger.LogWarning("Blog media cleanup will retry after {FailureType}", exception.GetType().Name);
            }
        }
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }
}
