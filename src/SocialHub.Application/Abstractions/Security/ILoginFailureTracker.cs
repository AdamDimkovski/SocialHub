namespace SocialHub.Application.Abstractions.Security;
public interface ILoginFailureTracker
{
    bool IsCaptchaRequired (string clientIp, string normalisedIdentifier);
    void IncrementLoginAttempts (string clientIp, string normalisedIdentifier);
    void ResetLoginAttempts (string clientIp, string normalisedIdentifier);
}