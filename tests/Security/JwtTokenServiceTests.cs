using Xunit;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.IdentityModel.JsonWebTokens;
using SocialHub.Infrastructure.Security;
using SocialHub.Application.Authentication.Common;
using SocialHub.Tests.Support;

namespace SocialHub.Tests.Security;

public class JwtTokenServiceTests
{
    private static JwtTokenService CreateService(string signingKey = JWTTestConstants.TestKeyJwtService,
     string issuer = JWTTestConstants.TestIssuer, string audience = JWTTestConstants.TestAudience,
     int accessTokenMinutes = JWTTestConstants.TestAccessTokenMinute)
    {
        var options = Options.Create(new JwtOptions
        {
            SigningKey = signingKey,
            Issuer = issuer,
            Audience = audience,
            AccessTokenMinutes = accessTokenMinutes
        });

        return new JwtTokenService(options, TimeProvider.System);
    }

    private static AuthenticatedUser CreateUser()
    {
        return new AuthenticatedUser(Guid.NewGuid(), "john_pork", "john@mail.com");
    }

    private static SymmetricSecurityKey CreateSecurityKey(string key)
    {
        return new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
    }

    private static TokenValidationParameters CreateValidationParameters(string key)
    {
        return new TokenValidationParameters
        {
            ValidIssuer = JWTTestConstants.TestIssuer,
            ValidAudience = JWTTestConstants.TestAudience,
            IssuerSigningKey = CreateSecurityKey(key),
            ClockSkew = TimeSpan.Zero
        };
    }

    [Fact]
    public void Token_ReturnsThreeParts()
    {
        // Arrange
        var service = CreateService();
        var user = CreateUser();

        // Act
        var token = service.CreateAccessToken(user);

        //Assert
        Assert.Equal(3, token.Value.Split('.').Length);
    }

    [Fact]
    public void Claims_AreCorrect()
    {
        // Arrange
        var service = CreateService();
        var user = CreateUser();

        // Act
        var token = service.CreateAccessToken(user);
        var jwt = new JsonWebTokenHandler().ReadJsonWebToken(token.Value);

        //Assert
        Assert.Equal(user.Id.ToString(), jwt.GetClaim(JwtRegisteredClaimNames.Sub).Value);
        Assert.Equal(user.Username, jwt.GetClaim(JwtRegisteredClaimNames.UniqueName).Value);
        Assert.Equal(JWTTestConstants.TestIssuer, jwt.Issuer);
        Assert.Contains(JWTTestConstants.TestAudience, jwt.Audiences);
    }
    [Fact]
    public void Unique_Jti()
    {
        // Arrange
        var service = CreateService();
        var user = CreateUser();

        // Act
        var token1 = service.CreateAccessToken(user);
        var token2 = service.CreateAccessToken(user);
        var jwt1 = new JsonWebTokenHandler().ReadJsonWebToken(token1.Value);
        var jwt2 = new JsonWebTokenHandler().ReadJsonWebToken(token2.Value);

        //Assert
        Assert.NotEqual(jwt1.Id, jwt2.Id);
    }
    [Fact]
    public async Task Validates_WithRightKey()
    {
        // Arrange
        var service = CreateService();
        var user = CreateUser();

        var token = service.CreateAccessToken(user);
        var parameters = CreateValidationParameters(JWTTestConstants.TestKeyJwtService);

        //Assert
        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token.Value, parameters);
        Assert.True(result.IsValid, result.Exception?.Message);
    }

    [Fact]
    public async Task Rejects_DifferentKey()
    {
        // Arrange
        var service = CreateService();
        var user = CreateUser();

        var token = service.CreateAccessToken(user);
        var parameters = CreateValidationParameters(JWTTestConstants.OtherTestKeyJwtService);

        //Assert
        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token.Value, parameters);
        Assert.False(result.IsValid, result.Exception?.Message);
    }

    [Fact]
    public async Task Rejects_WrongIssuer()
    {
        // Arrange
        var service = CreateService();
        var user = CreateUser();

        var token = service.CreateAccessToken(user);
        var parameters = CreateValidationParameters(JWTTestConstants.TestKeyJwtService);
        parameters.ValidIssuer = "wrong-issuer";

        //Assert
        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token.Value, parameters);
        Assert.False(result.IsValid, result.Exception?.Message);
    }

    [Fact]
    public async Task Rejects_WrongAudience()
    {
        // Arrange
        var service = CreateService();
        var user = CreateUser();

        var token = service.CreateAccessToken(user);
        var parameters = CreateValidationParameters(JWTTestConstants.TestKeyJwtService);
        parameters.ValidAudience = "wrong-audience";

        //Assert
        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token.Value, parameters);
        Assert.False(result.IsValid, result.Exception?.Message);
    }

    [Fact]
    public async Task Handles_TamperedPayloadFails()
    {
        // Arrange
        var service = CreateService();
        var user = CreateUser();
        var token = service.CreateAccessToken(user);
        var parameters = CreateValidationParameters(JWTTestConstants.TestKeyJwtService);

        // Tamper with one character in the middle of the payload (header.payload.signature)
        var parts = token.Value.Split('.');
        var payload = parts[1];
        var mid = payload.Length / 2;
        var replacement = payload[mid] == 'A' ? 'B' : 'A';
        var tamperedPayload = payload[..mid] + replacement + payload[(mid + 1)..];
        var tamperedToken = $"{parts[0]}.{tamperedPayload}.{parts[2]}";

        // Sanity checks: the tampering really changed something and the token is still well formed
        Assert.NotEqual(payload, tamperedPayload);
        Assert.Equal(3, tamperedToken.Split('.').Length);

        // Act
        var result = await new JsonWebTokenHandler().ValidateTokenAsync(tamperedToken, parameters);

        // Assert
        Assert.False(result.IsValid, "Token should have been rejected.");
    }






}