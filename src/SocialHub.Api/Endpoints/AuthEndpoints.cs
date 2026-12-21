using FluentValidation;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.Http;
using SocialHub.Api.Contracts.Auth;
using SocialHub.Api.RateLimiting;
using SocialHub.Api.Extensions;
using SocialHub.Infrastructure.Security;
using SocialHub.Application.Abstractions.Security;
using SocialHub.Application.Authentication.Common;
using SocialHub.Application.Authentication.Login;
using SocialHub.Application.Authentication.Refresh;
using SocialHub.Application.Authentication.Register;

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
            .WithSummary("Authenticates an existing user.");

        auth.MapPost("/refresh", RefreshAsync)
            .RequireRateLimiting(RateLimitPolicies.Refresh)
            .WithName("Refresh")
            .WithSummary("Rotates in new Refresh token.");

        auth.MapPost("/logout", LogoutAsync)
            .RequireRateLimiting(RateLimitPolicies.Refresh)
            .WithName("Logout")
            .WithSummary("Logs out user.");

        return endpoints;
    }

    // Helpers ---------------------------------------------------------------------------------------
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

    private static async Task<IResult?> VerifyCaptchaAsync(
    string? captchaToken,
    HttpContext httpContext,
    ICaptchaVerifier captchaVerifier,
    IOptions<CaptchaOptions> captchaOptions,
    CancellationToken cancellationToken)
    {
        var clientIp = httpContext.Connection.RemoteIpAddress?.ToString();

        var captchaOutcome = await captchaVerifier.VerifyAsync(
        captchaToken,
        clientIp,
        cancellationToken);

        if (captchaOutcome == CaptchaVerificationOutcome.Invalid)
        {
             return CaptchaRequiredProblem();
        }

        if (captchaOutcome == CaptchaVerificationOutcome.ProviderUnavailable)
        {
            httpContext.Response.Headers.RetryAfter = captchaOptions.Value.RetryAfterSeconds.ToString();
            return Results.Problem(
                statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "CAPTCHA verification service is temporarily unavailable.");
        }

        return null;

    }

        private static IResult CaptchaRequiredProblem() =>
            Results.Problem(
        title: "CAPTCHA verification required",
        detail: "A valid CAPTCHA token is required to complete this request.",
        statusCode: StatusCodes.Status400BadRequest, 
        extensions: new Dictionary<string, object?>
        {
            ["error"] = "captcha_required"
        });

    // Endpoint Methods ------------------------------------------------------------------------------
    private static async Task<IResult> RegisterAsync(
        RegisterUserRequest request,
        IValidator<RegisterUserRequest> validator,
        RegisterUserHandler handler,
        CancellationToken cancellationToken,
        HttpContext httpContext,
        ICaptchaVerifier captchaVerifier,
        IOptions<CaptchaOptions> captchaOptions)
    {
        
        // Captcha 
        if (await VerifyCaptchaAsync(request.CaptchaToken, httpContext, captchaVerifier, captchaOptions, cancellationToken) is { } captchaError)
            return captchaError;

        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return Results.ValidationProblem(validation.ToDictionary());
        }

        var command = new RegisterUserCommand(request.Username, request.Email, request.Password);
        var result = await handler.HandleAsync(command, cancellationToken);

        return result.Status switch
        {
            RegistrationStatus.Success => Results.Created(
                $"/api/users/{result.User!.Id}",
                new RegisterUserResponse(
                    result.User.Id,
                    result.User.Username,
                    result.User.Email,
                    result.User.CreatedAt)),
            RegistrationStatus.DuplicateUsername => Results.Unauthorized(),
            RegistrationStatus.DuplicateEmail => Results.Unauthorized(),
            _ => throw new InvalidOperationException($"Unexpected error has occurred: {result.Status}")
        };
    }

    private static async Task<IResult> LoginAsync(
        LoginRequest request,
        IValidator<LoginRequest> validator,
        LoginHandler loginHandler,
        IssueRefreshTokenHandler issueRefreshHandler,
        ITokenService tokenService,
        HttpContext httpContext,
        IOptions<RefreshTokenOptions> refreshOptions,
        CancellationToken cancellationToken,
        IOptions<CaptchaOptions> captchaOptions,
        ICaptchaVerifier captchaVerifier,
        ILoginFailureTracker loginTracker)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return Results.ValidationProblem(validation.ToDictionary());
        }

        httpContext.Response.Headers.CacheControl = "no-store";
        
        // Captcha 
        var normalisedIdentifier = request.Identifier.Trim().ToLowerInvariant();
        var clientIp = httpContext.GetClientIp();

        if (loginTracker.IsCaptchaRequired(clientIp, normalisedIdentifier))
        {
            if (await VerifyCaptchaAsync(request.CaptchaToken, httpContext, captchaVerifier, captchaOptions, cancellationToken) is { } captchaError)
            return captchaError;   
        }

        var command = new LoginCommand(request.Identifier, request.Password);
        var result = await loginHandler.HandleAsync(command, cancellationToken);

        if (result.Status == LoginStatus.InvalidCredentials)
        {
            loginTracker.IncrementLoginAttempts(clientIp, normalisedIdentifier);
            
            if (loginTracker.IsCaptchaRequired(clientIp, normalisedIdentifier))
            {
                return Results.Problem(statusCode: 401, title: "Invalid credentials.", extensions: new Dictionary<string, object?> { ["error"] = "captcha_required"});
            }

            return Results.Problem(statusCode: 401, title: "Invalid credentials.");
        }

        if (result.Status == LoginStatus.Success)
        {   

            loginTracker.ResetLoginAttempts(clientIp, normalisedIdentifier);

            var token = tokenService.CreateAccessToken(result.User!);
            var refreshToken = await issueRefreshHandler.HandleAsync(result.User!.Id, cancellationToken);

            var cookieOptions = GenerateRefreshCookie(refreshToken.ExpiresAt);
            httpContext.Response.Cookies.Append(refreshOptions.Value.CookieName, refreshToken.RawToken, cookieOptions);
            

            return Results.Ok(new LoginResponse(
                result.User.Id,
                result.User.Username,
                token.Value,
                token.ExpiresAt));
        }

        throw new InvalidOperationException($"Unexpected error has occurred: {result.Status}");
    }

    private static async Task<IResult> RefreshAsync(
        ITokenService tokenService,
        RotateRefreshTokenHandler rotateRefreshHandler,
        HttpContext httpContext,
        IOptions<RefreshTokenOptions> refreshOptions,
        CancellationToken cancellationToken)
    {
        httpContext.Response.Headers.CacheControl = "no-store";

        if (!httpContext.Request.Cookies.TryGetValue(refreshOptions.Value.CookieName, out var rawValue)
            || string.IsNullOrEmpty(rawValue))
        {
            return Results.Problem(statusCode: 401, title: "Refresh Token Failed.");
        }

        var rotation = await rotateRefreshHandler.HandleAsync(rawValue, cancellationToken);

        if (!rotation.IsSuccess)
        {
            var failedCookieOptions = GenerateRefreshCookie(DateTimeOffset.UtcNow);
            ClearCookie(httpContext.Response, refreshOptions.Value.CookieName, failedCookieOptions);
            return Results.Problem(statusCode: 401, title: "Refresh Token Failed.");
        }

        var cookieOptions = GenerateRefreshCookie(rotation.Token!.ExpiresAt);
        httpContext.Response.Cookies.Append(refreshOptions.Value.CookieName, rotation.Token.RawToken, cookieOptions);

        var token = tokenService.CreateAccessToken(rotation.User!);

        return Results.Ok(new LoginResponse(
            rotation.User!.Id,
            rotation.User.Username,
            token.Value,
            token.ExpiresAt));
    }

    private static async Task<IResult> LogoutAsync(
        RevokeRefreshTokenHandler revokeRefreshHandler,
        HttpContext httpContext,
        IOptions<RefreshTokenOptions> refreshOptions,
        CancellationToken cancellationToken)
    {
        httpContext.Response.Headers.CacheControl = "no-store";

        if (httpContext.Request.Cookies.TryGetValue(refreshOptions.Value.CookieName, out var rawValue)
            && !string.IsNullOrEmpty(rawValue))
        {
            await revokeRefreshHandler.HandleAsync(rawValue, cancellationToken);
        }

        var expiredCookieOptions = GenerateRefreshCookie(DateTimeOffset.UtcNow);
        ClearCookie(httpContext.Response, refreshOptions.Value.CookieName, expiredCookieOptions);

        return Results.NoContent();
    }
}
