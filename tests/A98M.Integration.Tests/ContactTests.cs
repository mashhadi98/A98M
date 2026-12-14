using System.Net;
using System.Text;
using A98M.Application.Technical;
using A98M.Domain.Contact;
using A98M.Infrastructure.Contact;
using A98M.Web.Contact;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace A98M.Integration.Tests;

public sealed partial class WebFoundationTests
{
    [Fact]
    public async Task ContactValidatesBothFormsAndManagesTheInboxWithoutResubmitting()
    {
        var connection = TestConnection();
        var storage = Directory.CreateTempSubdirectory("a98m-contact-");
        try
        {
            await using var identity = OpenDatabase(connection);
            await identity.Database.MigrateAsync();
            await using var blog = OpenBlog(connection);
            await blog.Database.MigrateAsync();
            await using var portfolio = OpenPortfolio(connection);
            await portfolio.Database.MigrateAsync();
            await using var db = OpenContact(connection);
            await db.Database.MigrateAsync();
            await using var site = new TestSite(ContactSettings(connection, storage));
            using var visitor = CreateClient(site);
            using var manager = CreateClient(site);
            var captcha = site.Services.GetRequiredService<ILocalCaptcha>();

            using var initial = await visitor.GetAsync("/en");
            var home = await initial.Content.ReadAsStringAsync();
            var cookie = initial.Headers.GetValues("Set-Cookie").Single(value => value.StartsWith(ContactCaptcha.CookieName + "="))
                .Split(';')[0][(ContactCaptcha.CookieName.Length + 1)..];
            var initialId = Hidden(home, "CaptchaId");
            var imagePath = $"/en/contact/challenge/{initialId}/image";
            using var image = await visitor.GetAsync(imagePath);
            Assert.Equal("image/png", image.Content.Headers.ContentType?.MediaType);
            Assert.Equal(0x89, (await image.Content.ReadAsByteArrayAsync())[0]);
            using var audio = await visitor.GetAsync($"/en/contact/challenge/{initialId}/audio");
            Assert.Equal("audio/wav", audio.Content.Headers.ContentType?.MediaType);
            Assert.StartsWith("RIFF", Encoding.ASCII.GetString(await audio.Content.ReadAsByteArrayAsync()));
            using (var inaccessible = await manager.GetAsync(imagePath))
                Assert.Equal(HttpStatusCode.NotFound, inaccessible.StatusCode);

            var incomplete = ContactData(home);
            incomplete.Remove("Subject");
            using (var missing = await PostContactAsync(visitor, "/en/contact", incomplete))
            {
                Assert.Equal(HttpStatusCode.UnprocessableEntity, missing.StatusCode);
                var invalid = await missing.Content.ReadAsStringAsync();
                Assert.Contains("This field is required.", invalid);
                Assert.Contains("test@example.com", invalid);
                Assert.Equal(initialId, Hidden(invalid, "CaptchaId"));
            }
            Assert.Empty(await db.Messages.ToListAsync());
            using var wrong = await PostContactAsync(visitor, "/en/contact", ContactData(home, captchaAnswer: "000000"));
            Assert.Equal(HttpStatusCode.UnprocessableEntity, wrong.StatusCode);
            var fresh = await wrong.Content.ReadAsStringAsync();
            Assert.NotEqual(initialId, Hidden(fresh, "CaptchaId"));
            var answer = captcha.GetDisplayCode(Hidden(fresh, "CaptchaId"), "en:" + cookie);
            Assert.NotNull(answer);
            var valid = ContactData(fresh, captchaAnswer: answer);
            using (var sent = await PostAsync(visitor, "/en/contact", valid))
            {
                Assert.Equal(HttpStatusCode.SeeOther, sent.StatusCode);
                Assert.Equal("/en#contact", sent.Headers.Location?.OriginalString);
            }
            Assert.Contains("Thank you for your message.", await visitor.GetStringAsync("/en"));
            Assert.DoesNotContain("Thank you for your message.", await visitor.GetStringAsync("/en"));
            using (var replay = await PostContactAsync(visitor, "/en/contact", valid))
                Assert.Equal(HttpStatusCode.UnprocessableEntity, replay.StatusCode);

            var persian = await visitor.GetStringAsync("/fa/contact");
            var persianAnswer = captcha.GetDisplayCode(Hidden(persian, "CaptchaId"), "fa:" + cookie);
            Assert.NotNull(persianAnswer);
            using (var sentFa = await PostContactAsync(visitor, "/fa/contact",
                       ContactData(persian, surface: "page", captchaAnswer: persianAnswer, subject: "Persian fixture")))
            {
                Assert.Equal(HttpStatusCode.OK, sentFa.StatusCode);
                var success = WebUtility.HtmlDecode(await sentFa.Content.ReadAsStringAsync());
                Assert.Contains("از پیام شما متشکرم.", success);
                Assert.DoesNotContain("data-contact-form", success);
            }
            using (var limited = await PostContactAsync(visitor, "/fa/contact",
                       ContactData(persian, surface: "page", subject: "Rate-limited text")))
            {
                Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
                Assert.NotNull(limited.Headers.RetryAfter);
                Assert.Contains("Rate-limited text", await limited.Content.ReadAsStringAsync());
            }
            var stored = await db.Messages.AsNoTracking().ToListAsync();
            Assert.Equal(2, stored.Count);
            Assert.All(stored, message =>
            {
                Assert.False(message.IsRead);
                Assert.Null(message.Phone);
                Assert.Equal(TimeSpan.Zero, message.CreatedAtUtc.Offset);
            });

            using (var anonymous = await visitor.GetAsync("/Admin/ContactMessages"))
                Assert.Equal(HttpStatusCode.Redirect, anonymous.StatusCode);
            var login = AntiforgeryToken(await manager.GetStringAsync("/Admin/Account/Login"));
            using (var authenticated = await SubmitLoginAsync(manager, "contact-admin", "LocalContact!2026", login))
                Assert.Equal(HttpStatusCode.Redirect, authenticated.StatusCode);
            var list = await manager.GetStringAsync("/Admin/ContactMessages?isRead=false&q=test%40example.com");
            Assert.Contains("Persian fixture", list);
            Assert.Contains("Contact fixture", list);
            var entry = Assert.Single(stored, item => item.Language == "en");
            var path = "/Admin/ContactMessages/" + entry.Id;
            var details = await manager.GetStringAsync(path);
            Assert.Contains("&lt;script&gt;", details);
            Assert.DoesNotContain("<script>bad", details);
            using (var unauthorizedChange = await PostAsync(manager, path + "/read", new() { ["isRead"] = "true" }))
                Assert.Equal(HttpStatusCode.BadRequest, unauthorizedChange.StatusCode);
            using (var read = await PostAsync(manager, path + "/read", new()
                   { ["isRead"] = "true", ["__RequestVerificationToken"] = AntiforgeryToken(details) }))
                Assert.Equal(HttpStatusCode.Redirect, read.StatusCode);
            Assert.Contains("Contact fixture", await manager.GetStringAsync("/Admin/ContactMessages?isRead=true&q=Contact"));
            Assert.DoesNotContain("Contact fixture", await manager.GetStringAsync("/Admin/ContactMessages?isRead=false&q=Contact"));
            using (var unread = await PostAsync(manager, path + "/read", new()
                   { ["isRead"] = "false", ["__RequestVerificationToken"] = AntiforgeryToken(details) }))
                Assert.Equal(HttpStatusCode.Redirect, unread.StatusCode);
            Assert.Contains("Contact fixture", await manager.GetStringAsync("/Admin/ContactMessages?isRead=false&q=Contact"));
            var confirmation = await manager.GetStringAsync(path + "/delete");
            Assert.Contains("Delete contact message?", confirmation);
            Assert.True(await db.Messages.AnyAsync(item => item.Id == entry.Id));
            using (var deleted = await PostAsync(manager, path + "/delete", new()
                   { ["__RequestVerificationToken"] = AntiforgeryToken(confirmation) }))
                Assert.Equal(HttpStatusCode.Redirect, deleted.StatusCode);
            Assert.False(await db.Messages.AnyAsync(item => item.Id == entry.Id));

            var received = DateTimeOffset.UtcNow;
            db.Messages.AddRange(Enumerable.Range(1, 21).Select(index => new ContactMessage
            {
                Id = Guid.NewGuid(), Language = "en", FullName = "Pagination fixture", Email = "page@example.com",
                Subject = $"Paged message {index:D2}", Message = "body", CreatedAtUtc = received.AddSeconds(index)
            }));
            await db.SaveChangesAsync();
            var newest = await manager.GetStringAsync("/Admin/ContactMessages?isRead=false&q=Pagination");
            Assert.Contains("Paged message 21", newest);
            Assert.DoesNotContain("Paged message 01", newest);
            var oldest = await manager.GetStringAsync("/Admin/ContactMessages?isRead=false&q=Pagination&page=2");
            Assert.Contains("Paged message 01", oldest);
            Assert.DoesNotContain("Paged message 21", oldest);
        }
        finally
        {
            await using var cleanup = OpenDatabase(connection);
            await cleanup.Database.EnsureDeletedAsync();
            storage.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task ContactSwitchesToLocalOnlyAfterServerReportsGoogleUnavailable()
    {
        var connection = TestConnection();
        var storage = Directory.CreateTempSubdirectory("a98m-contact-captcha-");
        try
        {
            await using var db = OpenContact(connection);
            await db.Database.MigrateAsync();
            var settings = ContactSettings(connection, storage);
            settings["AdminBootstrap:Enabled"] = "false";
            settings["Recaptcha:SiteKey"] = "fixture-site-key";
            settings["Recaptcha:Secret"] = "fixture-secret";
            settings["Recaptcha:ExpectedHostName"] = "a98m.ir";
            await using var configured = new TestSite(settings);
            await using var site = configured.WithWebHostBuilder(builder =>
                builder.ConfigureServices(services => services.AddSingleton<ICaptchaVerifier, ContactGoogleStub>()));
            using var visitor = CreateClient(site);
            var google = await visitor.GetStringAsync("/en/contact");
            Assert.Contains("data-contact-google=\"fixture-site-key\"", google);
            Assert.DoesNotContain("fixture-secret", google);
            Assert.DoesNotContain("name=\"CaptchaId\"", google);

            var request = ContactData(google, surface: "page");
            request["Intent"] = "refresh";
            using (var refresh = await PostContactAsync(visitor, "/en/contact", request))
                Assert.DoesNotContain("name=\"CaptchaId\"", await refresh.Content.ReadAsStringAsync());
            request.Remove("Intent");
            request["g-recaptcha-response"] = "rejected";
            using (var invalid = await PostContactAsync(visitor, "/en/contact", request))
            {
                Assert.Equal(HttpStatusCode.UnprocessableEntity, invalid.StatusCode);
                Assert.DoesNotContain("name=\"CaptchaId\"", await invalid.Content.ReadAsStringAsync());
            }
            Assert.Empty(await db.Messages.ToListAsync());

            request["g-recaptcha-response"] = "valid";
            using (var valid = await PostContactAsync(visitor, "/en/contact", request))
                Assert.Equal(HttpStatusCode.OK, valid.StatusCode);
            request["g-recaptcha-response"] = "exception";
            using (var unexpected = await PostContactAsync(visitor, "/en/contact", request))
            {
                Assert.Equal(HttpStatusCode.InternalServerError, unexpected.StatusCode);
                var html = await unexpected.Content.ReadAsStringAsync();
                Assert.Contains("Something went wrong", html);
                Assert.DoesNotContain("fixture internal failure", html);
            }
            request["g-recaptcha-response"] = "outage";
            using (var outage = await PostContactAsync(visitor, "/en/contact", request))
            {
                Assert.Equal(HttpStatusCode.UnprocessableEntity, outage.StatusCode);
                var fallback = await outage.Content.ReadAsStringAsync();
                Assert.Contains("Google verification is unavailable.", fallback);
                Assert.NotEmpty(Hidden(fallback, "CaptchaId"));
                Assert.Contains("test@example.com", fallback);
            }
            Assert.Single(await db.Messages.ToListAsync());

            using var failure = await visitor.GetAsync("/en/missing-contact-fixture");
            Assert.Equal(HttpStatusCode.NotFound, failure.StatusCode);
            Assert.Contains("Page not found", await failure.Content.ReadAsStringAsync());
            using var head = await visitor.SendAsync(new HttpRequestMessage(HttpMethod.Head, "/fa/missing-contact-fixture"));
            Assert.Equal(HttpStatusCode.NotFound, head.StatusCode);
            Assert.Empty(await head.Content.ReadAsStringAsync());
        }
        finally
        {
            await using var cleanup = OpenDatabase(connection);
            await cleanup.Database.EnsureDeletedAsync();
            storage.Delete(recursive: true);
        }
    }

    private static ContactContext OpenContact(SqlConnectionStringBuilder connection) => new(
        new DbContextOptionsBuilder<ContactContext>().UseSqlServer(connection.ConnectionString, sql =>
            sql.UseCompatibilityLevel(160).MigrationsHistoryTable("__ContactMigrationsHistory", "dbo")).Options);

    private static Dictionary<string, string?> ContactSettings(SqlConnectionStringBuilder connection, DirectoryInfo storage) =>
        new()
        {
            ["Storage:RootPath"] = storage.FullName,
            ["ConnectionStrings:A98M"] = connection.ConnectionString,
            ["AdminBootstrap:Enabled"] = "true",
            ["AdminBootstrap:UserName"] = "contact-admin",
            ["AdminBootstrap:Password"] = "LocalContact!2026"
        };

    private static Dictionary<string, string> ContactData(string html, string surface = "home", string? captchaAnswer = null,
        string subject = "Contact fixture")
    {
        var fields = new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = AntiforgeryToken(html), ["Surface"] = surface,
            ["FullName"] = "Contact Tester", ["Email"] = "test@example.com", ["Subject"] = subject,
            ["Message"] = "<script>bad</script>\nLine two."
        };
        if (html.Contains("name=\"CaptchaId\"", StringComparison.Ordinal))
        {
            fields["CaptchaId"] = Hidden(html, "CaptchaId");
            fields["CaptchaAnswer"] = captchaAnswer ?? "";
        }
        return fields;
    }

    private static async Task<HttpResponseMessage> PostContactAsync(HttpClient client, string path,
        Dictionary<string, string> fields)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = new FormUrlEncodedContent(fields) };
        request.Headers.Add("X-Contact-Fragment", "1");
        return await client.SendAsync(request);
    }

    private sealed class ContactGoogleStub : ICaptchaVerifier
    {
        public Task<CaptchaVerification> VerifyAsync(string responseToken, CancellationToken cancellationToken) =>
            Task.FromResult(responseToken switch
            {
                "valid" => CaptchaVerification.Valid,
                "outage" => CaptchaVerification.Unavailable,
                "exception" => throw new InvalidOperationException("fixture internal failure"),
                _ => CaptchaVerification.Invalid
            });
    }
}
