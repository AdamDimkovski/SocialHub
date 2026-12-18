namespace SocialHub.Application.Authentication.Common;
public sealed record AuthenticatedUser(Guid Id, string Username, string Email);