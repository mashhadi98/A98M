using System.Text.RegularExpressions;
using A98M.Domain.Projects;
using A98M.Infrastructure.Blog;
using A98M.Infrastructure.Projects;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace A98M.Integration.Tests;

public sealed partial class WebFoundationTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ProjectsMigrationCanBeReplayedAndEnforcesContentConstraints(bool existingModules)
    {
        var connection = TestConnection();
        await using var identity = OpenDatabase(connection);
        try
        {
            if (existingModules)
            {
                await identity.Database.MigrateAsync();
                await using var blog = new BlogContext(new DbContextOptionsBuilder<BlogContext>()
                    .UseSqlServer(connection.ConnectionString, sql =>
                        sql.UseCompatibilityLevel(160).MigrationsHistoryTable("__BlogMigrationsHistory", "dbo")).Options);
                await blog.Database.MigrateAsync();
            }
            else
            {
                var adminConnection = new SqlConnectionStringBuilder(connection.ConnectionString)
                {
                    InitialCatalog = "master"
                };
                await using var server = new SqlConnection(adminConnection.ConnectionString);
                await server.OpenAsync();
                await using var createDatabase = server.CreateCommand();
                // TestConnection generates the database name from a GUID.
                createDatabase.CommandText = $"CREATE DATABASE [{connection.InitialCatalog}]";
                await createDatabase.ExecuteNonQueryAsync();
            }

            var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:A98M"] = connection.ConnectionString
            }).Build();
            await using var provider = new ServiceCollection()
                .AddSingleton<IConfiguration>(configuration)
                .AddA98MProjects()
                .BuildServiceProvider();
            await using var scope = provider.CreateAsyncScope();
            var projects = scope.ServiceProvider.GetRequiredService<ProjectsContext>();
            var migrator = projects.GetService<IMigrator>();
            Assert.False(projects.Database.HasPendingModelChanges());
            var script = migrator.GenerateScript(options: MigrationsSqlGenerationOptions.Idempotent);
            await using var sql = new SqlConnection(connection.ConnectionString);
            await sql.OpenAsync();
            await RunSqlBatchesAsync(sql, script);
            await RunSqlBatchesAsync(sql, script);
            Assert.Single(await projects.Database.GetAppliedMigrationsAsync());

            var persian = ProjectFixture("fa", "sample");
            var english = ProjectFixture("en", "sample");
            projects.AddRange(persian, english);
            await projects.SaveChangesAsync();

            await AssertProjectsConstraintAsync(projects, ProjectFixture("fa", "sample"), 2601);
            await AssertProjectsConstraintAsync(projects, ProjectFixture("FA", "uppercase"), 547);
            await AssertProjectsConstraintAsync(projects,
                new FeaturedProject { Language = "en", ProjectId = persian.Id, Position = 1 }, 547);
            await AssertProjectsConstraintAsync(projects,
                new FeaturedProject { Language = "fa", ProjectId = persian.Id, Position = 4 }, 547);

            projects.FeaturedProjects.Add(new FeaturedProject { Language = "fa", ProjectId = persian.Id, Position = 1 });
            var alsoPersian = ProjectFixture("fa", "second");
            projects.Add(alsoPersian);
            projects.Urls.Add(new ProjectUrl { Language = "fa", Slug = "sample", ProjectId = persian.Id, IsCurrent = true });
            projects.Urls.Add(new ProjectUrl { Language = "fa", Slug = "removed", DeletedAtUtc = DateTimeOffset.UtcNow });
            await projects.SaveChangesAsync();

            await AssertProjectsConstraintAsync(projects,
                new FeaturedProject { Language = "fa", ProjectId = alsoPersian.Id, Position = 1 }, 2601);
            await AssertProjectsConstraintAsync(projects,
                new ProjectUrl { Language = "fa", Slug = "removed", ProjectId = alsoPersian.Id }, 2627);
            await AssertProjectsConstraintAsync(projects,
                new ProjectUrl { Language = "fa", Slug = "other", ProjectId = persian.Id, IsCurrent = true }, 2601);

            await migrator.MigrateAsync("0");
            Assert.Empty(await projects.Database.GetAppliedMigrationsAsync());
            if (existingModules)
            {
                await using var legacy = sql.CreateCommand();
                legacy.CommandText = """
                    SELECT CASE WHEN OBJECT_ID(N'auth.AspNetUsers', N'U') IS NOT NULL
                        AND OBJECT_ID(N'blog.Articles', N'U') IS NOT NULL THEN 1 ELSE 0 END
                    """;
                Assert.Equal(1, await legacy.ExecuteScalarAsync());
            }
        }
        finally
        {
            await identity.Database.EnsureDeletedAsync();
        }
    }

    private static Project ProjectFixture(string language, string slug) => new()
    {
        Id = Guid.NewGuid(),
        Language = language,
        Slug = slug,
        Title = slug,
        Summary = "Summary",
        MarkdownBody = "## Details",
        Role = "Developer",
        CreatedAtUtc = DateTimeOffset.UtcNow,
        UpdatedAtUtc = DateTimeOffset.UtcNow
    };

    private static async Task AssertProjectsConstraintAsync(ProjectsContext projects, object entity, int expectedError)
    {
        projects.ChangeTracker.Clear();
        projects.Add(entity);
        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => projects.SaveChangesAsync());
        Assert.Equal(expectedError, Assert.IsType<SqlException>(exception.InnerException).Number);
        projects.ChangeTracker.Clear();
    }

    private static async Task RunSqlBatchesAsync(SqlConnection sql, string script)
    {
        foreach (var batch in Regex.Split(script, @"^GO[ \t]*\r?$", RegexOptions.Multiline))
        {
            if (string.IsNullOrWhiteSpace(batch))
                continue;
            await using var command = sql.CreateCommand();
            command.CommandText = batch;
            await command.ExecuteNonQueryAsync();
        }
    }
}
