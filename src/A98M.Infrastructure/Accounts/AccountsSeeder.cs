using A98M.Infrastructure.Seeding;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Options;

namespace A98M.Infrastructure.Accounts;

public sealed class AdminBootstrapOptions
{
    public bool Enabled { get; init; }
    public bool AllowWeakDevelopmentPassword { get; init; }
    public string? UserName { get; init; }
    public string? Password { get; init; }
}

public sealed class AccountsSeeder(
    IOptions<AdminBootstrapOptions> options,
    IdentityContext database,
    UserManager<IdentityUser> users,
    RoleManager<IdentityRole> roles) : IModuleSeeder
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var settings = options.Value;
        if ((await database.Database.GetPendingMigrationsAsync(cancellationToken)).Any())
            throw new InvalidOperationException("Apply the Identity migrations before seeding Accounts.");

        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        await LockSeedAsync(transaction, cancellationToken);

        var role = AccountsServices.AdminRole;
        if (!await roles.RoleExistsAsync(role))
            RequireSuccess(await roles.CreateAsync(new IdentityRole(role)));

        if (settings.Enabled)
            await CreateAdminAsync(settings, role);

        await transaction.CommitAsync(cancellationToken);
    }

    private async Task CreateAdminAsync(AdminBootstrapOptions settings, string role)
    {
        var existingAdmins = await users.GetUsersInRoleAsync(role);
        var account = await users.FindByNameAsync(settings.UserName!);
        if (existingAdmins.Count == 1 && existingAdmins[0].Id == account?.Id)
            return;

        if (existingAdmins.Count != 0 || account is not null)
            throw new InvalidOperationException("Admin bootstrap conflicts with an existing Identity account or role assignment.");

        account = new IdentityUser(settings.UserName!);
        if (settings.AllowWeakDevelopmentPassword)
        {
            account.PasswordHash = users.PasswordHasher.HashPassword(account, settings.Password!);
            RequireSuccess(await users.CreateAsync(account));
        }
        else
        {
            RequireSuccess(await users.CreateAsync(account, settings.Password!));
        }
        RequireSuccess(await users.AddToRoleAsync(account, role));
    }

    private async Task LockSeedAsync(IDbContextTransaction transaction, CancellationToken cancellationToken)
    {
        await using var command = database.Database.GetDbConnection().CreateCommand();
        command.Transaction = transaction.GetDbTransaction();
        command.CommandText = """
            DECLARE @result int;
            EXEC @result = sys.sp_getapplock
                @Resource = N'A98M.Accounts.AdminBootstrap',
                @LockMode = N'Exclusive',
                @LockOwner = N'Transaction',
                @LockTimeout = 10000;
            SELECT @result;
            """;
        if (await command.ExecuteScalarAsync(cancellationToken) is not int result || result < 0)
            throw new InvalidOperationException("Could not acquire the database lock for Accounts seeding.");
    }

    private static void RequireSuccess(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            var codes = string.Join(", ", result.Errors.Select(error => error.Code));
            throw new InvalidOperationException($"Accounts seeding failed ({codes}).");
        }
    }
}

