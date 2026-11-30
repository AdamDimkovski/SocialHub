namespace SocialHub.Api.DTOs.Auth;

public record LoginResponse(
    Guid Id,
    string Username,
    string AccessToken,
    DateTimeOffset ExpiresAt 
);