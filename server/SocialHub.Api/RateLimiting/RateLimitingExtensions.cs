using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace SocialHub.Api.RateLimiting;

public static class RateLimitingExtensions
{
    public static IServiceCollection AddRateLimiting(this IServiceCollection services)
    {
        // Bind and validate custom rate limit settings
        services.AddOptions<RateLimitOptions>()
            .BindConfiguration(RateLimitOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        // Register the rate limiting services
        services.AddRateLimiter();

        // Configure RateLimiterOptions using IOptions<RateLimitOptions>
        services.AddOptions<RateLimiterOptions>()
            .Configure<IOptions<RateLimitOptions>>((options, rateLimitSettings) =>
            {
                var settings = rateLimitSettings.Value;

                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

                options.AddPolicy(RateLimitPolicies.General, context =>
                {
                    var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
                    var partitionKey = context.User.FindFirstValue("sub")
                        ?? userId
                        ?? context.Connection.RemoteIpAddress?.ToString()
                        ?? RateLimitPolicies.AnonymousFallbackKey;

                    return RateLimitPartition.GetFixedWindowLimiter(
                        partitionKey: partitionKey,
                        factory: _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = settings.GeneralPerMinute,
                            Window = TimeSpan.FromMinutes(1),
                            QueueLimit = 0,
                        });
                });

                options.AddPolicy(RateLimitPolicies.Refresh, context =>
                {
                    var partitionKey = context.Connection.RemoteIpAddress?.ToString()
                        ?? RateLimitPolicies.AnonymousFallbackKey;

                    return RateLimitPartition.GetSlidingWindowLimiter(
                        partitionKey: partitionKey,
                        factory: _ => new SlidingWindowRateLimiterOptions
                        {
                            PermitLimit = settings.RefreshPerMinute,
                            Window = TimeSpan.FromMinutes(1),
                            QueueLimit = 0,
                            SegmentsPerWindow = 4,
                        });
                });

                options.OnRejected = async (context, token) =>
                {
                    if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                    {
                        context.HttpContext.Response.Headers.RetryAfter =
                            ((int)retryAfter.TotalSeconds).ToString();
                    }

                    context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;

                    await context.HttpContext.Response.WriteAsJsonAsync(new
                    {
                        title = "Too many requests",
                        detail = "Rate limit exceeded. Please wait before trying again."
                    }, token);
                };
            });

        return services;
    }
}
