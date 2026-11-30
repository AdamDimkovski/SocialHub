namespace SocialHub.Api.DTOs.Users;

public sealed record UserResponse(
    Guid Id,
    string Username,
    string Email,
    DateTimeOffset CreatedAt
); 