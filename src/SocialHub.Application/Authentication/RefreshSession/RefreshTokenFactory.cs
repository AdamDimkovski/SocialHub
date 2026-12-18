using System.Security.Cryptography;
using System.Text;
using SocialHub.Application.Authentication.Common;
using SocialHub.Domain.Identity;

namespace SocialHub.Application.Authentication.Refresh;

internal static class RefreshTokenFactory
{
    public static string HashToken(string rawToken)
    {
        byte[] inputBytes = Encoding.UTF8.GetBytes(rawToken);
        return Convert.ToBase64String(SHA256.HashData(inputBytes));
    }

    public static string GenerateRawToken()
    {
        return Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');
    }

    public static (string RawToken, RefreshToken Entity) Create(
        Guid userId,
        DateTimeOffset sessionStartedAt,
        DateTimeOffset now,
        RefreshTokenOptions options)
    {
        string rawToken = GenerateRawToken();
        string hashedToken = HashToken(rawToken);

        var lifetimeEnd = now.AddDays(options.LifetimeDays);
        var sessionEnd = sessionStartedAt.AddDays(options.AbsoluteSessionDays);

        var entity = new RefreshToken
        {
            UserId = userId,
            TokenHash = hashedToken,
            SessionStartedAt = sessionStartedAt,
            ExpiresAt = lifetimeEnd < sessionEnd ? lifetimeEnd : sessionEnd
        };

        return (rawToken, entity);
    }
}
