namespace SocialHub.Domain.Identity;
public static class RefreshTokenConstraints
{   
    public const int TokenHashLength = 44;
    public const string DatabaseTokenHash = "IX_token_hash";
    public const string DatabaseUserId = "IX_refresh_user_id";
    
}