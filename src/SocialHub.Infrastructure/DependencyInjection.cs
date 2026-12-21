using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SocialHub.Application.Abstractions.Persistence;
using SocialHub.Application.Abstractions.Security;
using SocialHub.Infrastructure.Persistence;
using SocialHub.Infrastructure.Persistence.Repositories;
using SocialHub.Infrastructure.Security;

namespace SocialHub.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("Connection string 'Default' not found.");

        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(connectionString));

        // Security & Token Options
        services.AddOptions<PasswordHasherOptions>()
            .Bind(configuration.GetSection(PasswordHasherOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<LoginFailureOptions >()
            .Bind(configuration.GetSection(LoginFailureOptions .SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        
        services.AddOptions<CaptchaOptions>()
            .Bind(configuration.GetSection(CaptchaOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        // Repositories
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();

        // Security & Clock Providers
        services.AddSingleton<IPasswordHasher, BcryptPasswordHasher>();
        services.AddSingleton<IDummyHashProvider, DummyHashProvider>();
        services.AddSingleton<ITokenService, JwtTokenService>();
        services.AddMemoryCache();
        services.AddSingleton<ILoginFailureTracker, InMemoryLoginFailureTracker>();

        services.AddHttpClient<ICaptchaVerifier, HttpCaptchaVerifier>((sp, client) =>
        {
            var captchaOptions = sp.GetRequiredService<IOptions<CaptchaOptions>>().Value;
            client.Timeout = TimeSpan.FromSeconds(captchaOptions.TimeoutSeconds);
        });

        services.AddSingleton(TimeProvider.System);

        return services;
    }
}
