namespace SocialHub.Api.RateLimiting;

public static class RateLimitPolicies
{
    public const string LoginRegister = "auth-strict";
    public const string Refresh = "refresh";
    public const string General = "general";
}