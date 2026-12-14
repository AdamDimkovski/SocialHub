using SocialHub.Api.DTOs.Auth;
using System.Net.Http.Json;
using System.Net.Http.Headers;
using System.Net;
using Microsoft.VisualBasic;

namespace SocialHub.Tests.Support;

public sealed record TestUser(string Username, string Email, string Password, string AccessToken, string RefreshCookie);

internal static class TestUsers
{
    public static async Task<TestUser> CreateAuthenticatedUserAsync(HttpClient client)
    {
        var username = $"user_{Guid.NewGuid():N}"[..20];
        var email = $"{username}@test.com";
        var password = "Password123";

        var register = await client.PostAsJsonAsync("/api/auth/register",
            new {username, email, password});

        register.EnsureSuccessStatusCode();

        var login = await client.PostAsJsonAsync("/api/auth/login",
            new {identifier = username, password});
        
        login.EnsureSuccessStatusCode();

        var refreshCookie = GetCookie(login);

        var loginBody = await login.Content.ReadFromJsonAsync<LoginResponse>()
            ?? throw new InvalidOperationException("Login succeeded, but the response body was null.");

        return new TestUser(username, email, password, loginBody.AccessToken, refreshCookie);
    }

    public static HttpRequestMessage CreateAuthenticatedRequest(HttpMethod method, string url, string? accessToken)
    {   
        var request = new HttpRequestMessage(method, url);

        if (!string.IsNullOrWhiteSpace(accessToken))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        return request;
    }

    public static string GetCookie(HttpResponseMessage response) =>
        response.Headers.GetValues("Set-Cookie").Single().Split(';')[0];

}