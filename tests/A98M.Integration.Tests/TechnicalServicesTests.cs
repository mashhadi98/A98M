using System.Net;
using System.Text;
using A98M.Application.Technical;
using A98M.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SkiaSharp;
using Xunit;

namespace A98M.Integration.Tests;

public sealed class TechnicalServicesTests
{
    [Fact]
    public async Task StoresAndReadsFilesUsingOpaqueKeys()
    {
        var directory = Directory.CreateTempSubdirectory("a98m-files-");
        try
        {
            await using var provider = CreateServices(directory.FullName).BuildServiceProvider();
            var files = provider.GetRequiredService<IFileStore>();
            await using var source = new MemoryStream(Encoding.UTF8.GetBytes("test content"));
            var key = await files.SaveAsync(source);

            using (var reader = new StreamReader(files.OpenRead(key)))
                Assert.Equal("test content", await reader.ReadToEndAsync());

            Assert.Throws<ArgumentException>(() => files.OpenRead("../file"));
            Assert.Single(directory.GetFiles());
            files.Delete(key);
            Assert.Empty(directory.GetFiles());
        }
        finally
        {
            directory.Delete();
        }
    }

    [Fact]
    public async Task ConvertsPngToWebpAndRejectsBadOrOversizeInput()
    {
        await using var provider = CreateServices(Path.GetTempPath()).BuildServiceProvider();
        var processor = provider.GetRequiredService<IImageProcessor>();
        using var surface = SKSurface.Create(new SKImageInfo(750, 375));
        surface.Canvas.Clear(SKColors.DarkRed);
        using var image = surface.Snapshot();
        using var png = image.Encode(SKEncodedImageFormat.Png, 100);
        using var input = png.AsStream();

        var variants = await processor.CreateWebpVariantsAsync(input);

        Assert.Equal([320, 640, 750], variants.Select(item => item.Width));
        foreach (var variant in variants)
        {
            using var codec = SKCodec.Create(new MemoryStream(variant.Content));
            Assert.Equal(SKEncodedImageFormat.Webp, codec.EncodedFormat);
            Assert.Equal(variant.Width, codec.Info.Width);
            Assert.Equal(variant.Height, codec.Info.Height);
        }

        await Assert.ThrowsAsync<InvalidDataException>(() =>
            processor.CreateWebpVariantsAsync(new MemoryStream([0, 1, 2])));
        await Assert.ThrowsAsync<InvalidDataException>(() =>
            processor.CreateWebpVariantsAsync(new MemoryStream(new byte[10 * 1024 * 1024 + 1])));
    }

    [Fact]
    public async Task RendersSafeMarkdownAndConsumesLocalChallengesOnce()
    {
        await using var provider = CreateServices(Path.GetTempPath()).BuildServiceProvider();
        var markdown = provider.GetRequiredService<IMarkdownRenderer>();
        var output = markdown.Render("# Greeting\n\n**bold**\n\n<em>raw HTML</em>");
        Assert.Contains("<h1>Greeting</h1>", output);
        Assert.Contains("<strong>bold</strong>", output);
        Assert.DoesNotContain("<em>", output);

        var captcha = provider.GetRequiredService<ILocalCaptcha>();
        var challenge = captcha.Create();
        Assert.Equal(6, challenge.DisplayCode.Length);
        Assert.True(captcha.TryVerify(challenge.Id, challenge.DisplayCode.ToLowerInvariant()));
        Assert.False(captcha.TryVerify(challenge.Id, challenge.DisplayCode));

        var incorrect = captcha.Create();
        Assert.False(captcha.TryVerify(incorrect.Id, "wrong"));
        Assert.False(captcha.TryVerify(incorrect.Id, incorrect.DisplayCode));
    }

    [Theory]
    [InlineData(200, "{\"success\":true,\"hostname\":\"a98m.ir\"}", CaptchaVerification.Valid)]
    [InlineData(200, "{\"success\":true,\"hostname\":\"wrong.example\"}", CaptchaVerification.Invalid)]
    [InlineData(200, "{\"success\":false,\"error-codes\":[\"timeout-or-duplicate\"]}", CaptchaVerification.Invalid)]
    [InlineData(400, "{}", CaptchaVerification.Invalid)]
    [InlineData(503, "{}", CaptchaVerification.Unavailable)]
    public async Task ClassifiesGoogleVerificationResponses(int httpStatus, string body, CaptchaVerification expected)
    {
        var services = CreateServices(Path.GetTempPath(), new Dictionary<string, string?>
        {
            ["Recaptcha:Secret"] = "test-fixture",
            ["Recaptcha:ExpectedHostName"] = "a98m.ir"
        });
        services.AddHttpClient(nameof(ICaptchaVerifier))
            .ConfigurePrimaryHttpMessageHandler(() => new StubGoogleHandler((HttpStatusCode)httpStatus, body));
        await using var provider = services.BuildServiceProvider();

        Assert.Equal(expected, await provider.GetRequiredService<ICaptchaVerifier>().VerifyAsync("test-token"));
    }

    [Fact]
    public async Task ExpiresLocalChallengesAndSeparatesBrowserScopes()
    {
        var clock = new CaptchaClock();
        await using var provider = CreateServices(Path.GetTempPath()).AddSingleton<TimeProvider>(clock).BuildServiceProvider();
        var captcha = provider.GetRequiredService<ILocalCaptcha>();
        var challenge = captcha.Create("first");
        Assert.Null(captcha.GetDisplayCode(challenge.Id, "other"));
        Assert.False(captcha.TryVerify(challenge.Id, challenge.DisplayCode, "other"));
        Assert.Equal(challenge.DisplayCode, captcha.GetDisplayCode(challenge.Id, "first"));
        clock.Now = clock.Now.AddMinutes(3);
        Assert.Null(captcha.GetDisplayCode(challenge.Id, "first"));
        Assert.False(captcha.TryVerify(challenge.Id, challenge.DisplayCode, "first"));
    }

    private sealed class CaptchaClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 14, 0, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private static ServiceCollection CreateServices(string root, Dictionary<string, string?>? configuration = null)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddA98MTechnicalServices(new ConfigurationBuilder().AddInMemoryCollection(configuration).Build(), _ => root);
        return services;
    }

    private sealed class StubGoogleHandler(HttpStatusCode status, string body) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal("https://www.recaptcha.net/recaptcha/api/siteverify", request.RequestUri?.AbsoluteUri);
            Assert.Contains("response=test-token", await request.Content!.ReadAsStringAsync(ct));
            return new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        }
    }
}

