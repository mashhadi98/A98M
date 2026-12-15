using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using A98M.Application.Caching;
using A98M.Application.Portfolio;
using A98M.Infrastructure.Blog;
using A98M.Infrastructure.Portfolio;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SkiaSharp;
using Xunit;

namespace A98M.Integration.Tests;

public sealed partial class WebFoundationTests
{
    [Fact]
    public async Task PortfolioPublishesAndKeepsOrderingSeoAndMediaConsistent()
    {
        const string admin = "fixture-admin";
        const string password = "TestOnly!941a";
        var connection = TestConnection();
        var storage = Directory.CreateTempSubdirectory("a98m-projects-");
        try
        {
            await using var identity = OpenDatabase(connection);
            await identity.Database.MigrateAsync();
            await using var blog = new BlogContext(new DbContextOptionsBuilder<BlogContext>()
                .UseSqlServer(connection.ConnectionString, sql =>
                    sql.UseCompatibilityLevel(160).MigrationsHistoryTable("__BlogMigrationsHistory", "dbo")).Options);
            await blog.Database.MigrateAsync();
            await using var db = OpenPortfolio(connection);
            await db.Database.MigrateAsync();
            await db.Database.MigrateAsync();
            Assert.Contains(await db.Database.GetAppliedMigrationsAsync(),
                migration => migration.EndsWith("_InitialPortfolio", StringComparison.Ordinal));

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
            using (var unauthorized = await visitor.GetAsync("/Admin/Projects"))
                Assert.Equal(HttpStatusCode.Redirect, unauthorized.StatusCode);
            var login = AntiforgeryToken(await manager.GetStringAsync("/Admin/Account/Login"));
            using (var authenticated = await SubmitLoginAsync(manager, admin, password, login))
                Assert.Equal(HttpStatusCode.Redirect, authenticated.StatusCode);
            Assert.Contains("noindex,follow", await visitor.GetStringAsync("/en/projects"));

            var form = await manager.GetStringAsync("/Admin/Projects/Create");
            Assert.Contains("adminlte.css", form);
            Assert.Contains("editor.js", form);
            var token = AntiforgeryToken(form);
            var editToken = Hidden(form, "EditToken");
            var cover = await UploadProjectImageAsync(manager, token, editToken);
            using (var pending = await visitor.GetAsync("/media/projects/" + cover.Id))
                Assert.Equal(HttpStatusCode.NotFound, pending.StatusCode);
            using (var preview = await manager.GetAsync(cover.Url))
                Assert.Equal("image/webp", preview.Content.Headers.ContentType?.MediaType);

            var fields = ProjectFields(cover.Id, token, editToken, "en", "sample", "English sample");
            fields.Remove("CoverId");
            using (var missingCover = await PostAsync(manager, "/Admin/Projects/Save", fields))
                Assert.Contains("Choose a cover image", await missingCover.Content.ReadAsStringAsync());
            fields["CoverId"] = cover.Id.ToString();
            fields[$"Images[{cover.Id}].Alt"] = "";
            using (var missingAlt = await PostAsync(manager, "/Admin/Projects/Save", fields))
                Assert.Contains("This field is required", await missingAlt.Content.ReadAsStringAsync());
            fields[$"Images[{cover.Id}].Alt"] = "Project cover alternative";
            fields["Markdown"] = "![image](/media/projects/" + cover.Id + ")";
            using (var inline = await PostAsync(manager, "/Admin/Projects/Save", fields))
                Assert.Contains("Use the cover and social-image fields", await inline.Content.ReadAsStringAsync());
            fields["Markdown"] = "## Implementation\n\nProject content. <script>bad</script>";
            var social = await UploadProjectImageAsync(manager, token, editToken);
            fields["SocialImageId"] = social.Id.ToString();
            fields[$"Images[{social.Id}].Alt"] = "Separate social alt";
            Guid enId;
            using (var saved = await PostAsync(manager, "/Admin/Projects/Save", fields))
                enId = await ReadProjectIdAsync(saved);

            var englishUrl = "/en/projects/sample";
            var detail = await visitor.GetStringAsync(englishUrl);
            Assert.Contains("<title>Custom project title</title>", detail);
            Assert.Contains("https://a98m.ir" + englishUrl, detail);
            Assert.Contains("CreativeWork", detail);
            Assert.Contains("BreadcrumbList", detail);
            Assert.Contains("Project cover alternative", detail);
            Assert.Contains("Separate social alt", detail);
            Assert.Contains("Tailwind", detail);
            Assert.DoesNotContain("<script>bad", detail);

            var faId = await CreateProjectAsync(manager, "fa", "sample", "نمونهٔ فارسی", enId);
            var translated = await visitor.GetStringAsync("/fa/projects/sample");
            Assert.Contains("lang=\"fa\" dir=\"rtl\"", translated);
            Assert.Contains("hreflang=\"en\" href=\"https://a98m.ir/en/projects/sample\"", translated);
            Assert.Contains("hreflang=\"fa\" href=\"https://a98m.ir/fa/projects/sample\"",
                await visitor.GetStringAsync(englishUrl));
            Assert.Equal(1, await db.Technologies.CountAsync(x => x.NormalizedName == "SQL SERVER"));

            var enIds = new List<Guid> { enId };
            for (var index = 2; index <= 10; index++)
                enIds.Add(await CreateProjectAsync(manager, "en", $"sample-{index}", $"English Project {index}"));

            var indexHtml = await visitor.GetStringAsync("/en/projects");
            Assert.Equal(9, Regex.Matches(indexHtml, "<article class=\"card card-interactive\">").Count);
            Assert.DoesNotContain("Tailwind", indexHtml);
            Assert.DoesNotContain("English Project 10", indexHtml);
            var secondPage = await visitor.GetStringAsync("/en/projects?page=2");
            Assert.Contains("English Project 10", secondPage);
            Assert.Contains("rel=\"canonical\" href=\"https://a98m.ir/en/projects?page=2\"", secondPage);

            var archiveSeo = await manager.GetStringAsync("/Admin/Projects/Seo/en");
            using (var savedArchive = await PostAsync(manager, "/Admin/Projects/Seo/en", new()
            {
                ["__RequestVerificationToken"] = AntiforgeryToken(archiveSeo), ["EditToken"] = Hidden(archiveSeo, "EditToken"),
                ["SeoTitle"] = "English portfolio SEO", ["Culture"] = "en"
            }))
                Assert.Equal(HttpStatusCode.Redirect, savedArchive.StatusCode);
            Assert.Contains("<title>English portfolio SEO</title>", await visitor.GetStringAsync("/en/projects"));

            await using var scope = site.Services.CreateAsyncScope();
            var commands = scope.ServiceProvider.GetRequiredService<IProjectAdministration>();
            var cache = scope.ServiceProvider.GetRequiredService<IContentCache>();
            var orderPage = await manager.GetStringAsync("/Admin/Projects/Order/en");
            Assert.Contains("data-project-order", orderPage);
            var orderToken = AntiforgeryToken(orderPage);
            var original = await commands.OrderAsync("en", CancellationToken.None);
            var faOrder = await commands.OrderAsync("fa", CancellationToken.None);
            Assert.Empty((await cache.GetOrCreateAsync<FeaturedProjectsQuery, FeaturedProjectsResult>(new("en"))).Items);
            await PostOrderAsync(manager, orderToken, "en", "featured", enIds.Take(4), original.FeaturedVersion);
            Assert.Empty((await commands.OrderAsync("en", CancellationToken.None)).Featured);
            await PostOrderAsync(manager, orderToken, "en", "featured", [faId], original.FeaturedVersion);
            Assert.Empty((await commands.OrderAsync("en", CancellationToken.None)).Featured);
            Guid[] chosen = [enIds[1], enId, enIds[2]];
            await PostOrderAsync(manager, orderToken, "en", "featured", chosen, original.FeaturedVersion);
            await PostOrderAsync(manager, orderToken, "fa", "featured", [faId], faOrder.FeaturedVersion);
            Assert.Equal(["sample-2", "sample", "sample-3"],
                (await cache.GetOrCreateAsync<FeaturedProjectsQuery, FeaturedProjectsResult>(new("en")))
                .Items.Select(x => x.Slug));
            Assert.Single((await cache.GetOrCreateAsync<FeaturedProjectsQuery, FeaturedProjectsResult>(new("fa"))).Items);

            await PostOrderAsync(manager, orderToken, "en", "list", enIds.Take(8), original.ListVersion);
            Assert.Equal(enId, (await commands.OrderAsync("en", CancellationToken.None)).All[0].Id);
            await PostOrderAsync(manager, orderToken, "en", "list", enIds.AsEnumerable().Reverse(), original.ListVersion);
            Assert.Contains("English Project 10", await visitor.GetStringAsync("/en/projects"));
            await PostOrderAsync(manager, orderToken, "en", "list", enIds, original.ListVersion);
            Assert.Equal(enIds[^1], (await commands.OrderAsync("en", CancellationToken.None)).All[0].Id);
            Assert.Equal(chosen, (await commands.OrderAsync("en", CancellationToken.None)).Featured);

            using (var duplicate = await PostAsync(manager, "/Admin/Projects/Save", fields))
                Assert.Contains("already in use", await duplicate.Content.ReadAsStringAsync());

            var edit = await manager.GetStringAsync($"/Admin/Projects/Edit/{enId}");
            fields["Id"] = enId.ToString();
            fields["Version"] = Hidden(edit, "Version");
            fields["__RequestVerificationToken"] = AntiforgeryToken(edit);
            fields["EditToken"] = Hidden(edit, "EditToken");
            fields["AlternateId"] = faId.ToString();
            fields["Slug"] = "renamed";
            fields["NoIndex"] = "true";
            using (var updated = await PostAsync(manager, "/Admin/Projects/Save", fields))
                Assert.Equal(enId, await ReadProjectIdAsync(updated));
            using (var redirect = await visitor.GetAsync(englishUrl))
            {
                Assert.Equal(HttpStatusCode.MovedPermanently, redirect.StatusCode);
                Assert.Equal("/en/projects/renamed", redirect.Headers.Location?.OriginalString);
            }
            Assert.Contains("noindex,follow", await visitor.GetStringAsync("/en/projects/renamed"));
            var sitemap = await visitor.GetStringAsync("/sitemap.xml");
            Assert.Contains("/fa/projects/sample", sitemap);
            Assert.DoesNotContain("/en/projects/renamed", sitemap);

            var editAgain = await manager.GetStringAsync($"/Admin/Projects/Edit/{enId}");
            fields["Version"] = Hidden(editAgain, "Version");
            fields["EditToken"] = Hidden(editAgain, "EditToken");
            fields["__RequestVerificationToken"] = AntiforgeryToken(editAgain);
            fields["Slug"] = "final-address";
            fields["NoIndex"] = "false";
            using (var updated = await PostAsync(manager, "/Admin/Projects/Save", fields))
                Assert.Equal(enId, await ReadProjectIdAsync(updated));
            const string finalUrl = "/en/projects/final-address";
            var historicalUrls = new[] { englishUrl, "/en/projects/renamed" };
            foreach (var url in historicalUrls)
            {
                using var redirect = await visitor.GetAsync(url);
                Assert.Equal(HttpStatusCode.MovedPermanently, redirect.StatusCode);
                Assert.Equal(finalUrl, redirect.Headers.Location?.OriginalString);
            }
            Assert.Contains(finalUrl, await visitor.GetStringAsync("/sitemap.xml"));
            Assert.Contains(finalUrl, await visitor.GetStringAsync("/en/projects?page=2"));

            var current = await manager.GetStringAsync($"/Admin/Projects/Edit/{enId}");
            using (var deleted = await PostAsync(manager, $"/Admin/Projects/Delete/{enId}", new()
            {
                ["__RequestVerificationToken"] = AntiforgeryToken(current), ["version"] = Hidden(current, "Version")
            }))
                Assert.Equal(HttpStatusCode.Redirect, deleted.StatusCode);
            var sitemapAfterDelete = await visitor.GetStringAsync("/sitemap.xml");
            var archiveAfterDelete = await visitor.GetStringAsync("/en/projects");
            foreach (var url in historicalUrls.Append(finalUrl))
            {
                using var gone = await visitor.GetAsync(url);
                Assert.Equal(HttpStatusCode.Gone, gone.StatusCode);
                Assert.DoesNotContain($"https://a98m.ir{url}</loc>", sitemapAfterDelete);
                Assert.DoesNotContain($"href=\"{url}\"", archiveAfterDelete);
            }
            Assert.Contains("/fa/projects/sample", sitemapAfterDelete);
            using (var removedCover = await visitor.GetAsync("/media/projects/" + cover.Id))
                Assert.Equal(HttpStatusCode.NotFound, removedCover.StatusCode);
            Assert.DoesNotContain(enId, (await commands.OrderAsync("en", CancellationToken.None)).Featured);
        }
        finally
        {
            await using var cleanup = OpenDatabase(connection);
            await cleanup.Database.EnsureDeletedAsync();
            storage.Delete(recursive: true);
        }
    }

    private static async Task<Guid> CreateProjectAsync(HttpClient client, string culture, string slug, string title,
        Guid? alternate = null)
    {
        var form = await client.GetStringAsync("/Admin/Projects/Create");
        var token = AntiforgeryToken(form);
        var editToken = Hidden(form, "EditToken");
        var image = await UploadProjectImageAsync(client, token, editToken);
        var data = ProjectFields(image.Id, token, editToken, culture, slug, title);
        if (alternate is not null)
            data["AlternateId"] = alternate.Value.ToString();
        using var response = await PostAsync(client, "/Admin/Projects/Save", data);
        return await ReadProjectIdAsync(response);
    }

    private static Dictionary<string, string> ProjectFields(Guid cover, string token, string editToken, string culture,
        string slug, string title) => new()
    {
        ["__RequestVerificationToken"] = token, ["EditToken"] = editToken, ["Culture"] = culture, ["Title"] = title,
        ["Slug"] = slug, ["Summary"] = "Project summary.", ["Role"] = "Backend engineer", ["Markdown"] = "A case study.",
        ["Technologies"] = ".NET\nsql   server\nSQL Server\nRazor\nTailwind", ["CoverId"] = cover.ToString(),
        [$"Images[{cover}].Alt"] = "Project cover alternative", ["SeoTitle"] = "Custom project title"
    };

    private static async Task<UploadedImage> UploadProjectImageAsync(HttpClient client, string token, string editToken)
    {
        using var surface = SKSurface.Create(new SKImageInfo(320, 160));
        surface.Canvas.Clear(SKColors.DarkBlue);
        using var image = surface.Snapshot();
        using var encoded = image.Encode(SKEncodedImageFormat.Png, 100);
        using var content = new MultipartFormDataContent();
        var file = new ByteArrayContent(encoded.ToArray());
        file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        content.Add(file, "file", "cover.png");
        content.Add(new StringContent(token), "__RequestVerificationToken");
        content.Add(new StringContent(editToken), "editToken");
        using var response = await client.PostAsync("/Admin/Projects/Media/Upload", content);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<UploadedImage>())!;
    }

    private static async Task<Guid> ReadProjectIdAsync(HttpResponseMessage response)
    {
        if (response.StatusCode != HttpStatusCode.Redirect)
        {
            var html = await response.Content.ReadAsStringAsync();
            Assert.Fail($"{response.StatusCode}: {Regex.Match(html, "<div[^>]*validation-summary-errors[^>]*>.*?</div>", RegexOptions.Singleline).Value}");
        }
        return ResponseId(response);
    }

    private static async Task PostOrderAsync(HttpClient client, string token, string culture, string kind,
        IEnumerable<Guid> ordered, string version)
    {
        var fields = new List<KeyValuePair<string, string>>
        {
            new("__RequestVerificationToken", token), new("version", version)
        };
        fields.AddRange(ordered.Select(id => new KeyValuePair<string, string>("ids", id.ToString())));
        using var response = await client.PostAsync($"/Admin/Projects/Order/{culture}/{kind}", new FormUrlEncodedContent(fields));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    private static PortfolioContext OpenPortfolio(SqlConnectionStringBuilder connection) => new(
        new DbContextOptionsBuilder<PortfolioContext>().UseSqlServer(connection.ConnectionString, sql =>
            sql.UseCompatibilityLevel(160).MigrationsHistoryTable("__PortfolioMigrationsHistory", "dbo")).Options);
}
