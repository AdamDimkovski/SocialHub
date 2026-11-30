using SocialHub.Api.DTOs.Users;
using SocialHub.Core.Abstractions;
using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;

namespace SocialHub.Api.Endpoints;

public static class UserEndpoints
{
    public static IEndpointRouteBuilder MapUserEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var users = endpoints.MapGroup("/users")
            .RequireAuthorization();

        users.MapGet("/me", GetMeAsync)
            .WithName("Users")
            .WithSummary("Lookup User Details.");

        return endpoints;
    }

    private static async Task<IResult> GetMeAsync(
    ClaimsPrincipal user, IUserService userService, 
    CancellationToken cancellationToken)
    {
        var subClaim = user.FindFirstValue(JwtRegisteredClaimNames.Sub);
        if (!Guid.TryParse(subClaim, out var userId))
        {
            return Results.Unauthorized();
        }

        
        var profile = await userService.GetProfileAsync(userId, cancellationToken);

        if (profile is null)
        {
            return Results.Unauthorized();
        }

        return Results.Ok(new UserResponse(profile.Id, profile.Username,
        profile.Email, profile.CreatedAt));
    }
}