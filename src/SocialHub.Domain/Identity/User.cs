namespace SocialHub.Domain.Identity;

public class User

{
    public Guid Id { get; set; }
    public required string Username { get; set; }   
    public required string Email { get; set; } 
    public required string PasswordHash { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? EmailVerifiedAt { get; set; }

}