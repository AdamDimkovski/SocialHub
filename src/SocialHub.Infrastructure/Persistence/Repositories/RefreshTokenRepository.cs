using Microsoft.EntityFrameworkCore;
using SocialHub.Application.Abstractions.Persistence;
using SocialHub.Domain.Identity;
using SocialHub.Infrastructure.Persistence;

namespace SocialHub.Infrastructure.Persistence.Repositories;

public sealed class RefreshTokenRepository : IRefreshTokenRepository
{
    private readonly AppDbContext _db;

    public RefreshTokenRepository(AppDbContext db) => _db = db;

    public async Task AddAsync(RefreshToken refreshToken, CancellationToken cancellationToken = default)
    {
        _db.RefreshTokens.Add(refreshToken);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public Task<RefreshToken?> FindByHashAsync(string tokenHash, CancellationToken cancellationToken = default)
        => _db.RefreshTokens
            .AsNoTracking()
            .FirstOrDefaultAsync(entry => entry.TokenHash == tokenHash, cancellationToken);

    public Task RevokeByHashAsync(string tokenHash, DateTimeOffset revokedAt, CancellationToken cancellationToken = default)
        => _db.RefreshTokens
            .Where(entry => entry.TokenHash == tokenHash && entry.RevokedAt == null)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(entry => entry.RevokedAt, revokedAt), cancellationToken);

    public Task RevokeAllForUserAsync(Guid userId, DateTimeOffset revokedAt, CancellationToken cancellationToken = default)
        => _db.RefreshTokens
            .Where(entry => entry.RevokedAt == null && entry.UserId == userId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(entry => entry.RevokedAt, revokedAt), cancellationToken);

    public async Task<bool> TryRotateAtomicallyAsync(
        Guid oldTokenId,
        RefreshToken newToken,
        DateTimeOffset revokedAt,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        _db.RefreshTokens.Add(newToken);
        await _db.SaveChangesAsync(cancellationToken);

        var rowsChanged = await _db.RefreshTokens
            .Where(entry => entry.Id == oldTokenId && entry.RevokedAt == null)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(entry => entry.RevokedAt, revokedAt)
                .SetProperty(entry => entry.ReplacedById, newToken.Id), cancellationToken);

        if (rowsChanged != 1)
        {
            await transaction.RollbackAsync(cancellationToken);
            _db.ChangeTracker.Clear();
            return false;
        }

        await transaction.CommitAsync(cancellationToken);
        return true;
    }
}
