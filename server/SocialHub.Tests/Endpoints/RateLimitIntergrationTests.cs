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
using System.Data.Common;

namespace SocialHub.Tests.Endpoints;

public sealed class RateLimitFactory : WebApplicationFactory<Program>, IAsyncLifetime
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

public class RateLimitTests : IClassFixture<RateLimitFactory>
{
    private readonly RateLimitFactory _factory;

    public RateLimitTests(RateLimitFactory factory) => _factory = factory;

    private WebApplicationFactory<Program> Limited(params (string Key, string Value)[] settings) =>
        _factory.WithWebHostBuilder(builder =>
        {
            foreach (var (key, value) in settings)
            {
                builder.UseSetting(key, value);
            }
        });

    private static HttpClient ClientFor(WebApplicationFactory<Program> factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });

    async Task<HttpStatusCode> GetMe(string? token, HttpClient client)
    {
        using var request = TestUsers.CreateAuthenticatedRequest(HttpMethod.Get, "/api/users/me", token);
        using var response = await client.SendAsync(request);
        return response.StatusCode;
    }

    async Task<HttpResponseMessage> Refresh(string cookie, HttpClient client)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh");
            request.Headers.Add("Cookie", cookie);
            return await client.SendAsync(request);
        }

    // Test : Rate limit caps login endpoint.
    [Fact]
    public async Task Login_OverLimit_Returns429_WithRetryAfter()
    {
        using var limited = Limited(("RateLimit:AuthPerMinute", "3"));
        using var client = ClientFor(limited);

        for (var i = 0; i < 3; i++)
        {
            using var attempt = await client.PostAsJsonAsync("/api/auth/login",
                new { identifier = "nobody", password = "Password123" });
            Assert.Equal(HttpStatusCode.Unauthorized, attempt.StatusCode);
        }

        using var blocked = await client.PostAsJsonAsync("/api/auth/login",
            new { identifier = "nobody", password = "Password123" });

        Assert.Equal(HttpStatusCode.TooManyRequests, blocked.StatusCode);
        Assert.NotNull(blocked.Headers.RetryAfter);
    }

    // Test : Shared counter exceeding rate limit returns 429
    [Fact]
    public async Task Register_And_Login_ShareOneCounter()
    {
        using var limited = Limited(("RateLimit:AuthPerMinute", "3"));
        using var client = ClientFor(limited);

        for (var i = 0; i < 2; i++)
        {
            var name = $"user_{Guid.NewGuid():N}"[..20];
            using var register = await client.PostAsJsonAsync("/api/auth/register",
                new { username = name, email = $"{name}@test.com", password = "Password123" });
            Assert.Equal(HttpStatusCode.Created, register.StatusCode);
        }

        using var allowed = await client.PostAsJsonAsync("/api/auth/login",
            new { identifier = "nobody", password = "Password123" });
        Assert.Equal(HttpStatusCode.Unauthorized, allowed.StatusCode);   // third request: allowed

        using var blocked = await client.PostAsJsonAsync("/api/auth/login",
            new { identifier = "nobody", password = "Password123" });
        Assert.Equal(HttpStatusCode.TooManyRequests, blocked.StatusCode);   // fourth: blocked
    }

    // Test : Does Rate limiting affect other endpoints
    [Fact]
    public async Task Me_Affected_By_Overlimit()
    {
        using var setupClient = ClientFor(_factory);              // generous limits
        var user = await TestUsers.CreateAuthenticatedUserAsync(setupClient);

        using var limited = Limited(("RateLimit:AuthPerMinute", "3"));
        using var client = ClientFor(limited);

        for (var i = 0; i < 3; i++)
        {
            using var attempt = await client.PostAsJsonAsync("/api/auth/login",
                new { identifier = "nobody", password = "Password123" });
        }

        using var blocked = await client.PostAsJsonAsync("/api/auth/login",
            new { identifier = "nobody", password = "Password123" });
        Assert.Equal(HttpStatusCode.TooManyRequests, blocked.StatusCode);   // proves login is exhausted

        Assert.Equal(HttpStatusCode.OK, await GetMe(user.AccessToken, setupClient));
    }

    // Test : Trailing Slash
    [Fact]
    public async Task Login_Trailing_Slash_Handling()
    {
        using var limited = Limited(("RateLimit:AuthPerMinute", "3"));
        using var client = ClientFor(limited);

        using var allowed1 = await client.PostAsJsonAsync("/api/auth/login",
            new { identifier = "nobody", password = "Password123" });
        Assert.Equal(HttpStatusCode.Unauthorized, allowed1.StatusCode);

        using var allowed2 = await client.PostAsJsonAsync("/api/auth/login",
            new { identifier = "nobody", password = "Password123" });
        Assert.Equal(HttpStatusCode.Unauthorized, allowed2.StatusCode);
        
        using var allowed3 = await client.PostAsJsonAsync("/api/auth/login",
            new { identifier = "nobody", password = "Password123" });
        Assert.Equal(HttpStatusCode.Unauthorized, allowed3.StatusCode);

        using var trailing = await client.PostAsJsonAsync("/api/auth/login/",
            new { identifier = "nobody", password = "Password123" });
        Assert.Equal(HttpStatusCode.TooManyRequests, trailing.StatusCode);
    }

    // Test : Casing
    [Fact]
    public async Task Login_Casing_Handling()
    {
        using var limited = Limited(("RateLimit:AuthPerMinute", "3"));
        using var client = ClientFor(limited);

        using var allowed1 = await client.PostAsJsonAsync("/api/auth/login",
            new { identifier = "nobody", password = "Password123" });
        Assert.Equal(HttpStatusCode.Unauthorized, allowed1.StatusCode);

        using var allowed2 = await client.PostAsJsonAsync("/api/auth/login",
            new { identifier = "nobody", password = "Password123" });
        Assert.Equal(HttpStatusCode.Unauthorized, allowed2.StatusCode);
        
        using var allowed3 = await client.PostAsJsonAsync("/api/auth/login",
            new { identifier = "nobody", password = "Password123" });
        Assert.Equal(HttpStatusCode.Unauthorized, allowed3.StatusCode);

        using var casing = await client.PostAsJsonAsync("/api/Auth/Login",
            new { identifier = "nobody", password = "Password123" });
        Assert.Equal(HttpStatusCode.TooManyRequests, casing.StatusCode);
    }

    // Test : General Limit
    [Fact]
    public async Task Me_GeneralLimit_Handling()
    {
        using var limited = Limited(("RateLimit:GeneralPerMinute", "3"));
        using var client = ClientFor(limited);
        var user = await TestUsers.CreateAuthenticatedUserAsync(client);

        Assert.Equal(HttpStatusCode.OK, await GetMe(user.AccessToken, client));
        Assert.Equal(HttpStatusCode.OK, await GetMe(user.AccessToken, client));
        Assert.Equal(HttpStatusCode.OK, await GetMe(user.AccessToken, client));
        Assert.Equal(HttpStatusCode.TooManyRequests, await GetMe(user.AccessToken, client));
    }

    // Test : Per User Buckets
    [Fact]    
    public async Task PerUser_BucketTest()
    {
        using var setupClient = ClientFor(_factory);

        var user1 = await TestUsers.CreateAuthenticatedUserAsync(setupClient);
        var user2 = await TestUsers.CreateAuthenticatedUserAsync(setupClient);

        using var limited = Limited(("RateLimit:GeneralPerMinute", "3"));
        using var client = ClientFor(limited);

        Assert.Equal(HttpStatusCode.OK, await GetMe(user1.AccessToken, client));
        Assert.Equal(HttpStatusCode.OK, await GetMe(user1.AccessToken, client));
        Assert.Equal(HttpStatusCode.OK, await GetMe(user1.AccessToken, client));
        Assert.Equal(HttpStatusCode.TooManyRequests, await GetMe(user1.AccessToken, client));
        Assert.Equal(HttpStatusCode.OK, await GetMe(user2.AccessToken, client));
    }

    // Test : Refresh Limit
    [Fact]
    public async Task Refresh_Limit_Test()
    {
        using var limited = Limited(("RateLimit:RefreshPerMinute", "3"));
        using var client = ClientFor(limited);

        var user = await TestUsers.CreateAuthenticatedUserAsync(client);

        var first = await Refresh(user.RefreshCookie, client);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);

        var second = await Refresh(user.RefreshCookie, client);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);

        var third = await Refresh(user.RefreshCookie, client);
        Assert.Equal(HttpStatusCode.OK, third.StatusCode);

        var garbage = await Refresh("garbage", client);
        Assert.Equal(HttpStatusCode.TooManyRequests, garbage.StatusCode);
    }

    // Test : Concurrency
    [Fact]
    public async Task Concurrency_Limit_Test()
    {
        using var limited = Limited(
            ("RateLimit:AuthConcurrency", "1"),
            ("RateLimit:AuthPerMinute", "1000"),
            ("PasswordHasher:WorkFactor", "12"));
        using var client = ClientFor(limited);


        // Run 5 concurrent Login Request
        var attempts = Enumerable.Range(0,5)
            .Select(_ => client.PostAsJsonAsync("/api/auth/login",
            new { identifier = "nobody", password = "Password123" }))
        .ToList();

        var responses = await Task.WhenAll(attempts);

        try
        {
            var statuses = responses.Select(r => r.StatusCode).ToList();

            Assert.Contains(HttpStatusCode.Unauthorized, statuses);
            Assert.Contains(HttpStatusCode.TooManyRequests, statuses);

            var rejected = responses.First(r => r.StatusCode == HttpStatusCode.TooManyRequests);
            Assert.Null(rejected.Headers.RetryAfter);
        }
        finally
        {
            foreach(var response in responses)
            {
                response.Dispose();
            }
        }
    }

}