using SocialHub.Core.Abstractions;
using SocialHub.Core.Results;
using SocialHub.Infrastructure.Security;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.IdentityModel.JsonWebTokens;
using System.Text;
using System.Security.Claims;

namespace SocialHub.Infrastructure.Services;

public sealed class JwtTokenService : ITokenService
{
    private readonly string _signingKey;
    private readonly SymmetricSecurityKey _securityKey;
    private readonly SigningCredentials _credentials;
    private readonly JwtOptions _options;
    private readonly JsonWebTokenHandler _handler = new();

    public JwtTokenService(IOptions<JwtOptions> options)
    {
        _signingKey = options.Value.SigningKey;
        _options = options.Value;
        _securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_signingKey));
        _credentials = new SigningCredentials(_securityKey, SecurityAlgorithms.HmacSha256);
    }

    // Takes an AuthenticatedUser and returns a JWT token by using SecurityTokenDescriptor/JsonWebTokenHandler
    public AccessToken CreateAccessToken(AuthenticatedUser user)
    {
        var now = DateTimeOffset.UtcNow;
        var expires = now.AddMinutes(_options.AccessTokenMinutes);

        // SecurityTokenDescriptor
        var descriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new Claim(JwtRegisteredClaimNames.UniqueName, user.Username)
            }),
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            IssuedAt = now.UtcDateTime,
            Expires = expires.UtcDateTime,
            SigningCredentials = _credentials
        };

        // JsonWebTokenHandler
        var token = _handler.CreateToken(descriptor);

        return new AccessToken(token, expires);
    }

}