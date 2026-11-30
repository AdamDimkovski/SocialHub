namespace SocialHub.Core.Results;

public sealed record AccessToken(
    string Value,
    DateTimeOffset ExpiresAt
);