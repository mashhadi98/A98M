using A98M.Application.Caching;
using A98M.Application.Technical;
using A98M.Infrastructure.Caching;
using A98M.Infrastructure.Technical;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace A98M.Infrastructure;

public static class InfrastructureServices
{
    public static IServiceCollection AddA98MTechnicalServices(this IServiceCollection services,
        IConfiguration configuration, Func<IServiceProvider, string> fileRoot)
    {
        services.AddOptions<ContentCacheOptions>().Bind(configuration.GetSection("ContentCache"))
            .Validate(options => options.DefaultTtl > TimeSpan.Zero, "ContentCache:DefaultTtl must be positive.")
            .ValidateOnStart();
        services.AddSingleton<IContentCache, MemoryContentCache>();

        services.AddOptions<ImageProcessingOptions>().Bind(configuration.GetSection("ImageProcessing"))
            .Validate(options => options.MaxBytes > 0 && options.MaxPixels > 0, "Image limits must be positive.")
            .ValidateOnStart();
        services.AddSingleton<IImageProcessor, ImageProcessor>();
        services.AddSingleton<IFileStore>(provider => new LocalFileStore(fileRoot(provider)));
        services.AddSingleton<IMarkdownRenderer, MarkdownRenderer>();

        services.AddOptions<RecaptchaOptions>().Bind(configuration.GetSection("Recaptcha"))
            .Validate(options => string.IsNullOrWhiteSpace(options.Secret) ||
                                 Uri.CheckHostName(options.ExpectedHostName) == UriHostNameType.Dns,
                "Recaptcha:ExpectedHostName is required when the secret is configured.")
            .ValidateOnStart();
        services.AddHttpClient<ICaptchaVerifier, GoogleCaptchaVerifier>(client => client.Timeout = TimeSpan.FromSeconds(4))
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<ILocalCaptcha, LocalCaptcha>();
        return services;
    }
}

