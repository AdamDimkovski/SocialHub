using SocialHub.Application.Abstractions.Persistence;
using SocialHub.Application.Users.Common;

namespace SocialHub.Application.Users.GetProfile;

public sealed class GetUserProfileHandler
{
    private readonly IUserRepository _userRepository;

    public GetUserProfileHandler(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public Task<UserProfile?> HandleAsync(
        GetUserProfileQuery query,
        CancellationToken cancellationToken = default)
    {
        return _userRepository.GetProfileByIdAsync(query.UserId, cancellationToken);
    }
}
