namespace SocialHub.Core.Results;

public record UserProfile(
    Guid Id,
    string Username,
    string Email,
    DateTimeOffset CreatedAt
);