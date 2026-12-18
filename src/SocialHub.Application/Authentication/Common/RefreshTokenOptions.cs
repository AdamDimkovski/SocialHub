using System.ComponentModel.DataAnnotations;

namespace SocialHub.Application.Authentication.Common;

public class RefreshTokenOptions : IValidatableObject
{
    public const string SectionName = "RefreshToken";

    [Range(1, 90, ErrorMessage = "LifetimeDays must be between 1 and 90.")]
    public int LifetimeDays { get; set; } = 7;

    [Range(1, 90, ErrorMessage = "AbsoluteSessionDays must be between 1 and 90.")]
    public int AbsoluteSessionDays { get; set; } = 30;

    [Required]
    public string CookieName { get; set; } = "refresh_token";

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (AbsoluteSessionDays < LifetimeDays)
        {
            yield return new ValidationResult(
                $"AbsoluteSessionDays ({AbsoluteSessionDays}) must be greater than or equal to LifetimeDays ({LifetimeDays}).",
                new[] { nameof(AbsoluteSessionDays) });
        }   
    }
}
