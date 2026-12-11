using System.ComponentModel.DataAnnotations;

namespace SocialHub.Api.RateLimiting;

public class RateLimitOptions
{
    public const string SectionName = "RateLimit";

    // Login/Register Policy.
    [Range(1, 100)] public int AuthConcurrency { get; set; } = 2;
    
    [Range(1, 1000)] public int AuthPerMinute { get; set; } = 10;
    
    // Refresh Policy.
    [Range(1, 1000)] public int RefreshPerMinute { get; set; } = 20;

    // General Policy
    [Range(1, 10000)] public int GeneralPerMinute { get; set; } = 120;
}