using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;
using SocialHub.Core.Abstractions;
using SocialHub.Infrastructure.Data;
using SocialHub.Infrastructure.Security;
using SocialHub.Infrastructure.Services;
using SocialHub.Core.Entities;

namespace SocialHub.Infrastructure;


public static class DependencyInjection
{

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {

        // Retrieve Default connection string
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("Connection string 'Default' not found.");

        // Database connection (DbContext)
        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(connectionString));

        // Adds PasswordHasher Options
        services.AddOptions<PasswordHasherOptions>()
            .Bind(configuration.GetSection(PasswordHasherOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        // Adds JWT Options
        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        // Adds Refresh Token Options
        services.AddOptions<RefreshTokenOptions>()
            .Bind(configuration.GetSection(RefreshTokenOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        // Singleton Password Hasher
        services.AddSingleton<IPasswordHasher, BcryptPasswordHasher>();

        // Scoped Registration Service
        services.AddScoped<IRegistrationService, RegistrationService>();

        // Scoped Login Service
        services.AddScoped<ILoginService, LoginService>();

        // Singleton Dummy Hash Provider
        services.AddSingleton<DummyHashProvider>();

        // Singleton JWT token Service
        services.AddSingleton<ITokenService, JwtTokenService>();

        // Scoped User lookup Service 
        services.AddScoped<IUserService, UserService>();

        // Scoped Reference Token Service
        services.AddScoped<IRefreshTokenService, RefreshTokenServices>();

        // Singleton Time Provider
        services.AddSingleton(TimeProvider.System);

        return services;
    }

}