using SocialHub.Core.Results;

namespace SocialHub.Core.Abstractions;

public interface ITokenService
{
    AccessToken CreateAccessToken(AuthenticatedUser authenticatedUser); // Creates an access token for a AuthenticatedUser
}