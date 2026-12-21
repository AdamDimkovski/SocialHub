using FluentValidation;
using SocialHub.Api.Contracts.Auth;
using SocialHub.Domain.Identity;

namespace SocialHub.Api.Validators;

public class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Identifier)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Username or email is required.")
            .MaximumLength(UserConstraints.EmailMaxLength).WithMessage($"Username cannot exceed 100 characters.");

        RuleFor(x => x.Password)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Password is required.")
            .MaximumLength(UserConstraints.PasswordMaxLength).WithMessage("Password cannot exceed 50 characters.");

        RuleFor(x => x.CaptchaToken)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("CAPTCHA token is required.")
            .MaximumLength(4096).WithMessage("CAPTCHA token is invalid.");
    }
}