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
    LocalCaptchaChallenge Create();
    bool TryVerify(string challengeId, string answer);
}

// DisplayCode is for server-side rendering of the challenge. Never send it as a form value.
public sealed record LocalCaptchaChallenge(string Id, string DisplayCode);

