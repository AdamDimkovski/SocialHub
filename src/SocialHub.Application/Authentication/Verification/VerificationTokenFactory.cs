using System.Security.Cryptography;
using System.Text;
using SocialHub.Domain.Identity;

namespace SocialHub.Application.Authentication.Verification;

internal static class VerificationTokenFactory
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

    public static (string RawToken, VerificationToken Entity) Create(
        Guid userId, 
        string normalizedEmail, 
        string purpose, 
        DateTimeOffset now, 
        EmailVerificationOptions options)

    {
        string rawToken = GenerateRawToken();
        string hashedToken = HashToken(rawToken);

        var entity = new VerificationToken 
        {
            UserId = userId,
            TokenHash = hashedToken,
            Email = normalizedEmail,
            ExpiresAt = now.AddHours(options.TokenLifetimeHours),
            CreatedAt = now,
            Purpose = purpose
        };

        return (rawToken, entity);
    }
}
