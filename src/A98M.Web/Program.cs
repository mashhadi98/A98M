using A98M.Infrastructure;
using A98M.Infrastructure.Accounts;
using A98M.Infrastructure.Blog;
using A98M.Infrastructure.Contact;
using A98M.Infrastructure.Portfolio;
using A98M.Infrastructure.Seeding;
using A98M.Web.Blog;
using A98M.Web.Hosting;

const string seedArgument = "--seed";
var seedOnly = args.Contains(seedArgument, StringComparer.Ordinal);
var builder = WebApplication.CreateBuilder(seedOnly ? args.Where(arg => arg != seedArgument).ToArray() : args);
builder.Services.AddSingleton(services => AppStorage.Create(services.GetRequiredService<IConfiguration>(),
    services.GetRequiredService<IWebHostEnvironment>()));
builder.Logging.AddSiteLogging();
builder.Services.AddA98MAccounts(builder.Configuration);
builder.Services.AddA98MBlog();
builder.Services.AddA98MContact();
builder.Services.AddA98MPortfolio();
builder.Services.AddScoped<BlogBodyRenderer>();
builder.Services.AddA98MTechnicalServices(builder.Configuration, services => services.GetRequiredService<AppStorage>().Files);
builder.AddA98MWeb();

await using var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    _ = scope.ServiceProvider.GetRequiredService<IdentityContext>();
    if (seedOnly)
    {
        foreach (var seeder in scope.ServiceProvider.GetServices<IModuleSeeder>())
            await seeder.SeedAsync();
    }
    else if (app.Configuration.GetValue<bool>("AdminBootstrap:Enabled"))
    {
        await scope.ServiceProvider.GetRequiredService<AccountsSeeder>().SeedAsync();
    }
}

if (seedOnly)
{
    Console.WriteLine("Module seeding completed.");
    return;
}

app.UseExceptionHandler(branch => branch.Run(SiteErrors.HandleExceptionAsync));
app.UseStatusCodePages(context => SiteErrors.WriteAsync(context.HttpContext));
if (app.Environment.IsProduction())
    app.UseHsts();

app.UseHttpsRedirection();
app.Use(async (context, next) =>
{
    context.Response.Headers.XContentTypeOptions = "nosniff";
    context.Response.Headers.XFrameOptions = "DENY";
    context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    if (context.Request.Path.StartsWithSegments("/Admin"))
    {
        context.Response.Headers["X-Robots-Tag"] = "noindex";
        context.Response.Headers.CacheControl = "no-store";
    }

    await next();
});

app.MapStaticAssets();
app.UseWhen(context => context.Request.Path.StartsWithSegments("/Resume") &&
    context.Request.Path.Value!.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase),
    files => files.UseStaticFiles());
app.UseRouting();
app.UseRequestLocalization();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapGet("/", () => Results.Redirect("/fa", permanent: true));
app.MapControllers();
app.MapAreaControllerRoute("admin", "Admin", "Admin/{controller=Home}/{action=Index}");
app.MapControllerRoute("localized-home", "{culture:siteCulture}", new { controller = "Home", action = "Index" });

app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("A98M.Web.Hosting")
    .LogInformation("A98M web host initialized");
await app.RunAsync();

public partial class Program;

