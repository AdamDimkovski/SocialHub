namespace SocialHub.Application.Authentication.Register;

public sealed record RegisterUserCommand(
    string Username,
    string Email,
    string Password);
