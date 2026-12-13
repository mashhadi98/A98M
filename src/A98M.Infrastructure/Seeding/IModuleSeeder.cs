namespace A98M.Infrastructure.Seeding;

public interface IModuleSeeder
{
    Task SeedAsync(CancellationToken cancellationToken = default);
}
