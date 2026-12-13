using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using A98M.Application.Technical;
using Microsoft.Extensions.Options;

namespace A98M.Infrastructure.Technical;

public sealed class RecaptchaOptions
{
    public string? Secret { get; init; }
    public string? ExpectedHostName { get; init; }
}

internal sealed class GoogleCaptchaVerifier(HttpClient client, IOptions<RecaptchaOptions> options) : ICaptchaVerifier
{
    public async Task<CaptchaVerification> VerifyAsync(string responseToken, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        if (string.IsNullOrWhiteSpace(settings.Secret))
            return CaptchaVerification.Unavailable;

        if (string.IsNullOrWhiteSpace(responseToken) || responseToken.Length > 4096)
            return CaptchaVerification.Invalid;

        try
        {
            using var body = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["secret"] = settings.Secret,
                ["response"] = responseToken
            });
            using var response = await client.PostAsync("https://www.google.com/recaptcha/api/siteverify", body,
                cancellationToken);
            if (!response.IsSuccessStatusCode)
                return CaptchaVerification.Unavailable;

            var result = await response.Content.ReadFromJsonAsync<SiteVerification>(cancellationToken);
            if (result?.Success is null || result.ErrorCodes?.Any(code =>
                    code is "missing-input-secret" or "invalid-input-secret") == true)
                return CaptchaVerification.Unavailable;

            return result.Success.Value &&
                   string.Equals(result.HostName, settings.ExpectedHostName, StringComparison.OrdinalIgnoreCase)
                ? CaptchaVerification.Valid
                : CaptchaVerification.Invalid;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return CaptchaVerification.Unavailable;
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException or IOException)
        {
            return CaptchaVerification.Unavailable;
        }
    }

    private sealed record SiteVerification(
        [property: JsonPropertyName("success")] bool? Success,
        [property: JsonPropertyName("hostname")] string? HostName,
        [property: JsonPropertyName("error-codes")] string[]? ErrorCodes);
}

internal sealed class LocalCaptcha(TimeProvider timeProvider) : ILocalCaptcha
{
    private const string Alphabet = "23456789ABCDEFGHJKLMNPQRSTUVWXYZ";
    private const int Capacity = 4096;
    private readonly object _gate = new();
    private readonly Dictionary<string, (string Answer, DateTimeOffset Expires)> _challenges = [];

    public LocalCaptchaChallenge Create()
    {
        var code = RandomNumberGenerator.GetString(Alphabet, 6);
        var challenge = new LocalCaptchaChallenge(Convert.ToHexString(RandomNumberGenerator.GetBytes(24)), code);
        lock (_gate)
        {
            var now = timeProvider.GetUtcNow();
            if (_challenges.Count >= Capacity)
            {
                foreach (var expired in _challenges.Where(item => item.Value.Expires <= now).Select(item => item.Key).ToArray())
                    _challenges.Remove(expired);

                if (_challenges.Count >= Capacity)
                    _challenges.Remove(_challenges.MinBy(item => item.Value.Expires).Key);
            }

            _challenges.Add(challenge.Id, (code, now.AddMinutes(3)));
        }

        return challenge;
    }

    public bool TryVerify(string challengeId, string answer)
    {
        lock (_gate)
        {
            if (!_challenges.Remove(challengeId, out var challenge) || challenge.Expires <= timeProvider.GetUtcNow())
                return false;

            return answer.Length == 6 && CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(challenge.Answer), Encoding.UTF8.GetBytes(answer.ToUpperInvariant()));
        }
    }
}

