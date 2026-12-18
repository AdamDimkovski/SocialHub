using Microsoft.Extensions.Options;
using SocialHub.Application.Abstractions.Persistence;
using SocialHub.Application.Authentication.Common;

namespace SocialHub.Application.Authentication.Refresh;

public sealed class IssueRefreshTokenHandler
{
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly RefreshTokenOptions _options;
    private readonly TimeProvider _timeProvider;

    public IssueRefreshTokenHandler(
        IRefreshTokenRepository refreshTokenRepository,
        IOptions<RefreshTokenOptions> options,
        TimeProvider timeProvider)
    {
        _refreshTokenRepository = refreshTokenRepository;
        _options = options.Value;
        _timeProvider = timeProvider;
    }

    public async Task<IssuedRefreshToken> HandleAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var now = _timeProvider.GetUtcNow();
        var (rawToken, entity) = RefreshTokenFactory.Create(userId, now, now, _options);

        await _refreshTokenRepository.AddAsync(entity, cancellationToken);

        return new IssuedRefreshToken(rawToken, entity.ExpiresAt);
    }
}
