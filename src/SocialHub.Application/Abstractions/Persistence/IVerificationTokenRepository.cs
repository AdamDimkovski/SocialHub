using SocialHub.Domain.Identity;

namespace SocialHub.Application.Abstractions.Persistence;

public interface IVerificationTokenRepository
{
    Task AddAsync(VerificationToken token, CancellationToken cancellationToken = default);
    Task InvalidateActiveTokensAsync(Guid userId, string purpose, DateTimeOffset invalidatedAt, CancellationToken cancellationToken = default);
    Task<DateTimeOffset?> GetLastCreatedAtAsync(string normalizedEmail, string purpose, CancellationToken cancellationToken = default);
    Task<bool> TryConsumeAndVerifyEmailAsync(string tokenHash, DateTimeOffset now, CancellationToken cancellationToken = default);

}