using A98M.Application.Caching;
using A98M.Application.Portfolio;
using A98M.Domain.Portfolio;
using A98M.Infrastructure.Seeding;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace A98M.Infrastructure.Portfolio;

public static class PortfolioServices
{
    public static IServiceCollection AddA98MPortfolio(this IServiceCollection services)
    {
        services.AddDbContext<PortfolioContext>((provider, options) =>
        {
            var connection = provider.GetRequiredService<IConfiguration>().GetConnectionString("A98M")
                ?? throw new InvalidOperationException("Set ConnectionStrings:A98M before running Portfolio.");
            options.UseSqlServer(connection, sql => sql.UseCompatibilityLevel(160)
                .MigrationsHistoryTable("__PortfolioMigrationsHistory", "dbo"));
        });
        services.AddScoped<IProjectAdministration, ProjectAdministration>();
        services.AddScoped<PortfolioTechnologies>();
        services.AddScoped<IExperienceAdministration, ExperienceAdministration>();
        services.AddScoped<ExperienceReader>();
        services.AddScoped<IContentCacheLoader<CareerJourneyQuery, ExperienceResult>>(provider => provider.GetRequiredService<ExperienceReader>());
        services.AddScoped<IContentCacheLoader<ResumeExperiencesQuery, ExperienceResult>>(provider => provider.GetRequiredService<ExperienceReader>());
        services.AddScoped<ProjectMediaService>();
        services.AddScoped<IProjectMedia>(provider => provider.GetRequiredService<ProjectMediaService>());
        services.AddScoped<HomepagePortraitService>();
        services.AddScoped<IHomepagePortraits>(provider => provider.GetRequiredService<HomepagePortraitService>());
        services.AddScoped<PortfolioReader>();
        services.AddScoped<IContentCacheLoader<ProjectsQuery, ProjectPage>>(provider => provider.GetRequiredService<PortfolioReader>());
        services.AddScoped<IContentCacheLoader<FeaturedProjectsQuery, FeaturedProjectsResult>>(provider => provider.GetRequiredService<PortfolioReader>());
        services.AddScoped<IContentCacheLoader<ProjectSitemapQuery, ProjectSitemap>>(provider => provider.GetRequiredService<PortfolioReader>());
        services.AddScoped<IContentCacheLoader<HomepageQuery, HomepageResult>, HomepageReader>();
        services.AddScoped<IModuleSeeder, PortfolioSeeder>();
        services.AddScoped<IModuleSeeder, HomepageSeeder>();
        services.AddScoped<IModuleSeeder, ResumeExperienceSeeder>();
        services.AddHostedService<PortfolioMediaMaintenance>();
        return services;
    }
}

internal sealed class PortfolioSeeder(PortfolioContext db, IContentCache cache) : IModuleSeeder
{
    public async Task SeedAsync(CancellationToken ct)
    {
        if ((await db.Database.GetPendingMigrationsAsync(ct)).Any())
            throw new InvalidOperationException("Apply the Portfolio migrations before seeding Portfolio.");

        var changed = false;
        await using (var transaction = await db.AcquireWriteAsync(ct))
        {
            foreach (var culture in new[] { "fa", "en" })
            {
                if (await db.Listings.AnyAsync(x => x.Culture == culture, ct))
                    continue;

                db.Listings.Add(new ProjectListing { Id = Guid.NewGuid(), Culture = culture });
                changed = true;
            }
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }
        if (changed)
            await cache.RefreshAfterCommitAsync(PortfolioCache.Groups);
    }
}
