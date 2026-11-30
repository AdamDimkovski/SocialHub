using SocialHub.Core.Results;

namespace SocialHub.Core.Abstractions;

public interface IUserService
{
    Task<UserProfile?> GetProfileAsync(Guid userId, CancellationToken cancellationToken = default); // Lookup User details
}