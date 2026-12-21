using System.ComponentModel.DataAnnotations;

namespace SocialHub.Application.Authentication.Verification;

public class EmailVerificationOptions
{
    public const string SectionName = "EmailVerification";

    [Range(1, 100, ErrorMessage = "TokenLifetimeHours must be between 1 and 100.")]
    public int TokenLifetimeHours  { get; set; } = 24;

    [Range(1, 1000, ErrorMessage = "ResendCooldownSeconds must be between 1 and 1000.")]
    public int ResendCooldownSeconds  { get; set; } = 60;

    [Required, Url]
    public string FrontendBaseUrl  { get; set; } = string.Empty;
}