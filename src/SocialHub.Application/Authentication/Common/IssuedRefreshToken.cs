namespace SocialHub.Application.Authentication.Common;
public sealed record IssuedRefreshToken(string RawToken, DateTimeOffset ExpiresAt);