using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SocialHub.Application.Abstractions.Persistence;
using SocialHub.Application.Authentication.Common;

namespace SocialHub.Application.Authentication.Refresh;

public sealed class RotateRefreshTokenHandler
{
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IUserRepository _userRepository;
    private readonly RefreshTokenOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<RotateRefreshTokenHandler> _logger;

    public RotateRefreshTokenHandler(
        IRefreshTokenRepository refreshTokenRepository,
        IUserRepository userRepository,
        IOptions<RefreshTokenOptions> options,
        TimeProvider timeProvider,
        ILogger<RotateRefreshTokenHandler> logger)
    {
        _refreshTokenRepository = refreshTokenRepository;
        _userRepository = userRepository;
        _options = options.Value;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<RotationResult> HandleAsync(string rawToken, CancellationToken cancellationToken = default)
    {
        var now = _timeProvider.GetUtcNow();
        var hashedToken = RefreshTokenFactory.HashToken(rawToken);

        var row = await _refreshTokenRepository.FindByHashAsync(hashedToken, cancellationToken);

        if (row is null)
            return RotationResult.Unknown();

        if (row.RevokedAt is not null)
        {
            await _refreshTokenRepository.RevokeAllForUserAsync(row.UserId, now, cancellationToken);
            _logger.LogWarning("Refresh token reuse detected for user {UserId}", row.UserId);
            return RotationResult.ReuseDetected();
        }

        if (row.ExpiresAt <= now || row.SessionStartedAt.AddDays(_options.AbsoluteSessionDays) <= now)
            return RotationResult.Expired();

        var (newRawToken, newToken) = RefreshTokenFactory.Create(row.UserId, row.SessionStartedAt, now, _options);

        bool rotated = await _refreshTokenRepository.TryRotateAtomicallyAsync(
            row.Id, newToken, now, cancellationToken);

        if (!rotated)
        {
            await _refreshTokenRepository.RevokeAllForUserAsync(row.UserId, now, cancellationToken);
            _logger.LogWarning("Refresh token reuse detected for user {UserId}", row.UserId);
            return RotationResult.ReuseDetected();
        }

        var user = await _userRepository.FindAuthenticatedUserByIdAsync(row.UserId, cancellationToken);
        if (user is null)
            return RotationResult.Unknown();

        return RotationResult.Rotated(new IssuedRefreshToken(newRawToken, newToken.ExpiresAt), user);
    }
}
