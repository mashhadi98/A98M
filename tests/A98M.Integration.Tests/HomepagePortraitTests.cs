using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using A98M.Application.Portfolio;
using A98M.Domain.Portfolio;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SkiaSharp;
using Xunit;

namespace A98M.Integration.Tests;

public sealed partial class WebFoundationTests
{
    [Fact]
    public async Task HomepagePortraitsKeepStagedImagesPrivateAndReplaceTheirOwnLocaleOnlyAfterCommit()
    {
        const string admin = "fixture-admin";
        const string password = "TestOnly!941a";
        const string faPath = "/Admin/Homepage/fa/Portrait";
        const string enPath = "/Admin/Homepage/en/Portrait";
        var connection = TestConnection();
        var storage = Directory.CreateTempSubdirectory("a98m-homepage-portrait-");
        var clock = new BlogClock(new DateTimeOffset(2026, 8, 1, 0, 0, 0, TimeSpan.Zero));
        try
        {
            await using var identity = OpenDatabase(connection);
            await identity.Database.MigrateAsync();
            await using var blog = OpenBlog(connection);
            await blog.Database.MigrateAsync();
            await using var db = OpenPortfolio(connection);
            var previous = Assert.Single(db.Database.GetMigrations(), id => id.EndsWith("_AddHomepageContent"));
            await db.Database.MigrateAsync(previous);
            var oldRow = new HomepageContent("fa", HomepageSectionKey.Hero, new HomepageHero("Existing Hero copy"), clock.UtcNow);
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT portfolio.HomepageContents (Id, Culture, SectionKey, FieldsJson, UpdatedAtUtc)
                VALUES ({oldRow.Id}, {oldRow.Culture}, 'Hero', {oldRow.FieldsJson}, {oldRow.UpdatedAtUtc})
                """);
            await db.Database.MigrateAsync();
            Assert.False(db.Database.HasPendingModelChanges());

            var settings = HomepageSettings(connection, storage);
            settings["AdminBootstrap:Enabled"] = "true";
            settings["AdminBootstrap:UserName"] = admin;
            settings["AdminBootstrap:Password"] = password;

            await using var site = new TestSite(settings, clock);
            using var manager = CreateClient(site);
            using var visitor = CreateClient(site);
            using var denied = await visitor.GetAsync(faPath);
            Assert.Equal(HttpStatusCode.Redirect, denied.StatusCode);
            var login = AntiforgeryToken(await manager.GetStringAsync("/Admin/Account/Login"));
            using var authenticated = await SubmitLoginAsync(manager, admin, password, login);
            Assert.Equal(HttpStatusCode.Redirect, authenticated.StatusCode);
            var warmEnglish = await ReadHomepageAsync(site, "en");
            Assert.Null(warmEnglish.HeroPortrait);
            Assert.DoesNotContain("homepage-portrait", await visitor.GetStringAsync("/fa"));

            var faForm = await manager.GetStringAsync(faPath);
            Assert.Contains("Upload and preview", faForm);
            Assert.Contains("homepage-portrait.js", faForm);
            var png = CreatePortraitFixture();
            using (var csrf = await UploadPortraitAsync(manager, faPath, faForm, png, includeAntiforgery: false))
                Assert.Equal(HttpStatusCode.BadRequest, csrf.StatusCode);
            using (var rejected = await UploadPortraitAsync(manager, faPath, faForm, Encoding.UTF8.GetBytes("<svg/>")))
                Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);

            var original = await StagePortraitAsync(manager, faPath, faForm, png);
            var originalUrl = HomepagePortraitRoutes.Image("fa", original.Id, 320);
            await AssertStatusAsync(visitor, originalUrl, HttpStatusCode.NotFound);
            await AssertStatusAsync(visitor, original.Url, HttpStatusCode.Redirect);
            await AssertStatusAsync(manager, original.Url.Replace("/fa/", "/en/", StringComparison.Ordinal), HttpStatusCode.NotFound);
            var wrongToken = original.Url.Replace(Hidden(faForm, "EditToken"), Guid.NewGuid().ToString(), StringComparison.OrdinalIgnoreCase);
            await AssertStatusAsync(manager, wrongToken, HttpStatusCode.NotFound);
            await AssertStatusAsync(manager, $"/Admin/Projects/Media/{original.Id}", HttpStatusCode.NotFound);
            await using (var scope = site.Services.CreateAsyncScope())
            {
                var projectMedia = scope.ServiceProvider.GetRequiredService<IProjectMedia>();
                Assert.Empty(await projectMedia.ListAsync(null, Guid.Parse(Hidden(faForm, "EditToken")), default));
            }
            using (var preview = await manager.GetAsync(original.Url))
            {
                Assert.Equal(HttpStatusCode.OK, preview.StatusCode);
                Assert.Equal("image/webp", preview.Content.Headers.ContentType?.MediaType);
                Assert.True(preview.Headers.CacheControl?.NoStore);
            }

            var enForm = await manager.GetStringAsync(enPath);
            Assert.Empty(Hidden(enForm, "Version"));
            var crossLocaleFields = PortraitFields(enForm, original.Id, "Invalid cross-locale alt");
            crossLocaleFields["EditToken"] = Hidden(faForm, "EditToken");
            using (var crossLocale = await PostAsync(manager, enPath, crossLocaleFields))
                Assert.Contains("unavailable for this edit", await crossLocale.Content.ReadAsStringAsync());
            using (var missingAlt = await PostAsync(manager, faPath, PortraitFields(faForm, original.Id, "")))
                Assert.Contains("required", await missingAlt.Content.ReadAsStringAsync());
            await AssertStatusAsync(visitor, originalUrl, HttpStatusCode.NotFound);

            using (var saved = await PostAsync(manager, faPath, PortraitFields(faForm, original.Id, "نمای پرتره", "کپشن پرتره")))
                Assert.Equal(HttpStatusCode.Redirect, saved.StatusCode);
            Assert.Same(warmEnglish, await ReadHomepageAsync(site, "en"));
            var firstHome = await ReadHomepageAsync(site, "fa");
            Assert.Equal("Existing Hero copy", firstHome.Hero.Title);
            Assert.Equal(original.Id, firstHome.HeroPortrait?.Id);
            Assert.Equal([320, 640, 800], firstHome.HeroPortrait!.Sizes.Select(x => x.Width));
            var home = WebUtility.HtmlDecode(await visitor.GetStringAsync("/fa"));
            Assert.Contains("alt=\"نمای پرتره\"", home);
            Assert.Contains("<figcaption>کپشن پرتره</figcaption>", home);
            Assert.Contains(originalUrl + " 320w", home);
            await AssertStatusAsync(visitor, originalUrl, HttpStatusCode.OK);
            await AssertStatusAsync(visitor, HomepagePortraitRoutes.Image("en", original.Id, 320), HttpStatusCode.NotFound);
            await AssertStatusAsync(visitor, HomepagePortraitRoutes.Image("fa", original.Id, 480), HttpStatusCode.NotFound);

            var enImage = await StagePortraitAsync(manager, enPath, enForm, png);
            using (var saved = await PostAsync(manager, enPath, PortraitFields(enForm, enImage.Id, "English portrait")))
                Assert.Equal(HttpStatusCode.Redirect, saved.StatusCode);
            Assert.Equal(enImage.Id, (await ReadHomepageAsync(site, "en")).HeroPortrait?.Id);

            var replaceForm = await manager.GetStringAsync(faPath);
            var replacement = await StagePortraitAsync(manager, faPath, replaceForm, png);
            var replacementUrl = HomepagePortraitRoutes.Image("fa", replacement.Id, 320);
            await db.Database.ExecuteSqlRawAsync("""
                ALTER TABLE portfolio.Media ADD CONSTRAINT CK_TestRejectPortrait CHECK (Caption <> N'Test rollback');
                """);
            using (var failed = await PostAsync(manager, faPath, PortraitFields(replaceForm, replacement.Id, "New portrait", "Test rollback")))
            {
                Assert.Equal(HttpStatusCode.InternalServerError, failed.StatusCode);
                var failureHtml = WebUtility.HtmlDecode(await failed.Content.ReadAsStringAsync());
                Assert.Contains("خطایی رخ داد", failureHtml);
                Assert.Contains("error-terminal", failureHtml);
                Assert.DoesNotContain("CK_TestRejectPortrait", failureHtml);
            }
            Assert.Same(firstHome, await ReadHomepageAsync(site, "fa"));
            await AssertStatusAsync(visitor, originalUrl, HttpStatusCode.OK);
            await AssertStatusAsync(visitor, replacementUrl, HttpStatusCode.NotFound);
            Assert.Null(await db.Media.Where(x => x.Id == original.Id).Select(x => x.RetiredUtc).SingleAsync());
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE portfolio.Media DROP CONSTRAINT CK_TestRejectPortrait");

            using (var replaced = await PostAsync(manager, faPath, PortraitFields(replaceForm, replacement.Id, "New portrait")))
                Assert.Equal(HttpStatusCode.Redirect, replaced.StatusCode);
            Assert.Equal(replacement.Id, (await ReadHomepageAsync(site, "fa")).HeroPortrait?.Id);
            await AssertStatusAsync(visitor, originalUrl, HttpStatusCode.NotFound);
            await AssertStatusAsync(visitor, replacementUrl, HttpStatusCode.OK);
            using (var stale = await PostAsync(manager, faPath, PortraitFields(replaceForm, null)))
                Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
            await AssertStatusAsync(visitor, replacementUrl, HttpStatusCode.OK);

            var removeForm = await manager.GetStringAsync(faPath);
            using (var removed = await PostAsync(manager, faPath, PortraitFields(removeForm, null)))
                Assert.Equal(HttpStatusCode.Redirect, removed.StatusCode);
            Assert.Null((await ReadHomepageAsync(site, "fa")).HeroPortrait);
            Assert.DoesNotContain("homepage-portrait", await visitor.GetStringAsync("/fa"));
            var enUrl = HomepagePortraitRoutes.Image("en", enImage.Id, 320);
            await AssertStatusAsync(visitor, enUrl, HttpStatusCode.OK);

            var expired = await StagePortraitAsync(manager, faPath, await manager.GetStringAsync(faPath), png);
            var toClean = new[] { original.Id, replacement.Id, expired.Id };
            var files = (await db.Media.AsNoTracking().Where(x => toClean.Contains(x.Id)).ToListAsync())
                .SelectMany(x => x.Variants).Select(x => Path.Combine(storage.FullName, "files", x.FileKey)).ToArray();
            Assert.NotEmpty(files);
            Assert.All(files, path => Assert.True(File.Exists(path)));
            clock.UtcNow = clock.UtcNow.AddHours(25);
            var renewedLogin = AntiforgeryToken(await manager.GetStringAsync("/Admin/Account/Login"));
            using var renewed = await SubmitLoginAsync(manager, admin, password, renewedLogin);
            Assert.Equal(HttpStatusCode.Redirect, renewed.StatusCode);
            await AssertStatusAsync(manager, expired.Url, HttpStatusCode.NotFound);
            settings["AdminBootstrap:Enabled"] = "false";
            await using var restarted = new TestSite(settings, clock);
            using var cleanVisitor = CreateClient(restarted);
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            while (await db.Media.AnyAsync(x => toClean.Contains(x.Id), timeout.Token))
                await Task.Delay(TimeSpan.FromMilliseconds(100), timeout.Token);
            Assert.All(files, path => Assert.False(File.Exists(path)));
            await AssertStatusAsync(cleanVisitor, enUrl, HttpStatusCode.OK);
        }
        finally
        {
            await using var cleanup = OpenDatabase(connection);
            await cleanup.Database.EnsureDeletedAsync();
            storage.Delete(recursive: true);
        }
    }

    private static async Task AssertStatusAsync(HttpClient client, string path, HttpStatusCode expected)
    {
        using var response = await client.GetAsync(path);
        Assert.Equal(expected, response.StatusCode);
    }

    private static byte[] CreatePortraitFixture()
    {
        using var surface = SKSurface.Create(new SKImageInfo(800, 640));
        surface.Canvas.Clear(SKColors.DarkBlue);
        using var image = surface.Snapshot();
        using var encoded = image.Encode(SKEncodedImageFormat.Png, 100);
        return encoded.ToArray();
    }

    private static async Task<UploadedImage> StagePortraitAsync(HttpClient client, string path, string form, byte[] png)
    {
        using var response = await UploadPortraitAsync(client, path, form, png);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<UploadedImage>())!;
    }

    private static async Task<HttpResponseMessage> UploadPortraitAsync(HttpClient client, string path, string form,
        byte[] bytes, bool includeAntiforgery = true)
    {
        using var content = new MultipartFormDataContent();
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        content.Add(file, "file", "portrait.png");
        content.Add(new StringContent(Hidden(form, "EditToken")), "editToken");
        if (includeAntiforgery)
            content.Add(new StringContent(AntiforgeryToken(form)), "__RequestVerificationToken");
        return await client.PostAsync(path + "/Upload", content);
    }

    private static Dictionary<string, string> PortraitFields(string form, Guid? id, string alt = "", string caption = "") => new()
    {
        ["__RequestVerificationToken"] = AntiforgeryToken(form),
        ["EditToken"] = Hidden(form, "EditToken"),
        ["Version"] = Hidden(form, "Version"),
        ["PortraitId"] = id?.ToString() ?? "",
        ["Alt"] = alt,
        ["Caption"] = caption
    };
}
