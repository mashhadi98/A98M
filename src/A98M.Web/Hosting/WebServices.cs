using System.Threading.RateLimiting;
using A98M.Infrastructure.Accounts;
using A98M.Web.Contact;
using A98M.Web.Portfolio;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.AspNetCore.DataProtection.Repositories;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApplicationModels;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.AspNetCore.RateLimiting;

namespace A98M.Web.Hosting;

internal static class WebServices
{
    public static void AddA98MWeb(this WebApplicationBuilder builder)
    {
        var services = builder.Services;
        services.AddControllersWithViews(options =>
        {
            options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
            options.Conventions.Add(new AdminAreaAuthorization());
        });

        services.AddLocalization();
        services.Configure<RequestLocalizationOptions>(options =>
        {
            options.SetDefaultCulture("fa-IR").AddSupportedCultures("fa-IR", "en-US")
                .AddSupportedUICultures("fa-IR", "en-US");
            options.RequestCultureProviders = [new SiteCultureProvider()];
        });
        services.Configure<RouteOptions>(options => options.ConstraintMap.Add("siteCulture", typeof(SiteCultureRoute)));
        services.Configure<ResumeOptions>(builder.Configuration.GetSection("Resume"));
        services.AddMemoryCache();
        services.AddScoped<ContactCaptcha>();
        services.AddScoped<ContactForms>();
        services.AddScoped<HomepageModels>();
        services.AddSingleton(PartitionedRateLimiter.Create<HttpContext, string>(context => PerClient(context, 5)));

        var protection = services.AddDataProtection().SetApplicationName("A98M.Web");
        if (OperatingSystem.IsWindows())
            protection.ProtectKeysWithDpapi(protectToLocalMachine: true);

        services.AddOptions<KeyManagementOptions>().Configure<AppStorage, ILoggerFactory>((options, storage, logger) =>
            options.XmlRepository = new FileSystemXmlRepository(new DirectoryInfo(storage.Keys), logger));

        services.ConfigureApplicationCookie(options =>
        {
            options.Cookie.Name = "A98M.Admin";
            options.Cookie.Path = "/Admin";
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.LoginPath = "/Admin/Account/Login";
            options.ExpireTimeSpan = TimeSpan.FromMinutes(60);
            options.Events.OnRedirectToLogin = context =>
            {
                if (context.Request.Path.StartsWithSegments("/Admin/Health"))
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                else
                    context.Response.Redirect(context.RedirectUri);

                return Task.CompletedTask;
            };
            options.Events.OnRedirectToAccessDenied = context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            };
        });

        services.AddAntiforgery(options =>
        {
            options.Cookie.Name = ContactCaptcha.CookieName;
            options.Cookie.Path = "/";
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.HttpOnly = true;
        });

        services.AddAuthentication().AddScheme<IntegrationApiKeyOptions, IntegrationApiKeyHandler>(
            IntegrationApiKeyOptions.Scheme, _ => { });
        services.AddOptions<IntegrationApiKeyOptions>(IntegrationApiKeyOptions.Scheme).BindConfiguration("Integrations:N8n");

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy("integration", context => PerClient(context, 60));
        });
    }

    private static RateLimitPartition<string> PerClient(HttpContext context, int permitLimit) =>
        RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.MapToIPv6().ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = permitLimit,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            });

    private sealed class AdminAreaAuthorization : IControllerModelConvention
    {
        public void Apply(ControllerModel controller)
        {
            if (controller.RouteValues.TryGetValue("area", out var area) &&
                string.Equals(area, "Admin", StringComparison.OrdinalIgnoreCase))
                controller.Filters.Add(new AuthorizeFilter(AccountsServices.AdminPolicy));
        }
    }
}

