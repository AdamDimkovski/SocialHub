namespace SocialHub.Application.Authentication.Login;

public sealed record LoginCommand(
    string Identifier,
    string Password);