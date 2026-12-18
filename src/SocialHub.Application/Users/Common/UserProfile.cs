namespace SocialHub.Application.Users.Common;

public record UserProfile(
    Guid Id,
    string Username,
    string Email,
    DateTimeOffset CreatedAt
);