using SocialHub.Api.DTOs.Auth;
using SocialHub.Core.Abstractions;
using SocialHub.Core.Results;
using SocialHub.Infrastructure.Security;
using FluentValidation;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Net;
using SocialHub.Api.RateLimiting;

namespace SocialHub.Api.Endpoints;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var auth = endpoints.MapGroup("/auth");

        auth.MapPost("/register", RegisterAsync)
            .WithName("Register")
            .WithSummary("Registers a new user.");

        auth.MapPost("/login", LoginAsync)
            .WithName("Login")
            .WithSummary("Authenticates a existing user.");

        auth.MapPost("/refresh", RefreshAsync)
            .RequireRateLimiting(RateLimitPolicies.Refresh)
            .WithName("Refresh")
            .WithSummary("Rotates in new Refresh token.");

        auth.MapPost("/logout", LogoutAsync)
            .RequireRateLimiting(RateLimitPolicies.Refresh)
            .WithName("Logout")
            .WithSummary("Logouts");

        return endpoints;
    }

    // Helpers for endpoints. ------------------------------------------------------------------------
    private static CookieOptions GenerateRefreshCookie(DateTimeOffset expiry)
    {
        return new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Expires = expiry,
            Path = "/api/auth"
        };
    }

    private static void ClearCookie(HttpResponse http, string cookieName, CookieOptions cookieOptions)
    {
        http.Cookies.Delete(cookieName, cookieOptions);
    }

    // -----------------------------------------------------------------------------------------------
    private static async Task<IResult> RegisterAsync(
    RegisterUserRequest request,
    IValidator<RegisterUserRequest> validator,
    IRegistrationService registrationService)
    {

        // Validation obj, waits for request, checks if valid, returns error in message.
        var validation = await validator.ValidateAsync(request);

        if (!validation.IsValid)
        {
            return Results.ValidationProblem(validation.ToDictionary());
        }

        var result = await registrationService.RegisterAsync(
            request.Username, request.Email, request.Password);

        return result.Status switch
        {
            RegistrationStatus.Success => Results.Created($"/api/users/{result.User!.Id}", new RegisterUserResponse(
                result.User.Id, result.User.Username, result.User.Email, result.User.CreatedAt)),
            RegistrationStatus.DuplicateUsername => Results.Conflict(new { error = "Username already taken." }),
            RegistrationStatus.DuplicateEmail => Results.Conflict(new { error = "Email already taken." }),
            _ => throw new InvalidOperationException($"Unexpected error has occured: {result.Status}")

        };
    }

    private static async Task<IResult> LoginAsync(
        LoginRequest request,
        IValidator<LoginRequest> validator,
        ILoginService loginService,
        ITokenService tokenService,
        HttpContext httpContext,
        IRefreshTokenService refreshService,
        IOptions<RefreshTokenOptions> refreshOptions)
    {
        // Validation obj, waits for request, checks if valid, returns error in message.
        var validation = await validator.ValidateAsync(request);

        if (!validation.IsValid)
        {
            return Results.ValidationProblem(validation.ToDictionary());
        }

        var result = await loginService.LoginAsync(
            request.Identifier, request.Password);

        httpContext.Response.Headers.CacheControl = "no-store";

        // Invalid Credentials Case
        if (result.Status == LoginStatus.InvalidCredentials)
        {
            return Results.Problem(statusCode: 401, title: "Invalid credentials.");
        }

        // Sucess Case
        if (result.Status == LoginStatus.Success)
        {
            var token = tokenService.CreateAccessToken(result.User!);

            var refreshToken = await refreshService.IssueAsync(result.User!.Id);

            var cookieOptions = GenerateRefreshCookie(refreshToken.ExpiresAt);

            httpContext.Response.Cookies.Append(refreshOptions.Value.CookieName, refreshToken.RawToken, cookieOptions);

            return Results.Ok(new LoginResponse(
                result.User!.Id,
                result.User.Username,
                token.Value,
                token.ExpiresAt));
        }

        // Unexpected Error
        return result.Status switch
        {
            _ => throw new InvalidOperationException($"Unexpected error has occured: {result.Status}")
        };
    }

    private static async Task<IResult> RefreshAsync(
        ITokenService tokenService,
        HttpContext httpContext,
        IRefreshTokenService refreshService,
        IOptions<RefreshTokenOptions> refreshOptions)
    {
        httpContext.Response.Headers.CacheControl = "no-store";

        if (!httpContext.Request.Cookies.TryGetValue(refreshOptions.Value.CookieName, out var rawValue)
            || string.IsNullOrEmpty(rawValue))
        {
            return Results.Problem(statusCode: 401, title: "Refresh Token Failed.");
        }

        var rotation = await refreshService.RotateAsync(rawValue);

        if (!rotation.IsSuccess)
        {
            var failedCookieOptions = GenerateRefreshCookie(DateTimeOffset.UtcNow);
            ClearCookie(httpContext.Response, refreshOptions.Value.CookieName, failedCookieOptions);
            return Results.Problem(statusCode: 401, title: "Refresh Token Failed.");
        }

        var cookieOptions = GenerateRefreshCookie(rotation.Token!.ExpiresAt);

        httpContext.Response.Cookies.Append(refreshOptions.Value.CookieName, rotation.Token!.RawToken, cookieOptions);

        var token = tokenService.CreateAccessToken(rotation.User!);

        return Results.Ok(new LoginResponse(rotation.User!.Id, rotation.User.Username,
            token.Value, token.ExpiresAt));
    }

    private static async Task<IResult> LogoutAsync(
    HttpContext httpContext,
    IRefreshTokenService refreshService,
    IOptions<RefreshTokenOptions> refreshOptions)
    {
        httpContext.Response.Headers.CacheControl = "no-store";

        // 1. Read the refresh cookie if present and revoke it in the database
        if (httpContext.Request.Cookies.TryGetValue(refreshOptions.Value.CookieName, out var rawValue)
            && !string.IsNullOrEmpty(rawValue))
        {
            await refreshService.RevokeAsync(rawValue);
        }

        // 2. Always clear the cookie on the client using the matching Path/options
        var expiredCookieOptions = GenerateRefreshCookie(DateTimeOffset.UtcNow);
        ClearCookie(httpContext.Response, refreshOptions.Value.CookieName, expiredCookieOptions);

        return Results.NoContent();
    }

}



