namespace A98M.Application.Technical;

public enum CaptchaVerification
{
    Valid,
    Invalid,
    Unavailable
}

public interface ICaptchaVerifier
{
    Task<CaptchaVerification> VerifyAsync(string responseToken, CancellationToken cancellationToken = default);
}

public interface ILocalCaptcha
{
    LocalCaptchaChallenge Create(string scope = "");
    string? GetDisplayCode(string challengeId, string scope);
    bool TryVerify(string challengeId, string answer, string scope = "");
}

public interface ICaptchaMedia
{
    byte[] Image(string code);
    byte[] Audio(string code);
}

// DisplayCode stays on the server and is rendered as image or audio for the browser.
public sealed record LocalCaptchaChallenge(string Id, string DisplayCode);

