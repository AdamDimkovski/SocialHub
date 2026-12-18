namespace SocialHub.Api.RateLimiting;

public static class RateLimitPolicies
{
    public const string Refresh = "refresh";
    public const string General = "general";
    public const string AuthConcurrency = "auth-concurrency";   
    public const string AnonymousFallbackKey = "anonymousFallbackKey";
}