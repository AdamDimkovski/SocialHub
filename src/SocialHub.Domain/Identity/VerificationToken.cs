namespace SocialHub.Domain.Identity;

public class VerificationToken

{
    public Guid Id { get; set; }
    public required Guid UserId { get; set; }
    public required string TokenHash { get; set; }
    public required string Purpose { get; set; }
    public required string Email { get; set; }    
    public required DateTimeOffset CreatedAt { get; set; } 
    public required DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? UsedAt { get; set; }
}