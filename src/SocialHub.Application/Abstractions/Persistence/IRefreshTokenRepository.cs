using SocialHub.Domain.Identity;

namespace SocialHub.Application.Abstractions.Persistence;

public interface IRefreshTokenRepository
{
    Task AddAsync(RefreshToken refreshToken, CancellationToken cancellationToken = default);
    Task<RefreshToken?> FindByHashAsync(string tokenHash, CancellationToken cancellationToken = default);
    Task RevokeByHashAsync(string tokenHash, DateTimeOffset revokedAt, CancellationToken cancellationToken = default);
    Task RevokeAllForUserAsync(Guid userId, DateTimeOffset revokedAt, CancellationToken cancellationToken = default);
    Task<bool> TryRotateAtomicallyAsync(
        Guid oldTokenId,
        RefreshToken newToken,
        DateTimeOffset revokedAt,
        CancellationToken cancellationToken = default);
}
