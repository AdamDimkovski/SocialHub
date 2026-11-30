using System.ComponentModel.DataAnnotations;

namespace SocialHub.Infrastructure.Security;

public class JwtOptions
{
    public const string SectionName = "Jwt:SigningKey";

    [Required(ErrorMessage = "The signing key is required.")]
    [MinLength(43, ErrorMessage = "The key must be at least 43 characters long.")]
    public string SigningKey { get; set; } = string.Empty;

    [Required(ErrorMessage = "The Issuer is required.")]
    public string Issuer { get; set; } = string.Empty;

    [Required(ErrorMessage = "The Audience is required.")]
    public string Audience { get; set; } = string.Empty;

    [Range(1, 60, ErrorMessage = "AccessTokenMinutes must be between 1 and 60.")]
    public int AccessTokenMinutes { get; set; } = 15;

}