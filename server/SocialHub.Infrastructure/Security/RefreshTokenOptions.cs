using System.ComponentModel.DataAnnotations;

namespace SocialHub.Infrastructure.Security;

public class RefreshTokenOptions : IValidatableObject
{
    public const string SectionName = "RefreshToken";

    [Range(1, 90, ErrorMessage = "LifetimeDays must be between 1 and 90.")]
    public int LifetimeDays { get; set; } = 7;

    [Range(1, 90, ErrorMessage = "AbsoluteSessionDays must be between 1 and 90.")]
    public int AbsoluteSessionDays { get; set; } = 30;

    [Range(0, 30, ErrorMessage = "ReuseGraceSeconds must be between 0 and 30.")]
    public int ReuseGraceSeconds { get; set; } = 0;

    [Required]
    public string CookieName { get; set; } = "refresh_token";

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (AbsoluteSessionDays < LifetimeDays)
        {
            yield return new ValidationResult(
                $"AbsoluteSessionDays ({AbsoluteSessionDays}) must be greater than or equal to RefreshTokenDays ({LifetimeDays}).",
                new[] { nameof(AbsoluteSessionDays) });
        }
    }
}
