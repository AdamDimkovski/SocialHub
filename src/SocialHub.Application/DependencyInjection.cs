using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SocialHub.Application.Authentication.Common;
using SocialHub.Application.Authentication.Login;
using SocialHub.Application.Authentication.Refresh;
using SocialHub.Application.Authentication.Register;
using SocialHub.Application.Users.GetProfile;

namespace SocialHub.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Options used by Application handlers & API cookies
        services.AddOptions<RefreshTokenOptions>()
            .Bind(configuration.GetSection(RefreshTokenOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        // Authentication Handlers
        services.AddScoped<RegisterUserHandler>();
        services.AddScoped<LoginHandler>();
        services.AddScoped<IssueRefreshTokenHandler>();
        services.AddScoped<RotateRefreshTokenHandler>();
        services.AddScoped<RevokeRefreshTokenHandler>();

        // User Handlers
        services.AddScoped<GetUserProfileHandler>();

        return services;
    }
}
