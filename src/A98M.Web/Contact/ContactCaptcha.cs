using A98M.Application.Technical;
using A98M.Infrastructure.Technical;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace A98M.Web.Contact;

public sealed class ContactCaptcha(IAntiforgery antiforgery, ILocalCaptcha local, ICaptchaVerifier google,
    IOptions<RecaptchaOptions> options, IMemoryCache cache)
{
    public const string CookieName = "__Host-A98M.Antiforgery";
    private static readonly object GoogleOutage = new();

    public ContactChallenge Prepare(HttpContext context, string culture, string? challengeId = null,
        bool useLocal = false, bool issueChallenge = true)
    {
        if (GetDisplayCode(context, culture, challengeId) is not null)
            return new(true, Id: challengeId);
        if (!useLocal && options.Value.UseGoogle && !cache.TryGetValue(GoogleOutage, out _))
            return new(false, SiteKey: options.Value.SiteKey);
        if (!issueChallenge)
            return new(true);

        var cookie = antiforgery.GetAndStoreTokens(context).CookieToken ?? context.Request.Cookies[CookieName];
        return new(true, Id: local.Create(Scope(culture, cookie!)).Id);
    }

    public string? GetDisplayCode(HttpContext context, string culture, string? id)
    {
        return id is { Length: 48 } && context.Request.Cookies[CookieName] is { } cookie
            ? local.GetDisplayCode(id, Scope(culture, cookie))
            : null;
    }

    public async Task<CaptchaVerification> VerifyAsync(HttpContext context, string culture, ContactPost input,
        string? googleToken, CancellationToken ct)
    {
        if (!string.IsNullOrEmpty(input.CaptchaId))
        {
            return input.CaptchaId.Length == 48 && context.Request.Cookies[CookieName] is { } cookie &&
                   local.TryVerify(input.CaptchaId, input.CaptchaAnswer?.Trim() ?? "", Scope(culture, cookie))
                ? CaptchaVerification.Valid
                : CaptchaVerification.Invalid;
        }

        if (!options.Value.UseGoogle || cache.TryGetValue(GoogleOutage, out _))
            return CaptchaVerification.Unavailable;

        var result = await google.VerifyAsync(googleToken ?? "", ct);
        if (result == CaptchaVerification.Unavailable)
            cache.Set(GoogleOutage, true, TimeSpan.FromMinutes(3));
        return result;
    }

    private static string Scope(string culture, string cookie) => culture + ":" + cookie;
}
