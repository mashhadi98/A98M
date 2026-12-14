using System.Net;
using A98M.Application.Caching;
using A98M.Application.Portfolio;
using A98M.Infrastructure.Seeding;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace A98M.Integration.Tests;

public sealed partial class WebFoundationTests
{
    [Fact]
    public async Task ExperiencesUseLocalizedMonthsStableAnchorsAndSeparateWarmCaches()
    {
        const string admin = "fixture-admin";
        const string password = "TestOnly!941a";
        var connection = TestConnection();
        var storage = Directory.CreateTempSubdirectory("a98m-experiences-");
        try
        {
            await using var identity = OpenDatabase(connection);
            await identity.Database.MigrateAsync();
            await using var blog = OpenBlog(connection);
            await blog.Database.MigrateAsync();
            await using var db = OpenPortfolio(connection);
            await db.Database.MigrateAsync();
            await db.Database.MigrateAsync();
            Assert.Contains(await db.Database.GetAppliedMigrationsAsync(),
                migration => migration.EndsWith("_AddWorkExperiences", StringComparison.Ordinal));
            Assert.Empty(await db.WorkExperiences.AsNoTracking().ToListAsync());

            await using var site = new TestSite(new Dictionary<string, string?>
            {
                ["Storage:RootPath"] = storage.FullName,
                ["ConnectionStrings:A98M"] = connection.ConnectionString,
                ["AdminBootstrap:Enabled"] = "true",
                ["AdminBootstrap:UserName"] = admin,
                ["AdminBootstrap:Password"] = password
            });
            using var manager = CreateClient(site);
            using var visitor = CreateClient(site);
            using (var anonymous = await visitor.GetAsync("/Admin/Experiences"))
                Assert.Equal(HttpStatusCode.Redirect, anonymous.StatusCode);

            Assert.Contains("No work experience", await visitor.GetStringAsync("/en"));
            var emptyResume = await visitor.GetStringAsync("/en/resume");
            Assert.Contains("noindex,follow", emptyResume);
            Assert.Contains("No work experience", emptyResume);
            Assert.Contains("href=\"/Resume/english-print.pdf\"", emptyResume);
            Assert.Contains("href=\"/Resume/english.pdf\" download", emptyResume);
            Assert.Contains("Eqbal Lahori Institute", emptyResume);
            Assert.Contains("هنوز سابقهٔ شغلی", WebUtility.HtmlDecode(await visitor.GetStringAsync("/fa")));

            var login = AntiforgeryToken(await manager.GetStringAsync("/Admin/Account/Login"));
            using (var authenticated = await SubmitLoginAsync(manager, admin, password, login))
                Assert.Equal(HttpStatusCode.Redirect, authenticated.StatusCode);
            await CreateProjectAsync(manager, "en", "experience-tech-fixture", "Shared technology fixture");

            var create = await manager.GetStringAsync("/Admin/Experiences/Create?culture=fa");
            Assert.Contains("editor.js", create);
            Assert.Contains("adminlte.css", create);
            Assert.Contains("Persian (Solar Hijri) calendar", create);
            Assert.Contains("فروردین", WebUtility.HtmlDecode(create));
            var token = AntiforgeryToken(create);

            var invalid = ExperienceFields(token, "fa", "سابقهٔ نامعتبر", "۱۴۰۳", "1");
            invalid["EndMonth"] = "12";
            invalid["EndYear"] = "۱۴۰۲";
            using (var response = await PostAsync(manager, "/Admin/Experiences/Save", invalid))
            {
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);
                Assert.Contains("on or after the start month", await response.Content.ReadAsStringAsync());
            }
            invalid.Remove("EndYear");
            using (var response = await PostAsync(manager, "/Admin/Experiences/Save", invalid))
            {
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);
                Assert.Contains("both a valid end month and year", await response.Content.ReadAsStringAsync());
            }
            invalid.Remove("__RequestVerificationToken");
            using (var csrf = await PostAsync(manager, "/Admin/Experiences/Save", invalid))
                Assert.Equal(HttpStatusCode.BadRequest, csrf.StatusCode);

            var firstFa = await CreateExperienceAsync(manager, ExperienceFields(token, "fa", "سابقهٔ اول", "۱۴۰۳", "1"));
            var secondFa = await CreateExperienceAsync(manager, ExperienceFields(token, "fa", "سابقهٔ هم‌ماه", "۱۴۰۳", "1"));
            var latestData = ExperienceFields(token, "fa", "سابقهٔ تازه", "۱۴۰۴", "1");
            latestData["EndMonth"] = "2";
            latestData["EndYear"] = "۱۴۰۴";
            var latestFa = await CreateExperienceAsync(manager, latestData);
            var english = await CreateExperienceAsync(manager, ExperienceFields(token, "en", "English career", "2024", "7"));

            var first = await db.WorkExperiences.AsNoTracking().SingleAsync(x => x.Id == firstFa);
            Assert.Equal(new DateOnly(2024, 3, 20), first.StartMonth);
            Assert.Null(first.EndMonth);
            Assert.Equal(new DateOnly(2024, 7, 1),
                (await db.WorkExperiences.AsNoTracking().SingleAsync(x => x.Id == english)).StartMonth);
            var sharedTechnology = await db.Technologies.Where(x => x.NormalizedName == "SQL SERVER")
                .Select(x => x.Id).SingleAsync();
            Assert.Contains(sharedTechnology, await db.ExperienceTechnologies.Where(x => x.ExperienceId == firstFa)
                .Select(x => x.TechnologyId).ToListAsync());

            var firstAnchor = ExperienceRoutes.Anchor(firstFa);
            var latestAnchor = ExperienceRoutes.Anchor(latestFa);
            var home = WebUtility.HtmlDecode(await visitor.GetStringAsync("/fa"));
            Assert.Contains("/fa/resume#" + latestAnchor, home);
            Assert.Contains("/fa/resume#" + firstAnchor, home);
            Assert.DoesNotContain("سابقهٔ هم‌ماه", home);
            Assert.True(home.IndexOf("سابقهٔ تازه", StringComparison.Ordinal) < home.IndexOf("سابقهٔ اول", StringComparison.Ordinal));
            Assert.Contains("فروردین ۱۴۰۳", home);
            Assert.Contains("اردیبهشت ۱۴۰۴", home);
            Assert.Contains("اکنون", home);
            Assert.DoesNotContain("Tailwind", home);

            var resume = WebUtility.HtmlDecode(await visitor.GetStringAsync("/fa/resume"));
            Assert.Contains("noindex,follow", resume);
            Assert.Contains("lang=\"fa\" dir=\"rtl\"", resume);
            Assert.Contains("href=\"/Resume/persian-print.pdf\"", resume);
            Assert.Contains("href=\"/Resume/persian.pdf\" download", resume);
            Assert.Contains("مؤسسهٔ اقبال لاهوری", resume);
            Assert.Contains($"id=\"{firstAnchor}\"", resume);
            Assert.Contains($"id=\"{ExperienceRoutes.Anchor(secondFa)}\"", resume);
            Assert.Contains($"id=\"{firstAnchor}-section-implementation\"", resume);
            Assert.Contains("Tailwind", resume);
            Assert.DoesNotContain("<script>bad", await visitor.GetStringAsync("/fa/resume"));
            Assert.Contains("July 2024", await visitor.GetStringAsync("/en/resume"));
            Assert.Contains("Present", await visitor.GetStringAsync("/en"));
            Assert.DoesNotContain("English career", resume);

            await using var scope = site.Services.CreateAsyncScope();
            var cache = scope.ServiceProvider.GetRequiredService<IContentCache>();
            var englishHome = await cache.GetOrCreateAsync<CareerJourneyQuery, ExperienceResult>(new("en"));
            var englishResume = await cache.GetOrCreateAsync<ResumeExperiencesQuery, ExperienceResult>(new("en"));
            var edit = await manager.GetStringAsync($"/Admin/Experiences/Edit/{firstFa}");
            var renamed = ExperienceFields(AntiforgeryToken(edit), "fa", "عنوان ویرایش‌شده", "۱۴۰۳", "1");
            renamed["Id"] = firstFa.ToString();
            renamed["Version"] = Hidden(edit, "Version");
            renamed["Company"] = "شرکت ویرایش‌شده";
            using (var saved = await PostAsync(manager, "/Admin/Experiences/Save", renamed))
                Assert.Equal(firstFa, ResponseId(saved));

            home = WebUtility.HtmlDecode(await visitor.GetStringAsync("/fa"));
            resume = WebUtility.HtmlDecode(await visitor.GetStringAsync("/fa/resume"));
            Assert.Contains("عنوان ویرایش‌شده", home);
            Assert.Contains("شرکت ویرایش‌شده", resume);
            Assert.Contains("/fa/resume#" + firstAnchor, home);
            Assert.Contains($"id=\"{firstAnchor}\"", resume);
            Assert.Same(englishHome, await cache.GetOrCreateAsync<CareerJourneyQuery, ExperienceResult>(new("en")));
            Assert.Same(englishResume, await cache.GetOrCreateAsync<ResumeExperiencesQuery, ExperienceResult>(new("en")));

            using (var stale = await PostAsync(manager, "/Admin/Experiences/Save", renamed))
            {
                Assert.Equal(HttpStatusCode.OK, stale.StatusCode);
                Assert.Contains("changed in another session", await stale.Content.ReadAsStringAsync());
            }

            var current = await manager.GetStringAsync($"/Admin/Experiences/Edit/{firstFa}");
            using (var removed = await PostAsync(manager, $"/Admin/Experiences/Delete/{firstFa}", new()
            {
                ["__RequestVerificationToken"] = AntiforgeryToken(current), ["version"] = Hidden(current, "Version")
            }))
                Assert.Equal(HttpStatusCode.Redirect, removed.StatusCode);

            Assert.DoesNotContain(firstAnchor, await visitor.GetStringAsync("/fa/resume"));
            Assert.Contains(ExperienceRoutes.Anchor(secondFa), await visitor.GetStringAsync("/fa"));
            Assert.Equal(1, await db.Technologies.CountAsync(x => x.NormalizedName == "SQL SERVER"));

            var oldVeera = ExperienceFields(token, "en", "Existing Veera role", "2025", "1");
            oldVeera["Company"] = "Veera Omid";
            oldVeera["EndYear"] = "2026";
            oldVeera["EndMonth"] = "2";
            var veera = await CreateExperienceAsync(manager, oldVeera);
            foreach (var seeder in scope.ServiceProvider.GetServices<IModuleSeeder>())
                await seeder.SeedAsync();
            var seeded = await db.WorkExperiences.AsNoTracking().ToListAsync();
            Assert.Equal(15, seeded.Count);
            var existing = Assert.Single(seeded, row => row.Company == "Veera Omid");
            Assert.Equal(veera, existing.Id);
            Assert.Equal("Existing Veera role", existing.Title);
            Assert.Null(existing.EndMonth);
            Assert.Contains($"id=\"{ExperienceRoutes.Anchor(veera)}\"", await visitor.GetStringAsync("/en/resume"));
            Assert.Contains("January 2025 – Present", WebUtility.HtmlDecode(await visitor.GetStringAsync("/en/resume")));
            Assert.Contains("دی ۱۴۰۳ – اکنون", WebUtility.HtmlDecode(await visitor.GetStringAsync("/fa/resume")));
            foreach (var seeder in scope.ServiceProvider.GetServices<IModuleSeeder>())
                await seeder.SeedAsync();
            var reseededIds = await db.WorkExperiences.AsNoTracking().Select(row => row.Id).ToListAsync();
            Assert.Equal(seeded.Select(row => row.Id).Order(), reseededIds.Order());
        }
        finally
        {
            await using var cleanup = OpenDatabase(connection);
            await cleanup.Database.EnsureDeletedAsync();
            storage.Delete(recursive: true);
        }
    }

    private static Dictionary<string, string> ExperienceFields(string token, string culture, string title,
        string year, string month) => new()
    {
        ["__RequestVerificationToken"] = token, ["Culture"] = culture, ["Company"] = "Fixture Company",
        ["Title"] = title, ["Summary"] = "Typed experience summary.", ["StartYear"] = year, ["StartMonth"] = month,
        ["Technologies"] = ".NET\nSQL   server\nsql server\nRazor\nTailwind",
        ["MarkdownDetails"] = "## Implementation\n\nDetailed Markdown. <script>bad</script>"
    };

    private static async Task<Guid> CreateExperienceAsync(HttpClient client, Dictionary<string, string> data)
    {
        using var saved = await PostAsync(client, "/Admin/Experiences/Save", data);
        return await ReadProjectIdAsync(saved);
    }
}
