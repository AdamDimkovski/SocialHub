namespace SocialHub.Application.Authentication.Common;

public sealed record AccessToken(
    string Value,
    DateTimeOffset ExpiresAt
);