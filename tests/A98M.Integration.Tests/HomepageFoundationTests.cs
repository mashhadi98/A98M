using System.Net;
using A98M.Application.Blog;
using A98M.Application.Caching;
using A98M.Application.Portfolio;
using A98M.Domain.Blog;
using A98M.Domain.Portfolio;
using A98M.Infrastructure.Blog;
using A98M.Infrastructure.Portfolio;
using A98M.Infrastructure.Seeding;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace A98M.Integration.Tests;

public sealed partial class WebFoundationTests
{
    [Fact]
    public async Task HomepageMigrationPreservesContentAndSeedsMissingSectionsOnlyInDevelopment()
    {
        var connection = TestConnection();
        var storage = Directory.CreateTempSubdirectory("a98m-homepage-seed-");
        var now = new DateTimeOffset(2026, 8, 1, 0, 0, 0, TimeSpan.Zero);
        try
        {
            await using var identity = OpenDatabase(connection);
            await identity.Database.MigrateAsync();
            await using var blog = OpenBlog(connection);
            await blog.Database.MigrateAsync();
            await using var db = OpenPortfolio(connection);
            var previous = Assert.Single(db.Database.GetMigrations(), id => id.EndsWith("_AddWorkExperiences"));
            await db.Database.MigrateAsync(previous);
            var project = HomepageProject("en", 1, now);
            db.Projects.Add(project);
            await db.SaveChangesAsync();

            await db.Database.MigrateAsync();
            Assert.False(db.Database.HasPendingModelChanges());
            Assert.Equal(project.Slug, await db.Projects.Where(x => x.Id == project.Id).Select(x => x.Slug).SingleAsync());

            var settings = HomepageSettings(connection, storage);
            await using (var production = new TestSite(settings, environment: "Production"))
            {
                using var visitor = production.CreateClient(new WebApplicationFactoryClientOptions
                {
                    BaseAddress = new Uri("https://a98m.ir"),
                    AllowAutoRedirect = false
                });
                var fa = await ReadHomepageAsync(production, "fa");
                var en = await ReadHomepageAsync(production, "en");
                Assert.Null(fa.Hero.Title);
                Assert.Null(fa.AboutMe.Title);
                Assert.Null(fa.ContactCta.Title);
                Assert.Empty(fa.Expertise.Items);
                Assert.Empty(fa.CaseStudies.Items);
                Assert.Empty(fa.FeaturedArticles.Items);
                Assert.Empty(fa.CareerJourney.Items);
                Assert.Empty(fa.Services.Items);
                Assert.Empty(fa.AboutStats);
                Assert.Null(en.Hero.Title);
                Assert.Contains("هنوز سابقهٔ شغلی", WebUtility.HtmlDecode(await visitor.GetStringAsync("/fa")));
                Assert.Contains("No work experience", await visitor.GetStringAsync("/en"));
                await SeedModulesAsync(production);
                Assert.Empty(await db.HomepageContents.AsNoTracking().ToListAsync());
            }

            db.HomepageContents.Add(new("en", HomepageSectionKey.Hero, new HomepageHero("Existing introduction"), now));
            db.HomepageContents.Add(new("en", HomepageSectionKey.Services, new HomepageCopy("Existing empty services"), now));
            await db.SaveChangesAsync();

            await using var development = new TestSite(settings, new BlogClock(now), "Development");
            Assert.Null((await ReadHomepageAsync(development, "fa")).Hero.Title);
            await SeedModulesAsync(development);
            var faSeeded = await ReadHomepageAsync(development, "fa");
            Assert.Equal("توسعهٔ بک‌اند", faSeeded.Hero.Title);
            Assert.Equal("/fa/resume", faSeeded.Hero.PrimaryCta?.Url);
            Assert.Equal(4, faSeeded.Expertise.Items.Count);
            Assert.Equal(4, faSeeded.Services.Items.Count);
            Assert.Equal(3, faSeeded.AboutStats.Count);
            var enSeeded = await ReadHomepageAsync(development, "en");
            Assert.Equal("Existing introduction", enSeeded.Hero.Title);
            Assert.Equal("Existing empty services", enSeeded.Services.Copy.Title);
            Assert.Empty(enSeeded.Services.Items);
            Assert.Equal("Backend Development", enSeeded.Expertise.Items[0].Title);

            var sectionIds = await db.HomepageContents.AsNoTracking().OrderBy(x => x.Id).Select(x => x.Id).ToArrayAsync();
            Assert.Equal(16, sectionIds.Length);
            await SeedModulesAsync(development);
            Assert.Equal(sectionIds, await db.HomepageContents.AsNoTracking().OrderBy(x => x.Id).Select(x => x.Id).ToArrayAsync());
            Assert.Equal(8, await db.HomepageExpertiseCards.CountAsync());
            Assert.Equal(4, await db.HomepageServiceCards.CountAsync());
            Assert.Equal(6, await db.HomepageStats.CountAsync());
        }
        finally
        {
            await using var cleanup = OpenDatabase(connection);
            await cleanup.Database.EnsureDeletedAsync();
            storage.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task HomepageUsesLocalizedLimitsAndRefreshesAfterChangesAndScheduledPublication()
    {
        var connection = TestConnection();
        var storage = Directory.CreateTempSubdirectory("a98m-homepage-query-");
        var now = new DateTimeOffset(2026, 8, 1, 0, 0, 0, TimeSpan.Zero);
        var clock = new BlogClock(now);
        try
        {
            await using var identity = OpenDatabase(connection);
            await identity.Database.MigrateAsync();
            await using var db = OpenPortfolio(connection);
            await db.Database.MigrateAsync();
            await using var blog = OpenBlog(connection);
            await blog.Database.MigrateAsync();

            var enProjects = Enumerable.Range(1, 4).Select(n => HomepageProject("en", n, now)).ToArray();
            var faProject = HomepageProject("fa", 1, now);
            db.Projects.AddRange(enProjects.Append(faProject));
            db.Featured.AddRange(new FeaturedProject { ProjectId = faProject.Id, Culture = "fa", Position = 1 });
            await db.SaveChangesAsync();

            var enCategory = new BlogCategory { Id = Guid.NewGuid(), Culture = "en", Name = "Technical", Slug = "technical" };
            var faCategory = new BlogCategory { Id = Guid.NewGuid(), Culture = "fa", Name = "فنی", Slug = "فنی" };
            blog.Categories.AddRange(enCategory, faCategory);
            var latest = HomepageArticle(enCategory, "latest", now);
            latest.Tags = new[] { "alpha", "beta", "gamma" }.Select(name => new BlogArticleTag
            {
                Tag = new BlogTag { Id = Guid.NewGuid(), Culture = "en", Name = name, Slug = name }
            }).ToList();
            blog.Articles.AddRange(latest, HomepageArticle(enCategory, "second", now.AddDays(-1)),
                HomepageArticle(enCategory, "third", now.AddDays(-2)), HomepageArticle(enCategory, "fourth", now.AddDays(-3)),
                HomepageArticle(enCategory, "draft", null), HomepageArticle(enCategory, "scheduled", now.AddMinutes(2)),
                HomepageArticle(faCategory, "fa-latest", now), HomepageArticle(faCategory, "fa-scheduled", now.AddMinutes(1)));
            blog.ArticleViews.Add(new BlogArticleViews { ArticleId = latest.Id, Count = 41 });
            await blog.SaveChangesAsync();

            var settings = HomepageSettings(connection, storage);
            settings["ContactSettings:GithubUrl"] = "https://example.test/profile";
            await using var site = new TestSite(settings, clock);
            using var visitor = CreateClient(site);
            await using var scope = site.Services.CreateAsyncScope();
            var projects = scope.ServiceProvider.GetRequiredService<IProjectAdministration>();
            var experiences = scope.ServiceProvider.GetRequiredService<IExperienceAdministration>();
            var articles = scope.ServiceProvider.GetRequiredService<IBlogAdministration>();
            var order = await projects.OrderAsync("en", default);
            await projects.SaveOrderAsync("en", [enProjects[2].Id, enProjects[0].Id, enProjects[1].Id],
                order.FeaturedVersion, featured: true, default);
            var english = await experiences.SaveAsync(HomepageExperience("en", 4), default);
            var recent = await experiences.SaveAsync(HomepageExperience("fa", 3), default);
            var older = await experiences.SaveAsync(HomepageExperience("fa", 1), default);
            await experiences.SaveAsync(HomepageExperience("fa", 2), default);

            var en = await ReadHomepageAsync(site, "en");
            var fa = await ReadHomepageAsync(site, "fa");
            Assert.Same(en, await ReadHomepageAsync(site, "en"));
            Assert.Equal(["en-3", "en-1", "en-2"], en.CaseStudies.Items.Select(x => x.Slug));
            Assert.Equal("fa-1", Assert.Single(fa.CaseStudies.Items).Slug);
            Assert.Equal(["latest", "second", "third"], en.FeaturedArticles.Items.Select(x => x.Slug));
            Assert.Equal(["alpha", "beta"], en.FeaturedArticles.Items[0].Tags.Select(x => x.Name));
            Assert.Equal("fa-latest", Assert.Single(fa.FeaturedArticles.Items).Slug);
            Assert.Equal(now.AddMinutes(2), en.ExpiresAtUtc);
            Assert.Equal(now.AddMinutes(1), fa.ExpiresAtUtc);
            Assert.Equal(["fa job 3", "fa job 2"], fa.CareerJourney.Items.Select(x => x.Title));
            Assert.Equal(3, fa.CareerJourney.Items[0].Technologies.Count);
            Assert.Equal(ExperienceRoutes.Anchor(english.Id), Assert.Single(en.CareerJourney.Items).AnchorKey);
            var faHtml = WebUtility.HtmlDecode(await visitor.GetStringAsync("/fa"));
            var enHtml = WebUtility.HtmlDecode(await visitor.GetStringAsync("/en"));
            AssertHomepageSections(faHtml, "fa", "rtl");
            AssertHomepageSections(enHtml, "en", "ltr");
            Assert.Contains("/fa/resume#" + ExperienceRoutes.Anchor(recent.Id), faHtml);
            Assert.Contains("هنوز خدماتی ثبت نشده است.", faHtml);
            Assert.Contains("data-contact-form", enHtml);
            Assert.Contains("action=\"/en/contact\"", enHtml);
            var footer = enHtml[enHtml.IndexOf("<footer", StringComparison.Ordinal)..];
            Assert.Contains("href=\"https://example.test/profile\"", footer);
            Assert.DoesNotContain("LinkedIn", footer);
            Assert.DoesNotContain("mailto:", footer);
            Assert.Contains("41 views", enHtml);
            Assert.Contains("0 views", enHtml);
            Assert.Contains("href=\"/en/blog/latest\"", enHtml);
            Assert.DoesNotContain("href=\"/en/blog/fourth\"", enHtml);
            Assert.DoesNotContain("href=\"/en/blog/draft\"", enHtml);
            Assert.DoesNotContain("href=\"/fa/blog/fa-latest\"", enHtml);
            var metrics = scope.ServiceProvider.GetRequiredService<IBlogPublicData>();
            Assert.Equal(42, await metrics.CountViewAsync(latest.Id, default));
            Assert.Contains("42 views", await visitor.GetStringAsync("/en"));
            Assert.Same(en, await ReadHomepageAsync(site, "en"));

            clock.UtcNow = now.AddMinutes(1);
            Assert.Equal("fa-scheduled", (await ReadHomepageAsync(site, "fa")).FeaturedArticles.Items[0].Slug);
            Assert.Contains("href=\"/fa/blog/fa-scheduled\"", await visitor.GetStringAsync("/fa"));
            Assert.Same(en, await ReadHomepageAsync(site, "en"));
            clock.UtcNow = now.AddMinutes(2);
            Assert.Equal("scheduled", (await ReadHomepageAsync(site, "en")).FeaturedArticles.Items[0].Slug);

            await using var updateScope = site.Services.CreateAsyncScope();
            var projectUpdate = updateScope.ServiceProvider.GetRequiredService<IProjectAdministration>();
            order = await projectUpdate.OrderAsync("en", default);
            var reordered = await projectUpdate.SaveOrderAsync("en", [enProjects[3].Id], order.FeaturedVersion, featured: true, default);
            Assert.False(reordered.CacheRefreshFailed);
            Assert.Equal("en-4", Assert.Single((await ReadHomepageAsync(site, "en")).CaseStudies.Items).Slug);

            var warmEnglish = await ReadHomepageAsync(site, "en");
            var item = await experiences.FindAsync(recent.Id, default);
            var removed = await experiences.DeleteAsync(recent.Id, item!.Version, default);
            Assert.False(removed.CacheRefreshFailed);
            Assert.Equal(ExperienceRoutes.Anchor(older.Id), (await ReadHomepageAsync(site, "fa")).CareerJourney.Items[1].AnchorKey);
            Assert.Same(warmEnglish, await ReadHomepageAsync(site, "en"));

            var unpublished = await articles.ChangeArticleAsync(latest.Id, latest.Version, "unpublish", default);
            Assert.False(unpublished.CacheRefreshFailed);
            Assert.Equal(["scheduled", "second", "third"], (await ReadHomepageAsync(site, "en")).FeaturedArticles.Items.Select(x => x.Slug));
            var saved = await articles.FindArticleAsync(latest.Id, default);
            var republished = await articles.ChangeArticleAsync(latest.Id, saved!.Version, "publish", default);
            Assert.False(republished.CacheRefreshFailed);
            Assert.Equal(["scheduled", "latest", "second"], (await ReadHomepageAsync(site, "en")).FeaturedArticles.Items.Select(x => x.Slug));
        }
        finally
        {
            await using var cleanup = OpenDatabase(connection);
            await cleanup.Database.EnsureDeletedAsync();
            storage.Delete(recursive: true);
        }
    }

    private static BlogContext OpenBlog(SqlConnectionStringBuilder connection) => new(
        new DbContextOptionsBuilder<BlogContext>().UseSqlServer(connection.ConnectionString, sql =>
            sql.UseCompatibilityLevel(160).MigrationsHistoryTable("__BlogMigrationsHistory", "dbo")).Options);

    private static Dictionary<string, string?> HomepageSettings(SqlConnectionStringBuilder connection, DirectoryInfo storage) =>
        new()
        {
            ["Storage:RootPath"] = storage.FullName,
            ["ConnectionStrings:A98M"] = connection.ConnectionString,
            ["AdminBootstrap:Enabled"] = "false",
            ["ContentCache:DefaultTtl"] = "00:30:00"
        };

    private static async Task SeedModulesAsync(TestSite site)
    {
        await using var scope = site.Services.CreateAsyncScope();
        foreach (var seeder in scope.ServiceProvider.GetServices<IModuleSeeder>())
            await seeder.SeedAsync();
    }

    private static Task<HomepageResult> ReadHomepageAsync(TestSite site, string culture) =>
        site.Services.GetRequiredService<IContentCache>().GetOrCreateAsync<HomepageQuery, HomepageResult>(new(culture));

    private static void AssertHomepageSections(string html, string language, string direction)
    {
        Assert.Contains($"lang=\"{language}\" dir=\"{direction}\"", html);
        string[] ids = ["hero", "expertise", "case-studies", "featured-articles", "career-journey", "services", "about", "contact"];
        var previousIndex = -1;
        foreach (var id in ids)
        {
            var index = html.IndexOf($"id=\"{id}\"", StringComparison.Ordinal);
            Assert.True(index > previousIndex, $"Missing or out-of-order homepage section {id}.");
            previousIndex = index;
        }
    }

    private static Project HomepageProject(string culture, int position, DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(), Culture = culture, Slug = $"{culture}-{position}", Title = $"Project {position}",
        CoverId = Guid.NewGuid(), SortOrder = position, CreatedUtc = now, UpdatedUtc = now
    };

    private static BlogArticle HomepageArticle(BlogCategory category, string slug, DateTimeOffset? publishes) => new()
    {
        Id = Guid.NewGuid(), CategoryId = category.Id, Culture = category.Culture, Title = slug, Slug = slug,
        Status = publishes.HasValue ? PublicationStatus.Published : PublicationStatus.Draft, PublishAtUtc = publishes,
        CreatedUtc = DateTimeOffset.UnixEpoch, ModifiedUtc = DateTimeOffset.UnixEpoch
    };

    private static ExperienceInput HomepageExperience(string culture, int month)
    {
        Assert.True(ExperienceCalendar.TryMonth(culture, culture == "fa" ? "1404" : "2025", month, out var start));
        return new(null, culture, "Fixture Company", $"{culture} job {month}",
            start, null, "Experience summary", null, [".NET", "SQL Server", "Razor", "Tailwind"], null);
    }
}
