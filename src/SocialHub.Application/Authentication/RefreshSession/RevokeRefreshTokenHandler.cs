using SocialHub.Application.Abstractions.Persistence;

namespace SocialHub.Application.Authentication.Refresh;

public sealed class RevokeRefreshTokenHandler
{
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly TimeProvider _timeProvider;

    public RevokeRefreshTokenHandler(
        IRefreshTokenRepository refreshTokenRepository,
        TimeProvider timeProvider)
    {
        _refreshTokenRepository = refreshTokenRepository;
        _timeProvider = timeProvider;
    }

    public Task HandleAsync(string rawToken, CancellationToken cancellationToken = default)
    {
        var hashedToken = RefreshTokenFactory.HashToken(rawToken);
        return _refreshTokenRepository.RevokeByHashAsync(hashedToken, _timeProvider.GetUtcNow(), cancellationToken);
    }
}
