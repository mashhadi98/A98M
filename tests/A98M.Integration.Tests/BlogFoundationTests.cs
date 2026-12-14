using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using A98M.Infrastructure.Blog;
using A98M.Web.Blog;
using Microsoft.EntityFrameworkCore;
using SkiaSharp;
using Xunit;

namespace A98M.Integration.Tests;

public sealed partial class WebFoundationTests
{
    [Fact]
    public async Task BlogPublishesAtItsDateAndKeepsMvcSeoMediaAndRedirectsConsistent()
    {
        const string admin = "fixture-admin";
        const string password = "TestOnly!941a";
        var connection = TestConnection();
        var storage = Directory.CreateTempSubdirectory("a98m-blog-");
        try
        {
            await using var identity = OpenDatabase(connection);
            await identity.Database.MigrateAsync();
            await using var blog = new BlogContext(new DbContextOptionsBuilder<BlogContext>()
                .UseSqlServer(connection.ConnectionString, sql =>
                    sql.UseCompatibilityLevel(160).MigrationsHistoryTable("__BlogMigrationsHistory", "dbo")).Options);
            await blog.Database.MigrateAsync();
            await blog.Database.MigrateAsync();
            await using var portfolio = OpenPortfolio(connection);
            await portfolio.Database.MigrateAsync();

            var clock = new BlogClock(new DateTimeOffset(2026, 12, 12, 12, 0, 0, TimeSpan.Zero));
            await using var factory = new TestSite(new Dictionary<string, string?>
            {
                ["Storage:RootPath"] = storage.FullName,
                ["ConnectionStrings:A98M"] = connection.ConnectionString,
                ["AdminBootstrap:Enabled"] = "true",
                ["AdminBootstrap:UserName"] = admin,
                ["AdminBootstrap:Password"] = password
            }, clock);
            using var manager = CreateClient(factory);
            using var visitor = CreateClient(factory);
            using (var unauthorized = await visitor.GetAsync("/Admin/Blog/Articles"))
                Assert.Equal(HttpStatusCode.Redirect, unauthorized.StatusCode);

            var login = AntiforgeryToken(await manager.GetStringAsync("/Admin/Account/Login"));
            using (var authenticated = await SubmitLoginAsync(manager, admin, password, login))
                Assert.Equal(HttpStatusCode.Redirect, authenticated.StatusCode);

            var terms = await manager.GetStringAsync("/Admin/Blog/Terms/Category/Create");
            Assert.Contains("adminlte.css", terms);
            var category = await CreateTermAsync(manager, AntiforgeryToken(terms), "Category", "Technical");
            var tag = await CreateTermAsync(manager, AntiforgeryToken(terms), "Tag", "CSharp");
            var edit = await manager.GetStringAsync("/Admin/Blog/Articles/Create");
            Assert.Contains("editor.js", edit);
            Assert.NotEmpty(await manager.GetByteArrayAsync("/admin-assets/editor.js"));
            Assert.NotEmpty(await manager.GetByteArrayAsync("/admin-assets/adminlte.css"));
            var token = AntiforgeryToken(edit);
            var editToken = Hidden(edit, "EditToken");
            var media = await UploadImageAsync(manager, token, editToken);
            using (var draftImage = await visitor.GetAsync("/media/blog/" + media.Id))
                Assert.Equal(HttpStatusCode.NotFound, draftImage.StatusCode);
            using (var adminImage = await manager.GetAsync(media.Url))
                Assert.Equal("image/webp", adminImage.Content.Headers.ContentType?.MediaType);

            var publish = clock.GetUtcNow().AddHours(1);
            var fields = ArticleFields(category, tag, media, token, editToken);
            fields["PublishTime"] = BlogDates.EditTime(clock.GetUtcNow().AddHours(-1));
            using (var backdated = await PostAsync(manager, "/Admin/Blog/Articles/Save", fields))
            {
                Assert.Equal(HttpStatusCode.OK, backdated.StatusCode);
                Assert.Contains("Choose a future date", await backdated.Content.ReadAsStringAsync());
            }
            fields["PublishTime"] = BlogDates.TehranTime(publish).ToString("yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture);
            fields.Remove("CoverId");
            using (var incomplete = await PostAsync(manager, "/Admin/Blog/Articles/Save", fields))
            {
                Assert.Equal(HttpStatusCode.OK, incomplete.StatusCode);
                Assert.Contains("Select a cover image", await incomplete.Content.ReadAsStringAsync());
            }
            fields["CoverId"] = media.Id.ToString();
            Guid id;
            using (var saved = await PostAsync(manager, "/Admin/Blog/Articles/Save", fields))
            {
                if (saved.StatusCode != HttpStatusCode.Redirect)
                    Assert.Fail(await saved.Content.ReadAsStringAsync());
                id = ResponseId(saved);
            }

            const string original = "/en/blog/scheduled";
            using (var draft = await visitor.GetAsync(original))
                Assert.Equal(HttpStatusCode.NotFound, draft.StatusCode);
            Assert.DoesNotContain(original, await visitor.GetStringAsync("/sitemap.xml"));
            Assert.Contains("noindex,follow", await visitor.GetStringAsync("/en/blog"));
            var existing = await manager.GetStringAsync($"/Admin/Blog/Articles/Edit/{id}");
            fields["Id"] = id.ToString();
            fields["Version"] = Hidden(existing, "Version");
            fields["EditToken"] = Hidden(existing, "EditToken");
            fields["__RequestVerificationToken"] = AntiforgeryToken(existing);

            clock.UtcNow = publish;
            var publicHtml = await visitor.GetStringAsync(original);
            Assert.Contains("<title>Custom SEO title</title>", publicHtml);
            Assert.Contains("https://a98m.ir/en/blog/scheduled", publicHtml);
            Assert.Contains("article:published_time", publicHtml);
            Assert.Contains("BlogPosting", publicHtml);
            Assert.Contains("Cover alternative text", publicHtml);
            Assert.Contains("/public-assets/blog.js", publicHtml);
            Assert.Contains("/public-assets/blog.css", publicHtml);
            Assert.NotEmpty(await visitor.GetByteArrayAsync("/public-assets/blog.js"));
            Assert.NotEmpty(await visitor.GetByteArrayAsync("/public-assets/blog.css"));
            Assert.Contains("<code class=\"language-csharp\">", publicHtml);
            Assert.Matches(@"(?s)<figure><img [^>]+><figcaption>Image caption</figcaption></figure>", publicHtml);
            Assert.DoesNotContain("href=\"https://example.com/image\"", publicHtml);
            Assert.Single(Regex.Matches(publicHtml, "<h1(?:>| )").Cast<Match>());
            Assert.DoesNotContain("<script>bad", publicHtml);
            Assert.Contains(original, await visitor.GetStringAsync("/sitemap.xml"));
            var archive = await visitor.GetStringAsync("/en/blog");
            Assert.Contains("Scheduled demo", archive);
            Assert.DoesNotContain("/public-assets/blog.js", archive);
            Assert.DoesNotContain("data-reading-progress", archive);
            Assert.Contains("Scheduled demo", await visitor.GetStringAsync("/en/blog/category/technical"));
            Assert.Contains("Scheduled demo", await visitor.GetStringAsync("/en/blog/tag/csharp"));
            Assert.Contains("noindex,follow", await visitor.GetStringAsync("/en/blog?q=Scheduled"));
            Assert.Contains("Sitemap: https://a98m.ir/sitemap.xml", await visitor.GetStringAsync("/robots.txt"));

            fields["PublishTime"] = BlogDates.TehranTime(publish.AddDays(1)).ToString("yyyy-MM-ddTHH:mm",
                CultureInfo.InvariantCulture);
            using (var badDate = await PostAsync(manager, "/Admin/Blog/Articles/Save", fields))
            {
                Assert.Equal(HttpStatusCode.OK, badDate.StatusCode);
                Assert.Contains("date of first publication cannot be changed", await badDate.Content.ReadAsStringAsync());
            }
            fields.Remove("PublishTime");
            var equivalentId = await CheckSeoRelationsAsync(manager, visitor, id, category, tag, original);
            var linked = await manager.GetStringAsync($"/Admin/Blog/Articles/Edit/{id}");
            fields["Version"] = Hidden(linked, "Version");
            fields["EditToken"] = Hidden(linked, "EditToken");
            fields["__RequestVerificationToken"] = AntiforgeryToken(linked);
            fields["AlternateId"] = equivalentId.ToString();
            fields["Slug"] = "renamed";
            fields["SeoTitle"] = "Fresh SEO title";
            fields["NoIndex"] = "true";
            using (var updated = await PostAsync(manager, "/Admin/Blog/Articles/Save", fields))
                Assert.Equal(id, ResponseId(updated));
            using (var redirect = await visitor.GetAsync(original))
            {
                Assert.Equal(HttpStatusCode.MovedPermanently, redirect.StatusCode);
                Assert.Equal("/en/blog/renamed", redirect.Headers.Location?.OriginalString);
            }
            var renamed = await visitor.GetStringAsync("/en/blog/renamed");
            Assert.Contains("Fresh SEO title", renamed);
            Assert.Contains("noindex,follow", renamed);
            Assert.Contains(BlogDates.Iso(publish), renamed);
            Assert.DoesNotContain("/en/blog/renamed", await visitor.GetStringAsync("/sitemap.xml"));

            var editAgain = await manager.GetStringAsync($"/Admin/Blog/Articles/Edit/{id}");
            fields["Version"] = Hidden(editAgain, "Version");
            fields["EditToken"] = Hidden(editAgain, "EditToken");
            fields["__RequestVerificationToken"] = AntiforgeryToken(editAgain);
            fields["Slug"] = "final-address";
            fields["NoIndex"] = "false";
            using (var updated = await PostAsync(manager, "/Admin/Blog/Articles/Save", fields))
                Assert.Equal(id, ResponseId(updated));
            const string finalUrl = "/en/blog/final-address";
            var historicalUrls = new[] { original, "/en/blog/renamed" };
            foreach (var url in historicalUrls)
            {
                using var redirect = await visitor.GetAsync(url);
                Assert.Equal(HttpStatusCode.MovedPermanently, redirect.StatusCode);
                Assert.Equal(finalUrl, redirect.Headers.Location?.OriginalString);
            }
            Assert.Contains(finalUrl, await visitor.GetStringAsync("/sitemap.xml"));
            Assert.Contains(finalUrl, await visitor.GetStringAsync("/en/blog"));

            var final = await manager.GetStringAsync($"/Admin/Blog/Articles/Edit/{id}");
            using (var deleted = await PostAsync(manager, $"/Admin/Blog/Articles/{id}/delete", new()
            {
                ["version"] = Hidden(final, "Version"), ["__RequestVerificationToken"] = AntiforgeryToken(final)
            }))
                Assert.Equal(HttpStatusCode.Redirect, deleted.StatusCode);
            var sitemapAfterDelete = await visitor.GetStringAsync("/sitemap.xml");
            var archiveAfterDelete = await visitor.GetStringAsync("/en/blog");
            foreach (var url in historicalUrls.Append(finalUrl))
            {
                using var gone = await visitor.GetAsync(url);
                Assert.Equal(HttpStatusCode.Gone, gone.StatusCode);
                Assert.Contains("Page removed", await gone.Content.ReadAsStringAsync());
                Assert.DoesNotContain(url, sitemapAfterDelete);
                Assert.DoesNotContain(url, archiveAfterDelete);
            }
            using (var removedImage = await visitor.GetAsync("/media/blog/" + media.Id))
                Assert.Equal(HttpStatusCode.NotFound, removedImage.StatusCode);
        }
        finally
        {
            await using var cleanup = OpenDatabase(connection);
            await cleanup.Database.EnsureDeletedAsync();
            storage.Delete(recursive: true);
        }
    }

    private static async Task<Guid> CheckSeoRelationsAsync(HttpClient manager, HttpClient visitor, Guid id, Guid category,
        Guid tag, string original)
    {
        var create = await manager.GetStringAsync("/Admin/Blog/Articles/Create");
        var token = AntiforgeryToken(create);
        var faCategory = await CreateTermAsync(manager, token, "Category", "فنی", "fa");
        var editToken = Hidden(create, "EditToken");
        var faImage = await UploadImageAsync(manager, token, editToken);
        var equivalent = ArticleFields(faCategory, tag, faImage, token, editToken);
        equivalent["Title"] = "مقالهٔ هم‌ارز";
        equivalent["Slug"] = "معادل";
        equivalent["Culture"] = "fa";
        equivalent["AlternateId"] = id.ToString();
        equivalent.Remove("Tags");
        Guid equivalentId;
        using (var saved = await PostAsync(manager, "/Admin/Blog/Articles/Save", equivalent))
        {
            if (saved.StatusCode != HttpStatusCode.Redirect)
                Assert.Fail(await saved.Content.ReadAsStringAsync());
            equivalentId = ResponseId(saved);
        }
        var related = await visitor.GetStringAsync(original);
        Assert.Contains("hreflang=\"fa\"", related);
        Assert.Contains("hreflang=\"en\"", related);
        Assert.Contains("hreflang=\"en\" href=\"https://a98m.ir" + original,
            await visitor.GetStringAsync("/fa/blog/" + Uri.EscapeDataString("معادل")));

        var duplicateForm = await manager.GetStringAsync("/Admin/Blog/Articles/Create");
        var duplicateToken = AntiforgeryToken(duplicateForm);
        var duplicateEdit = Hidden(duplicateForm, "EditToken");
        var duplicateImage = await UploadImageAsync(manager, duplicateToken, duplicateEdit);
        var duplicate = ArticleFields(category, tag, duplicateImage, duplicateToken, duplicateEdit);
        duplicate["Slug"] = "equivalent";
        duplicate["CanonicalUrl"] = "https://a98m.ir" + original;
        using (var duplicateSaved = await PostAsync(manager, "/Admin/Blog/Articles/Save", duplicate))
        {
            if (duplicateSaved.StatusCode != HttpStatusCode.Redirect)
                Assert.Fail(await duplicateSaved.Content.ReadAsStringAsync());
        }
        Assert.Contains("\"canonical\" href=\"https://a98m.ir" + original,
            await visitor.GetStringAsync("/en/blog/equivalent"));
        Assert.DoesNotContain("/en/blog/equivalent", await visitor.GetStringAsync("/sitemap.xml"));
        return equivalentId;
    }

    private static async Task<Guid> CreateTermAsync(HttpClient client, string token, string kind, string name,
        string culture = "en")
    {
        using var response = await PostAsync(client, $"/Admin/Blog/Terms/{kind}/Save", new()
        {
            ["__RequestVerificationToken"] = token, ["Culture"] = culture, ["Name"] = name,
            ["EditToken"] = Guid.NewGuid().ToString()
        });
        if (response.StatusCode != HttpStatusCode.Redirect)
        {
            var html = await response.Content.ReadAsStringAsync();
            Assert.Fail($"{response.StatusCode}: {Regex.Match(html, "<div[^>]*validation-summary-errors[^>]*>.*?</div>", RegexOptions.Singleline).Value}");
        }
        return ResponseId(response);
    }

    private static async Task<UploadedImage> UploadImageAsync(HttpClient client, string token, string editToken)
    {
        using var surface = SKSurface.Create(new SKImageInfo(640, 320));
        surface.Canvas.Clear(SKColors.DarkRed);
        using var encoded = surface.Snapshot().Encode(SKEncodedImageFormat.Png, 100);
        using var content = new MultipartFormDataContent();
        var image = new ByteArrayContent(encoded.ToArray());
        image.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        content.Add(image, "file", "cover.png");
        content.Add(new StringContent(token), "__RequestVerificationToken");
        content.Add(new StringContent(editToken), "editToken");
        using var response = await client.PostAsync("/Admin/Blog/Media/Upload", content);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<UploadedImage>())!;
    }

    private static Dictionary<string, string> ArticleFields(Guid category, Guid tag, UploadedImage media,
        string token, string editToken) => new()
    {
        ["__RequestVerificationToken"] = token, ["EditToken"] = editToken, ["Culture"] = "en",
        ["Title"] = "Scheduled demo", ["Slug"] = "scheduled", ["Summary"] = "A scheduled test article.",
        ["Markdown"] = $"# Body heading\n\n[![Image]({media.Url})](https://example.com/image)\n\n" +
            "```csharp\nvar sample = 1;\n```\n\n<script>bad</script>",
        ["CategoryId"] = category.ToString(), ["Tags"] = tag.ToString(), ["CoverId"] = media.Id.ToString(),
        [$"Images[{media.Id}].Alt"] = "Cover alternative text", [$"Images[{media.Id}].Caption"] = "Image caption",
        ["SeoTitle"] = "Custom SEO title"
    };

    private static Task<HttpResponseMessage> PostAsync(HttpClient client, string path, Dictionary<string, string> data) =>
        client.PostAsync(path, new FormUrlEncodedContent(data));

    private static Guid ResponseId(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        return Guid.Parse(response.Headers.Location!.OriginalString.Split('/').Last());
    }

    private static string Hidden(string html, string field)
    {
        var match = Regex.Match(html, $"name=\"{Regex.Escape(field)}\"[^>]*value=\"([^\"]*)\"");
        Assert.True(match.Success, $"Could not find {field} in the edit form.");
        return WebUtility.HtmlDecode(match.Groups[1].Value);
    }

    private sealed record UploadedImage(Guid Id, string Url);

    private sealed class BlogClock(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset UtcNow { get; set; } = now;
        public override DateTimeOffset GetUtcNow() => UtcNow;
    }
}
