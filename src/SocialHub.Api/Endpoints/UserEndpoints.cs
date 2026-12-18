using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;
using SocialHub.Api.Contracts.Users;
using SocialHub.Application.Users.GetProfile;

namespace SocialHub.Api.Endpoints;

public static class UserEndpoints
{
    public static IEndpointRouteBuilder MapUserEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var users = endpoints.MapGroup("/users")
            .RequireAuthorization();

        users.MapGet("/me", GetMeAsync)
            .WithName("GetCurrentUser")
            .WithSummary("Lookup User Details.");

        return endpoints;
    }

    private static async Task<IResult> GetMeAsync(
        ClaimsPrincipal user,
        GetUserProfileHandler handler,
        CancellationToken cancellationToken)
    {
        var subClaim = user.FindFirstValue(JwtRegisteredClaimNames.Sub)
            ?? user.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!Guid.TryParse(subClaim, out var userId))
        {
            return Results.Unauthorized();
        }

        var profile = await handler.HandleAsync(new GetUserProfileQuery(userId), cancellationToken);

        if (profile is null)
        {
            return Results.Unauthorized();
        }

        return Results.Ok(new UserResponse(
            profile.Id,
            profile.Username,
            profile.Email,
            profile.CreatedAt));
    }
}
