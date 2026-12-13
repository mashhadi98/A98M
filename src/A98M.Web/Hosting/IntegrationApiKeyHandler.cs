using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace A98M.Web.Hosting;

internal sealed class IntegrationApiKeyOptions : AuthenticationSchemeOptions
{
    public const string Scheme = "N8nApiKey";
    public string? ApiKey { get; set; }
}

internal sealed class IntegrationApiKeyHandler(
    IOptionsMonitor<IntegrationApiKeyOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder) : AuthenticationHandler<IntegrationApiKeyOptions>(options, logger, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("X-Api-Key", out var keys))
            return Task.FromResult(AuthenticateResult.NoResult());

        var supplied = keys.Count == 1 ? keys[0] : null;
        var configured = Options.ApiKey;
        if (string.IsNullOrWhiteSpace(configured) || configured.Length < 32 || configured.Length > 256 ||
            string.IsNullOrEmpty(supplied) || supplied.Length > 256 ||
            !CryptographicOperations.FixedTimeEquals(Hash(configured), Hash(supplied)))
            return Task.FromResult(AuthenticateResult.Fail("Invalid integration credentials."));

        var identity = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "n8n")], Scheme.Name);
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name)));
    }

    private static byte[] Hash(string value) => SHA256.HashData(Encoding.UTF8.GetBytes(value));
}

