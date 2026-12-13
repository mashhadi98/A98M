using A98M.Application.Blog;
using A98M.Application.Caching;
using A98M.Domain.Blog;
using A98M.Infrastructure.Seeding;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace A98M.Infrastructure.Blog;

public sealed class BlogOptions
{
    public string Origin { get; init; } = "https://a98m.ir";
}

public static class BlogServices
{
    public static IServiceCollection AddA98MBlog(this IServiceCollection services)
    {
        services.AddDbContext<BlogContext>((provider, options) =>
        {
            var connection = provider.GetRequiredService<IConfiguration>().GetConnectionString("A98M")
                ?? throw new InvalidOperationException("Set ConnectionStrings:A98M before running the blog.");
            options.UseSqlServer(connection, sql =>
                sql.UseCompatibilityLevel(160).MigrationsHistoryTable("__BlogMigrationsHistory", "dbo"));
        });
        services.AddOptions<BlogOptions>().BindConfiguration("Blog")
            .Validate(options => Uri.TryCreate(options.Origin, UriKind.Absolute, out var origin) &&
                origin.Scheme == "https" && origin.AbsolutePath == "/" && origin.UserInfo.Length == 0 &&
                origin.Query.Length == 0 && origin.Fragment.Length == 0,
                "Blog:Origin must be an HTTPS origin without a path.").ValidateOnStart();

        services.AddScoped<IBlogAdministration, BlogAdministration>();
        services.AddScoped<IBlogMedia, BlogMediaService>();
        services.AddScoped<BlogReader>();
        services.AddScoped<IBlogPublicData>(provider => provider.GetRequiredService<BlogReader>());
        services.AddScoped<IBlogHomepageArticles>(provider => provider.GetRequiredService<BlogReader>());
        services.AddScoped<IContentCacheLoader<BlogQuery, BlogPage>>(provider => provider.GetRequiredService<BlogReader>());
        services.AddScoped<IContentCacheLoader<BlogSitemapQuery, BlogSitemap>>(provider => provider.GetRequiredService<BlogReader>());
        services.AddScoped<IModuleSeeder, BlogSeeder>();
        services.AddHostedService<BlogMediaMaintenance>();
        return services;
    }
}

internal sealed class BlogSeeder(BlogContext db, IHostEnvironment environment, IContentCache cache) : IModuleSeeder
{
    public async Task SeedAsync(CancellationToken ct)
    {
        if (!environment.IsDevelopment())
            return;

        if ((await db.Database.GetPendingMigrationsAsync(ct)).Any())
            throw new InvalidOperationException("Apply the Blog migrations before seeding Blog.");

        var changed = false;
        await using (var transaction = await db.AcquireWriteAsync(ct))
        {
            foreach (var (culture, name, slug) in new[] { ("fa", "عمومی", "عمومی"), ("en", "General", "general") })
            {
                if (await db.Urls.FindAsync([culture, BlogKind.Category, slug], ct) is not null)
                    continue;
                var id = Guid.NewGuid();
                db.Categories.Add(new BlogCategory { Id = id, Culture = culture, Name = name, Slug = slug });
                db.Urls.Add(new BlogUrl { Culture = culture, Kind = BlogKind.Category, Slug = slug, TargetId = id, Current = true });
                changed = true;
            }
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }
        if (changed)
            await cache.RefreshAfterCommitAsync(BlogCache.Groups);
    }
}
