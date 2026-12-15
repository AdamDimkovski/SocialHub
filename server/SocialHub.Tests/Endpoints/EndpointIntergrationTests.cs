using SocialHub.Tests.Support;
using SocialHub.Infrastructure.Data;
using SocialHub.Api.DTOs.Auth;
using System.Net.Http.Json;
using System.Net;
using System.Net.Http.Headers;
using Testcontainers.PostgreSql;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Hosting;
using Xunit;

namespace SocialHub.Tests.Endpoints;

public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:16")
        .Build();

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();

        // Apply your real migrations to the empty container database.
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();
    }
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", _postgres.GetConnectionString());
        builder.UseSetting("Jwt:SigningKey", "}I<Ec+;S'^N&PdFe#MuL3!HH.vuOz#2Z%`ZRf?uEK-[v3CchgL}c:YaMk5f;W%%h");
        builder.UseSetting("Jwt:Issuer", "test-issuer");
        builder.UseSetting("Jwt:Audience", "test-audience");

        // Generous limits, so ordinary tests never trip the limiter.
        builder.UseSetting("RateLimit:AuthConcurrency", "100");
        builder.UseSetting("RateLimit:AuthPerMinute", "1000");
        builder.UseSetting("RateLimit:RefreshPerMinute", "1000");
        builder.UseSetting("RateLimit:GeneralPerMinute", "10000");

        builder.UseSetting("PasswordHasher:WorkFactor", "4");
    }
    async Task IAsyncLifetime.DisposeAsync() => await _postgres.DisposeAsync();
}

[CollectionDefinition("api")]
public class ApiCollection : ICollectionFixture<ApiFactory> { }

[Collection("api")]
public class AuthFlowTests
{
    private readonly ApiFactory _factory;

    public AuthFlowTests(ApiFactory factory) => _factory = factory;

    private HttpClient NewClient(bool handleCookies = true) => _factory.CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),   // Secure cookies need https
        AllowAutoRedirect = false,
        HandleCookies = handleCookies
    });

    async Task<HttpResponseMessage> Refresh(string cookie, HttpClient client)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh");
            request.Headers.Add("Cookie", cookie);
            return await client.SendAsync(request);
        }

    async Task<HttpStatusCode> GetMe(string? token, HttpClient client)
        {
            using var request = TestUsers.CreateAuthenticatedRequest(HttpMethod.Get, "/api/users/me", token);
            using var response = await client.SendAsync(request);
            return response.StatusCode;
        }

    // Test : Registration Endpoint Validation Works.
    [Fact]
    public async Task Register_DuplicateUsernameOrEmail_Returns409()
    {
        var client = NewClient();
        var existing = await TestUsers.CreateAuthenticatedUserAsync(client);
        var other = $"user_{Guid.NewGuid():N}"[..20];

        var sameUsername = await client.PostAsJsonAsync("/api/auth/register",
            new { username = existing.Username, email = $"{other}@test.com", password = existing.Password });
        Assert.Equal(HttpStatusCode.Conflict, sameUsername.StatusCode);

        var sameEmail = await client.PostAsJsonAsync("/api/auth/register",
            new { username = other, email = existing.Email, password = existing.Password });
        Assert.Equal(HttpStatusCode.Conflict, sameEmail.StatusCode);
    }

    // Test : Weak Password Returns 400.
    [Theory]
    [InlineData("Password")]   // no digits
    [InlineData("12345678")]   // no letters
    [InlineData("Pa1")]        // too short
    public async Task Register_WeakPassword_Returns400(string password)
    {
        var username = $"user_{Guid.NewGuid():N}"[..20];

        var response = await NewClient().PostAsJsonAsync("/api/auth/register",
            new { username, email = $"{username}@test.com", password });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // Test : Login with wrong password and Unknown user returns 401.
    [Fact]
    public async Task Login_WrongPasswordOrUnknownUser_Returns401()
    {
        var client = NewClient();
        var user = await TestUsers.CreateAuthenticatedUserAsync(client);

        var wrongPassword = await client.PostAsJsonAsync("/api/auth/login",
            new { identifier = user.Username, password = "Password124" });
        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);

        var unknownUser = await client.PostAsJsonAsync("/api/auth/login",
            new { identifier = $"user_{Guid.NewGuid():N}"[..20], password = user.Password });
        Assert.Equal(HttpStatusCode.Unauthorized, unknownUser.StatusCode);
    }

    // Test : /me correctly returns 200, 401 with no header and 401 with changed token.
    [Fact]
    public async Task Me_RequiresValidToken()
    {
        var client = NewClient();
        var user = await TestUsers.CreateAuthenticatedUserAsync(client);

        // Change the first character of the JWT signature
        var parts = user.AccessToken.Split('.');
        parts[2] = (parts[2][0] == 'A' ? "B" : "A") + parts[2][1..];
        var tampered = string.Join('.', parts);

        Assert.Equal(HttpStatusCode.OK, await GetMe(user.AccessToken, client));
        Assert.Equal(HttpStatusCode.Unauthorized, await GetMe(null, client));
        Assert.Equal(HttpStatusCode.Unauthorized, await GetMe(tampered, client));
    }

    // Test : Refresh returns a new access token and cookie
    [Fact]
    public async Task Refresh_FunctionsCorrectly()
    {
        // Arrange
        var client = NewClient();
        var user = await TestUsers.CreateAuthenticatedUserAsync(client);

        // Act
        var response = await client.PostAsync("/api/auth/refresh", null);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<LoginResponse>();

        Assert.NotEqual(user.AccessToken, body!.AccessToken);
        Assert.NotEqual(user.RefreshCookie, TestUsers.GetCookie(response));
    }

    // Test : Reusing an old refresh token is rejected and revokes the new one.
    [Fact]
    public async Task Refresh_ReusedToken_RevokesNewToken()
    {
        // Arrange
        var client = NewClient(handleCookies: false);
        var user = await TestUsers.CreateAuthenticatedUserAsync(client);

        // Act
        var first = await Refresh(user.RefreshCookie, client);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);

        var reuseOld = await Refresh(user.RefreshCookie, client);
        var useNew = await Refresh(TestUsers.GetCookie(first), client);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, reuseOld.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, useNew.StatusCode);
    }

    // Test : Logout returns 204 but refreshing after logout returns 401
    [Fact]
    public async Task Logout_RefreshWork()
    {
        // Arrange
        var client = NewClient(handleCookies: false);
        var user = await TestUsers.CreateAuthenticatedUserAsync(client);

        // Act
        using var logoutRequest = TestUsers.CreateAuthenticatedRequest(
        HttpMethod.Post, "/api/auth/logout", user.AccessToken);
        logoutRequest.Headers.Add("Cookie", user.RefreshCookie);
        var logout = await client.SendAsync(logoutRequest);

        using var refreshRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh");
        refreshRequest.Headers.Add("Cookie", user.RefreshCookie);
        var refresh = await client.SendAsync(refreshRequest);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
    }

    // Test : Logout with no cookie send 204
    [Fact]
    public async Task Logout_noCookie()
    {
        // Arrange
        var client = NewClient(handleCookies: false);
        var user = await TestUsers.CreateAuthenticatedUserAsync(client);

        // Act
        using var logoutRequest = TestUsers.CreateAuthenticatedRequest(
        HttpMethod.Post, "/api/auth/logout", user.AccessToken);
        var logout = await client.SendAsync(logoutRequest);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
    }

    // Test : Refresh with no cookie, or a garbage one, returns 401
    [Fact]
    public async Task Refresh_MissingOrGarbageCookie_Returns401()
    {
        // Arrange
        var client = NewClient(handleCookies: false);
        var user = await TestUsers.CreateAuthenticatedUserAsync(client);
        var cookieName = user.RefreshCookie.Split('=')[0];

        // Act
        var noCookie = await client.PostAsync("/api/auth/refresh", null);

        using var garbageRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh");
        garbageRequest.Headers.Add("Cookie", $"{cookieName}=abc");
        var garbage = await client.SendAsync(garbageRequest);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, noCookie.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, garbage.StatusCode);
    }

    // Test : /me for a user deleted from the database
    [Fact]
    public async Task Me_DeletedUser_Returns401()
    {
        // Arrange
        var client = NewClient();
        var user = await TestUsers.CreateAuthenticatedUserAsync(client);

        // Act
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var deleted = await db.Users
                .Where(u => u.Username == user.Username)
                .ExecuteDeleteAsync();

            Assert.Equal(1, deleted);   // make sure the setup really happened
        }

        using var request = TestUsers.CreateAuthenticatedRequest(
            HttpMethod.Get, "/api/users/me", user.AccessToken);
        using var response = await client.SendAsync(request);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}