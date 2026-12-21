using System.ComponentModel.DataAnnotations;

namespace SocialHub.Infrastructure.Security;

public class CaptchaOptions
{
    public const string SectionName = "Captcha";

    [Required]
    public string ExpectedHostname { get; set; } = string.Empty;

    [Required, Url]
    public string VerifyUrl { get; set; } = string.Empty;

    [Required]
    public string SecretKey { get; set; } = string.Empty;

    [Range(1, 30, ErrorMessage = "TimeoutSeconds must be between 1 and 30.")]
    public int TimeoutSeconds { get; set; } = 5;

    [Range(1, 300, ErrorMessage = "RetryAfterSeconds must be between 1 and 300.")]
    public int RetryAfterSeconds { get; set; } = 30;

}