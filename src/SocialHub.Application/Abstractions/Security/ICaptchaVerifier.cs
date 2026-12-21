namespace SocialHub.Application.Abstractions.Security;

public enum CaptchaVerificationOutcome
{
    Success,
    Invalid,
    ProviderUnavailable
}

public interface ICaptchaVerifier
{
    Task<CaptchaVerificationOutcome> VerifyAsync(
        string? token,
        string? clientIp,
        CancellationToken cancellationToken = default);
}