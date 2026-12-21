namespace SocialHub.Application.Abstractions.Email;

public interface IEmailSender
{
    Task SendVerificationEmailAsync(string toEmail, string verificationUrl, CancellationToken cancellationToken = default);
}