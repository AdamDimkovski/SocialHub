using SocialHub.Application.Users.Common;
using SocialHub.Application.Authentication.Common;
using SocialHub.Domain.Identity;

namespace SocialHub.Application.Abstractions.Persistence;

public interface IUserRepository
{
    Task<bool> ExistsByUsernameAsync(string normalizedUsername, CancellationToken cancellationToken = default);
    Task<bool> ExistsByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default);
    Task<User?> FindByUsernameAsync(string normalizedUsername, CancellationToken cancellationToken = default);
    Task<User?> FindByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default);
    Task<AuthenticatedUser?> FindAuthenticatedUserByIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<UserProfile?> GetProfileByIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<UserWriteOutcome> AddAsync(User user, CancellationToken cancellationToken = default);
    Task<bool> TryUpdatePasswordHashAsync(User user, string newPasswordHash, CancellationToken cancellationToken = default);
}


public enum UserWriteOutcome
{
    Success,
    DuplicateUsername,
    DuplicateEmail
}
