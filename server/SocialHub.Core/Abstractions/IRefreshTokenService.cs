using SocialHub.Core.Results;

namespace SocialHub.Core.Abstractions;

public interface IRefreshTokenService
{
    Task<IssuedRefreshToken> IssueAsync(Guid userId); // Inserts new refresh token.
    Task<RotationResult> RotateAsync(string rawToken); // Revokes row, and inserts new one.
    Task RevokeAsync(string rawToken); // Updates one row.
    Task RevokeAllForUserAsync(Guid userId); // Revokes all active refresh token for a user.
}