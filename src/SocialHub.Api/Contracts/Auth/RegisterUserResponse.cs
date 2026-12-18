namespace SocialHub.Api.Contracts.Auth;

public record RegisterUserResponse(
    Guid Id,
    string Username,
    string Email,
    DateTimeOffset CreatedAt
);