namespace SocialHub.Domain.Identity;

public class RefreshToken

{
    public Guid Id { get; set; }
    public required Guid UserId { get; set; }
    public required string TokenHash { get; set; }   
    public DateTimeOffset CreatedAt { get; set; } 
    public required DateTimeOffset SessionStartedAt { get; set; }
    public required DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
    public Guid? ReplacedById { get; set; }

}