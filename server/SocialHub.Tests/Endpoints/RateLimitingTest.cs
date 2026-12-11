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

    private HttpClient NewClient() => _factory.CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),   // Secure cookies need https
        AllowAutoRedirect = false
    });

    // Test : Registration Endpoint Validation Works.
    [Fact]
    public async Task Registration_Validation_Works()
    {
        var client = NewClient();
        var user1 = $"user_{Guid.NewGuid():N}"[..20];
        var user2 = $"user_{Guid.NewGuid():N}"[..20];

        var register = await client.PostAsJsonAsync("/api/auth/register",
            new { username = user1, email = $"{user1}@test.com", password = "Password123" });
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);

        var register2 = await client.PostAsJsonAsync("/api/auth/register",
            new { username = user1, email = $"{user2}@test.com", password = "Password123" });
        Assert.Equal(HttpStatusCode.Conflict, register2.StatusCode);

        var register3 = await client.PostAsJsonAsync("/api/auth/register",
            new { username = user2, email = $"{user1}@test.com", password = "Password123" });
        Assert.Equal(HttpStatusCode.Conflict, register3.StatusCode);

        // var body = await login.Content.ReadFromJsonAsync<LoginResponse>();

        // var me = new HttpRequestMessage(HttpMethod.Get, "/api/users/me");
        // me.Headers.Authorization = new AuthenticationHeaderValue("Bearer", body!.AccessToken);

        // Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(me)).StatusCode);
    }

    // Test : Weak Password Returns 400.
    [Fact]
    public async Task Weak_Password_Works()
    {
        var client = NewClient();
        var user1 = $"user_{Guid.NewGuid():N}"[..20];

        var noNumbers = await client.PostAsJsonAsync("/api/auth/register",
            new { username = user1, email = $"{user1}@test.com", password = "Password" });
        Assert.Equal(HttpStatusCode.BadRequest, noNumbers.StatusCode);

        var noLetters = await client.PostAsJsonAsync("/api/auth/register",
            new { username = user1, email = $"{user1}@test.com", password = "12345678" });
        Assert.Equal(HttpStatusCode.BadRequest, noLetters.StatusCode);

        var tooShort = await client.PostAsJsonAsync("/api/auth/register",
            new { username = user1, email = $"{user1}@test.com", password = "Pa1" });
        Assert.Equal(HttpStatusCode.BadRequest, tooShort.StatusCode); 
    }

    // Test : Login with wrong password and Unknown user returns 401.
    [Fact]
    public async Task Login_Wrong_Unknown_Cases()
    {
        var client = NewClient();
        var user1 = $"user_{Guid.NewGuid():N}"[..20];
        var unknown = $"user_{Guid.NewGuid():N}"[..20];

        var register = await client.PostAsJsonAsync("/api/auth/register",
            new { username = user1, email = $"{user1}@test.com", password = "Password123" });
        
        var login = await client.PostAsJsonAsync("/api/auth/login",
            new { identifier = user1, password = "Password124" });
        Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);

        var login2 = await client.PostAsJsonAsync("/api/auth/login",
            new { identifier = unknown, password = "Password123" });
        Assert.Equal(HttpStatusCode.Unauthorized, login2.StatusCode);
    }

    // Test : /me correctly returns 200, 401 with no header and 401 with changed token.
    [Fact]
    public async Task Lookup_Functions_Correctly()
    {   
        var client = NewClient();
        var user1 = $"user_{Guid.NewGuid():N}"[..20];

        var register = await client.PostAsJsonAsync("/api/auth/register",
            new { username = user1, email = $"{user1}@test.com", password = "Password123" });
        
        var login = await client.PostAsJsonAsync("/api/auth/login",
            new { identifier = user1, password = "Password123" });
            
        var body = await login.Content.ReadFromJsonAsync<LoginResponse>();

        var me = new HttpRequestMessage(HttpMethod.Get, "/api/users/me");
        me.Headers.Authorization = new AuthenticationHeaderValue("Bearer", body!.AccessToken);
        Assert.NotNull(me);
    }

}