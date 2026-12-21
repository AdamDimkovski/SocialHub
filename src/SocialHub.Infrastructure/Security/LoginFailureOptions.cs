using System.ComponentModel.DataAnnotations;

namespace SocialHub.Infrastructure.Security;

public class LoginFailureOptions
{
    public const string SectionName = "LoginFailures";

    [Range(1, 1000, ErrorMessage = "TotalLoginThreshold must be between 1 and 1000.")]
    public int TotalLoginThreshold { get; set; } = 10;

    [Range(1, 1000, ErrorMessage = "LowerLoginThreshold must be between 1 and 1000.")]
    public int LowerLoginThreshold { get; set; } = 5;

    [Range(1, 60, ErrorMessage = "SlidingExpirationMinutes must be between 1 and 60.")]
    public int SlidingExpirationMinutes { get; set; } = 15;



}