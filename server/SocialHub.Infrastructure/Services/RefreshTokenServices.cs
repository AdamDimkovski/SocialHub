using SocialHub.Core.Abstractions;
using SocialHub.Core.Results;
using SocialHub.Infrastructure.Security;
using Microsoft.Extensions.Options;
using System.Text;
using Microsoft.Extensions.Logging;
using System.Security.Cryptography;
using SocialHub.Infrastructure.Data;
using SocialHub.Core.Entities;
using Microsoft.EntityFrameworkCore;


namespace SocialHub.Infrastructure.Services;

public sealed class RefreshTokenService : IRefreshTokenService
{
    private readonly RefreshTokenOptions _options;
    private readonly AppDbContext _db;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<RefreshTokenService> _logger;
    public RefreshTokenService(IOptions<RefreshTokenOptions> options, AppDbContext dbContext, TimeProvider timeProvider, ILogger<RefreshTokenService> logger)
    {
        _options = options.Value;
        _db = dbContext;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    private static string HashToken(string rawToken)
    {
        byte[] inputBytes = Encoding.UTF8.GetBytes(rawToken);
        return Convert.ToBase64String(SHA256.HashData(inputBytes));
    }

    private static string GenerateToken()
    {
        return Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');

    }

    private (string RawToken, RefreshToken Entity) CreateRefreshToken(Guid userId, DateTimeOffset sessionStartedAt)
    {
        var now = _timeProvider.GetUtcNow();
        string rawToken = GenerateToken();
        string hashedToken = HashToken(rawToken);

        var lifetimeEnd = now.AddDays(_options.LifetimeDays);
        var sessionEnd = sessionStartedAt.AddDays(_options.AbsoluteSessionDays);


        var refreshToken = new RefreshToken
        {
            UserId = userId,
            TokenHash = hashedToken,
            SessionStartedAt = sessionStartedAt,
            ExpiresAt = lifetimeEnd < sessionEnd ? lifetimeEnd : sessionEnd
        };

        _db.RefreshTokens.Add(refreshToken);

        return (rawToken, refreshToken);
    }

    public async Task<IssuedRefreshToken> IssueAsync(Guid userId)
    {
        var (rawToken, refreshToken) = CreateRefreshToken(userId, _timeProvider.GetUtcNow());

        await _db.SaveChangesAsync();

        return new IssuedRefreshToken(rawToken, refreshToken.ExpiresAt);
    }

    public async Task RevokeAsync(string rawToken)
    {
        var hashedToken = HashToken(rawToken);
        var now = _timeProvider.GetUtcNow();

        await _db.RefreshTokens
            .Where(entry => entry.TokenHash == hashedToken && entry.RevokedAt == null)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(entry => entry.RevokedAt, now));
    }

    public async Task RevokeAllForUserAsync(Guid userId)
    {
        var now = _timeProvider.GetUtcNow();

        await _db.RefreshTokens
            .Where(entry => entry.RevokedAt == null && entry.UserId == userId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(entry => entry.RevokedAt, now));
    }


    public async Task<RotationResult> RotateAsync(string rawToken)
    {

        var now = _timeProvider.GetUtcNow();
        var hashedToken = HashToken(rawToken);

        var row = await _db.RefreshTokens
            .AsNoTracking()
            .FirstOrDefaultAsync(entry => entry.TokenHash == hashedToken);



        if (row is null)
        {
            return RotationResult.Unknown();
        }

        if (row.RevokedAt is not null)
        {
            await RevokeAllForUserAsync(row.UserId);
            _logger.LogWarning("Refresh token reuse detected for user {UserId}", row.UserId);


            return RotationResult.ReuseDetected();
        }

        if (row.ExpiresAt <= now)
        {
            return RotationResult.Expired();
        }

        if (row.SessionStartedAt.AddDays(_options.AbsoluteSessionDays) <= now)
        {
            return RotationResult.Expired();
        }

        await using var transaction = await _db.Database.BeginTransactionAsync();

        var (newRawToken, newToken) = CreateRefreshToken(row.UserId, row.SessionStartedAt);
        await _db.SaveChangesAsync();

        var rowsChanged = await _db.RefreshTokens
            .Where(entry => entry.Id == row.Id && entry.RevokedAt == null)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(entry => entry.RevokedAt, now)
                .SetProperty(entry => entry.ReplacedById, newToken.Id));

        if (rowsChanged != 1)
        {
            await transaction.RollbackAsync();
            _db.ChangeTracker.Clear();

            await RevokeAllForUserAsync(row.UserId);
            _logger.LogWarning("Refresh token reuse detected for user {UserId}", row.UserId);

            return RotationResult.ReuseDetected();
        }

        await transaction.CommitAsync();

        var user = await _db.Users
            .AsNoTracking()
            .Where(entry => entry.Id == row.UserId)
            .Select(entry => new AuthenticatedUser(entry.Id, entry.Username, entry.Email))
            .FirstOrDefaultAsync();

        if (user is null)
        {
            return RotationResult.Unknown();
        }

        return RotationResult.Rotated(new IssuedRefreshToken(newRawToken, newToken.ExpiresAt), user);
    }
}