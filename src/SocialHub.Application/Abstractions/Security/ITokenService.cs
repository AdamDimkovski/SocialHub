using SocialHub.Application.Authentication.Common;

namespace SocialHub.Application.Abstractions.Security;

public interface ITokenService
{
    AccessToken CreateAccessToken(AuthenticatedUser authenticatedUser); // Creates an access token for a AuthenticatedUser
}