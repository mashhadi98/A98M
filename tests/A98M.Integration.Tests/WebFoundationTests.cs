using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using A98M.Application.Caching;
using A98M.Infrastructure.Accounts;
using A98M.Infrastructure.Seeding;
using A98M.Web.Controllers;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace A98M.Integration.Tests;

public sealed partial class WebFoundationTests
{
    [Fact]
    public async Task HostsMvcPagesAndHealthEndpointsWithRealSqlIdentity()
    {
        const string admin = "fixture-admin";
        const string password = "TestOnly!941a";
        const string testKey = "test-fixture-integration-key-not-for-production";
        var connection = TestConnection();
        var storage = Directory.CreateTempSubdirectory("a98m-web-");
        try
        {
            await using var database = OpenDatabase(connection);
            await database.Database.MigrateAsync();
            await database.Database.MigrateAsync();
            Assert.Single(await database.Database.GetAppliedMigrationsAsync());
            await AssertIdentityTablesAsync(connection);
            await using var blog = OpenBlog(connection);
            await blog.Database.MigrateAsync();
            await using var portfolio = OpenPortfolio(connection);
            await portfolio.Database.MigrateAsync();

            var settings = new Dictionary<string, string?>
            {
                ["Storage:RootPath"] = storage.FullName,
                ["ConnectionStrings:A98M"] = connection.ConnectionString,
                ["AdminBootstrap:Enabled"] = "true",
                ["AdminBootstrap:UserName"] = admin,
                ["AdminBootstrap:Password"] = password,
                ["Integrations:N8n:ApiKey"] = testKey
            };
            await CheckAccountsSeedWithoutAdminAsync(settings);
            await using var factory = new TestSite(settings);
            using var client = CreateClient(factory);

            await using (var scope = factory.Services.CreateAsyncScope())
            {
                var seeder = scope.ServiceProvider.GetRequiredService<AccountsSeeder>();
                await seeder.SeedAsync();
                var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
                var account = Assert.Single(await users.GetUsersInRoleAsync(AccountsServices.AdminRole));
                Assert.Equal(admin, account.UserName);
                Assert.True(await users.CheckPasswordAsync(account, password));
                var request = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
                request.Request.Headers["X-Api-Key"] = testKey;
                var integration = await request.AuthenticateAsync("N8nApiKey");
                Assert.True(integration.Succeeded);
                Assert.False(integration.Principal!.IsInRole(AccountsServices.AdminRole));
            }

            await CheckSqlCacheAfterCommitAsync(factory.Services.GetRequiredService<IContentCache>(), connection);

            using var root = await client.GetAsync("/");
            Assert.Equal(HttpStatusCode.MovedPermanently, root.StatusCode);
            Assert.Equal("/fa", root.Headers.Location?.OriginalString);
            Assert.Contains("lang=\"fa\" dir=\"rtl\"", await client.GetStringAsync("/fa"));
            Assert.Contains("lang=\"en\" dir=\"ltr\"", await client.GetStringAsync("/en"));
            using var notFound = await client.GetAsync("/en/missing");
            Assert.Equal(HttpStatusCode.NotFound, notFound.StatusCode);
            Assert.Contains("Page not found", await notFound.Content.ReadAsStringAsync());

            Assert.Equal(new HealthResponse("healthy"), await client.GetFromJsonAsync<HealthResponse>("/health/live"));
            using var anonymousAdmin = await client.GetAsync("/Admin");
            Assert.Equal(HttpStatusCode.Redirect, anonymousAdmin.StatusCode);
            Assert.Contains("/Admin/Account/Login", anonymousAdmin.Headers.Location?.OriginalString);
            client.DefaultRequestHeaders.Add("X-Api-Key", testKey);
            using var anonymousReady = await client.GetAsync("/Admin/Health/Ready");
            Assert.Equal(HttpStatusCode.Unauthorized, anonymousReady.StatusCode);
            client.DefaultRequestHeaders.Remove("X-Api-Key");

            using var missingCsrf = await SubmitLoginAsync(client, admin, password, null);
            Assert.Equal(HttpStatusCode.BadRequest, missingCsrf.StatusCode);
            var token = AntiforgeryToken(await client.GetStringAsync("/Admin/Account/Login"));
            using var wrongPassword = await SubmitLoginAsync(client, admin, "incorrect", token);
            Assert.Equal(HttpStatusCode.OK, wrongPassword.StatusCode);
            Assert.Contains("Invalid username or password.", await wrongPassword.Content.ReadAsStringAsync());
            using var login = await SubmitLoginAsync(client, admin, password, token);
            Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
            Assert.Equal("/Admin", login.Headers.Location?.OriginalString);
            var cookie = Assert.Single(login.Headers.GetValues("Set-Cookie"), value => value.StartsWith("A98M.Admin="));
            Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);

            Assert.Equal(new HealthResponse("healthy"),
                await client.GetFromJsonAsync<HealthResponse>("/Admin/Health/Ready"));
            await CheckReadinessFailureAsync(settings, cookie, connection);

            var logoutToken = AntiforgeryToken(await client.GetStringAsync("/Admin"));
            using var logout = await client.PostAsync("/Admin/Account/Logout",
                new FormUrlEncodedContent([new("__RequestVerificationToken", logoutToken)]));
            Assert.Equal(HttpStatusCode.Redirect, logout.StatusCode);
            using var afterLogout = await client.GetAsync("/Admin/Health/Ready");
            Assert.Equal(HttpStatusCode.Unauthorized, afterLogout.StatusCode);
        }
        finally
        {
            await using var cleanup = OpenDatabase(connection);
            await cleanup.Database.EnsureDeletedAsync();
            storage.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task AdminSeedAllowsSimplePasswordOnlyInDevelopment()
    {
        const string admin = "local-fixture-admin";
        const string password = "345678";
        var connection = TestConnection();
        var storage = Directory.CreateTempSubdirectory("a98m-admin-seed-");
        try
        {
            await using var database = OpenDatabase(connection);
            await database.Database.MigrateAsync();
            var settings = new Dictionary<string, string?>
            {
                ["Storage:RootPath"] = storage.FullName,
                ["ConnectionStrings:A98M"] = connection.ConnectionString,
                ["AdminBootstrap:Enabled"] = "true",
                ["AdminBootstrap:AllowWeakDevelopmentPassword"] = "true",
                ["AdminBootstrap:UserName"] = admin,
                ["AdminBootstrap:Password"] = password
            };
            await using (var production = new TestSite(settings, environment: "Production"))
                Assert.Throws<OptionsValidationException>(() => _ = production.Services);
            Assert.Empty(await database.Users.AsNoTracking().ToListAsync());

            await using var development = new TestSite(settings, environment: "Development");
            using var client = CreateClient(development);
            var token = AntiforgeryToken(await client.GetStringAsync("/Admin/Account/Login"));
            using var login = await SubmitLoginAsync(client, admin, password, token);
            Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);

            await using var scope = development.Services.CreateAsyncScope();
            var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
            var account = Assert.Single(await users.GetUsersInRoleAsync(AccountsServices.AdminRole));
            Assert.Equal(admin, account.UserName);
            var ordinaryAccount = await users.CreateAsync(new IdentityUser("ordinary-fixture"), password);
            Assert.False(ordinaryAccount.Succeeded);
        }
        finally
        {
            await using var cleanup = OpenDatabase(connection);
            await cleanup.Database.EnsureDeletedAsync();
            storage.Delete(recursive: true);
        }
    }

    private static async Task CheckAccountsSeedWithoutAdminAsync(Dictionary<string, string?> settings)
    {
        await using var site = new TestSite(new Dictionary<string, string?>(settings)
        {
            ["AdminBootstrap:Enabled"] = "false"
        });
        await using var scope = site.Services.CreateAsyncScope();
        var seeder = Assert.Single(scope.ServiceProvider.GetServices<IModuleSeeder>().OfType<AccountsSeeder>());
        await seeder.SeedAsync();
        await seeder.SeedAsync();

        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        Assert.Equal(AccountsServices.AdminRole, Assert.Single(await roles.Roles.ToListAsync()).Name);
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        Assert.Empty(await users.Users.ToListAsync());
    }

    private static async Task CheckSqlCacheAfterCommitAsync(IContentCache cache, SqlConnectionStringBuilder connection)
    {
        await using var sql = new SqlConnection(connection.ConnectionString);
        await sql.OpenAsync();
        await using var setup = sql.CreateCommand();
        setup.CommandText = """
            CREATE TABLE dbo.PublicFixture (Value int NOT NULL);
            INSERT INTO dbo.PublicFixture (Value) VALUES (1);
            """;
        await setup.ExecuteNonQueryAsync();

        var query = new PublicFixtureQuery();
        Assert.Equal(1, await cache.GetOrCreateAsync<PublicFixtureQuery, int>(query));
        await SaveFixtureAsync(sql, 2, commit: false);
        Assert.Equal(1, await cache.GetOrCreateAsync<PublicFixtureQuery, int>(query));

        await SaveFixtureAsync(sql, 3, commit: true);
        Assert.Equal(new ContentCacheRefreshResult(1, 0), await cache.RefreshAfterCommitAsync(query.Groups));
        Assert.Equal(3, await cache.GetOrCreateAsync<PublicFixtureQuery, int>(query));
    }

    private static async Task SaveFixtureAsync(SqlConnection sql, int value, bool commit)
    {
        await using var transaction = (SqlTransaction)await sql.BeginTransactionAsync();
        await using var command = sql.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "UPDATE dbo.PublicFixture SET Value = @value";
        command.Parameters.AddWithValue("@value", value);
        await command.ExecuteNonQueryAsync();

        if (commit)
            await transaction.CommitAsync();
        else
            await transaction.RollbackAsync();
    }

    private static async Task CheckReadinessFailureAsync(Dictionary<string, string?> settings, string cookie,
        SqlConnectionStringBuilder original)
    {
        var unavailable = new SqlConnectionStringBuilder(original.ConnectionString)
        {
            InitialCatalog = original.InitialCatalog + "_missing"
        };
        var unavailableSettings = new Dictionary<string, string?>(settings)
        {
            ["ConnectionStrings:A98M"] = unavailable.ConnectionString,
            ["AdminBootstrap:Enabled"] = "false"
        };
        await using var host = new TestSite(unavailableSettings);
        using var client = CreateClient(host);
        client.DefaultRequestHeaders.Add("Cookie", cookie.Split(';')[0]);

        using var response = await client.GetAsync("/Admin/Health/Ready");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal(new HealthResponse("unhealthy"), await response.Content.ReadFromJsonAsync<HealthResponse>());
    }

    private static async Task AssertIdentityTablesAsync(SqlConnectionStringBuilder connection)
    {
        await using var sql = new SqlConnection(connection.ConnectionString);
        await sql.OpenAsync();
        await using var command = sql.CreateCommand();
        command.CommandText = "SELECT CONCAT(SCHEMA_NAME(schema_id), '.', name) FROM sys.tables ORDER BY 1";
        await using var reader = await command.ExecuteReaderAsync();
        var tables = new List<string>();
        while (await reader.ReadAsync())
            tables.Add(reader.GetString(0));

        Assert.Equal([
            "auth.AspNetRoleClaims", "auth.AspNetRoles", "auth.AspNetUserClaims", "auth.AspNetUserLogins",
            "auth.AspNetUserRoles", "auth.AspNetUsers", "auth.AspNetUserTokens", "dbo.__EFMigrationsHistory"
        ], tables);
    }

    private static Task<HttpResponseMessage> SubmitLoginAsync(HttpClient client, string user, string password, string? token)
    {
        var fields = new Dictionary<string, string>
        {
            ["UserName"] = user, ["Password"] = password, ["ReturnUrl"] = "https://example.com/"
        };
        if (token is not null)
            fields.Add("__RequestVerificationToken", token);

        return client.PostAsync("/Admin/Account/Login", new FormUrlEncodedContent(fields));
    }

    private static string AntiforgeryToken(string html)
    {
        var match = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]+value=\"([^\"]+)\"");
        Assert.True(match.Success);
        return WebUtility.HtmlDecode(match.Groups[1].Value);
    }

    private static HttpClient CreateClient(WebApplicationFactory<Program> factory) => factory.CreateClient(
        new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });

    private static SqlConnectionStringBuilder TestConnection() => new(
        Environment.GetEnvironmentVariable("A98M_TEST_SQL") ??
        "Server=DESKTOP-VV19P79\\SQL2025;Integrated Security=true;Encrypt=true;TrustServerCertificate=true")
    {
        InitialCatalog = "A98M_Tests_" + Guid.NewGuid().ToString("N"),
        ConnectTimeout = 3
    };

    private static IdentityContext OpenDatabase(SqlConnectionStringBuilder connection) => new(
        new DbContextOptionsBuilder<IdentityContext>().UseSqlServer(connection.ConnectionString, sql =>
            sql.UseCompatibilityLevel(160).MigrationsHistoryTable("__EFMigrationsHistory", "dbo")).Options);

    private sealed class TestSite(Dictionary<string, string?> settings, TimeProvider? clock = null,
        string environment = "Testing") : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment(environment);
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(settings));
            builder.ConfigureServices(services => services.AddScoped<IContentCacheLoader<PublicFixtureQuery, int>>(
                _ => new PublicFixtureLoader(settings["ConnectionStrings:A98M"]!)));
            if (clock is not null)
                builder.ConfigureServices(services => services.AddSingleton(clock));
        }
    }

    private sealed record PublicFixtureQuery : IContentCacheQuery<int>
    {
        public string CacheKey => "fa";
        public IReadOnlyCollection<ContentCacheGroup> Groups => [new("fixture", "public", "fa")];
    }

    private sealed class PublicFixtureLoader(string connectionString) : IContentCacheLoader<PublicFixtureQuery, int>
    {
        public async Task<int> LoadAsync(PublicFixtureQuery query, CancellationToken cancellationToken)
        {
            await using var sql = new SqlConnection(connectionString);
            await sql.OpenAsync(cancellationToken);
            await using var command = sql.CreateCommand();
            command.CommandText = "SELECT Value FROM dbo.PublicFixture";
            return (int)(await command.ExecuteScalarAsync(cancellationToken))!;
        }
    }
}

