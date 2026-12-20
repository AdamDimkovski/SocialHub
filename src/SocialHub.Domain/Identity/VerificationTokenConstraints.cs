namespace SocialHub.Domain.Identity;
public static class VerificationTokenConstraints
{   
    public const int TokenHashLength = 44;
    public const string DatabaseTokenHash = "IX_verification_hash";
    public const string DatabaseUserId = "IX_verification_user_id";
    public const string DatabaseEmail = "IX_verification_email";
    public const int EmailMinLength = 3;
    public const int EmailMaxLength = 100;
}