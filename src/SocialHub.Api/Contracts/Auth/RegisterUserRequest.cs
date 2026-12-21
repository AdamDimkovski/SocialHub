namespace SocialHub.Api.Contracts.Auth;

public sealed record RegisterUserRequest(
    string Username,
    string Email,
    string Password,
    string CaptchaToken
); 