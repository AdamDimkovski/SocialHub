namespace SocialHub.Application.Authentication.Common;
public sealed record RegisteredUser(Guid Id, string Username, string Email, DateTimeOffset CreatedAt);