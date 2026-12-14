using A98M.Application.Contact;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace A98M.Infrastructure.Contact;

public static class ContactServices
{
    public static IServiceCollection AddA98MContact(this IServiceCollection services)
    {
        services.AddDbContext<ContactContext>((provider, options) =>
        {
            var connection = provider.GetRequiredService<IConfiguration>().GetConnectionString("A98M")
                ?? throw new InvalidOperationException("Set ConnectionStrings:A98M before running Contact.");
            options.UseSqlServer(connection, sql => sql.UseCompatibilityLevel(160)
                .MigrationsHistoryTable("__ContactMigrationsHistory", "dbo"));
        });
        services.AddScoped<IContactMessages, ContactMessages>();
        services.AddScoped<ContactSubmission>();
        return services;
    }
}
