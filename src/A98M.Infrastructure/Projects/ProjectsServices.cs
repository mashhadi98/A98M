using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace A98M.Infrastructure.Projects;

public static class ProjectsServices
{
    public static IServiceCollection AddA98MProjects(this IServiceCollection services)
    {
        return services.AddDbContext<ProjectsContext>((provider, options) =>
        {
            var connectionString = provider.GetRequiredService<IConfiguration>().GetConnectionString("A98M")
                ?? throw new InvalidOperationException("Set ConnectionStrings:A98M before running Projects.");
            options.UseSqlServer(connectionString, sql => sql.UseCompatibilityLevel(160)
                .MigrationsHistoryTable(ProjectsContext.HistoryTable, ProjectsContext.Schema));
        });
    }
}
