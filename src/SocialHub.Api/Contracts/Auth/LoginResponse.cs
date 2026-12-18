namespace SocialHub.Api.Contracts.Auth;

public record LoginResponse(
    Guid Id,
    string Username,
    string AccessToken,
    DateTimeOffset ExpiresAt 
);