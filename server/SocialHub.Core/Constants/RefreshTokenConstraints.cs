namespace SocialHub.Core.Constants;

public static class RefreshTokenConstraints
{   
    public const int TokenHashLength = 44;
    public const string DatabaseTokenHash = "IX_token_hash";
    public const string DatabaseUserId = "IX_user_id";
}