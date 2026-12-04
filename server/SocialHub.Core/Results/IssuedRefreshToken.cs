namespace SocialHub.Core.Results;
public sealed record IssuedRefreshToken(string RawToken, DateTimeOffset ExpiresAt);