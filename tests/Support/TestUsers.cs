using System.Net.Http.Headers;
using System.Net.Http.Json;
using SocialHub.Api.Contracts.Auth;

namespace SocialHub.Tests.Support;

public sealed record AuthenticatedTestUser(
    Guid Id,
    string Username,
    string Email,
    string Password,
    string AccessToken,
    string RefreshCookie);

public static class TestUsers
{
    public static HttpRequestMessage CreateAuthenticatedRequest(
        HttpMethod method,
        string url,
        string? token)
    {
        var request = new HttpRequestMessage(method, url);
        if (!string.IsNullOrWhiteSpace(token))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return request;
    }

    public static string GetCookie(HttpResponseMessage response)
    {
        if (!response.Headers.TryGetValues("Set-Cookie", out var values))
            return string.Empty;

        var setCookie = values.FirstOrDefault() ?? string.Empty;
        return setCookie.Split(';')[0];
    }

    public static async Task<AuthenticatedTestUser> CreateAuthenticatedUserAsync(
        HttpClient client,
        string password = "Password123!")
    {
        var username = $"user_{Guid.NewGuid():N}"[..20];
        var email = $"{username}@test.com";

        using var registerResponse = await client.PostAsJsonAsync("/api/auth/register", new
        {
            username,
            email,
            password
        });
        registerResponse.EnsureSuccessStatusCode();

        using var loginResponse = await client.PostAsJsonAsync("/api/auth/login", new
        {
            identifier = username,
            password
        });
        loginResponse.EnsureSuccessStatusCode();

        var loginBody = await loginResponse.Content.ReadFromJsonAsync<LoginResponse>()
            ?? throw new InvalidOperationException("Failed to deserialize LoginResponse.");

        var refreshCookie = GetCookie(loginResponse);

        return new AuthenticatedTestUser(
            loginBody.Id,
            loginBody.Username,
            email,
            password,
            loginBody.AccessToken,
            refreshCookie);
    }
}
