using A98M.Infrastructure.Seeding;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace A98M.Infrastructure.Accounts;

public static class AccountsServices
{
    public const string AdminRole = "Admin";
    public const string AdminPolicy = "A98M.Admin";

    public static IServiceCollection AddA98MAccounts(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<IdentityContext>((provider, options) =>
        {
            var connectionString = provider.GetRequiredService<IConfiguration>().GetConnectionString("A98M");
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new InvalidOperationException("Set ConnectionStrings:A98M before running the application.");

            options.UseSqlServer(connectionString, sql =>
                sql.UseCompatibilityLevel(160).MigrationsHistoryTable("__EFMigrationsHistory", "dbo"));
        });
        services.AddIdentity<IdentityUser, IdentityRole>()
            .AddEntityFrameworkStores<IdentityContext>();
        services.AddAuthorizationBuilder().AddPolicy(AdminPolicy, policy =>
            policy.AddAuthenticationSchemes(IdentityConstants.ApplicationScheme)
                .RequireAuthenticatedUser().RequireRole(AdminRole));

        services.AddOptions<AdminBootstrapOptions>().Bind(configuration.GetSection("AdminBootstrap"))
            .Validate(options => !options.Enabled || (!string.IsNullOrWhiteSpace(options.UserName)
                                                       && !string.IsNullOrWhiteSpace(options.Password)),
                "Admin bootstrap requires a username and password from configuration.")
            .Validate<IHostEnvironment>((options, environment) =>
                    !options.AllowWeakDevelopmentPassword || environment.IsDevelopment(),
                "The admin bootstrap password exception is available only in Development.")
            .ValidateOnStart();
        services.AddScoped<AccountsSeeder>();
        services.AddScoped<IModuleSeeder>(provider => provider.GetRequiredService<AccountsSeeder>());

        services.AddHealthChecks().AddCheck<IdentityDatabaseHealthCheck>("identity-sql", tags: ["sql"]);
        return services;
    }
}

