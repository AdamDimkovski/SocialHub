using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using System.Net;
using System.Net.Sockets;

namespace SocialHub.Api.RateLimiting;

public static class RateLimitingExtensions
{
    public static IServiceCollection AddRateLimiting(this IServiceCollection services)
    {
        // Bind and validate custom rate limit settings.
        services.AddOptions<RateLimitOptions>()
            .BindConfiguration(RateLimitOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        // Register the rate limiting services.
        services.AddRateLimiter();

        // Configure RateLimiterOptions using IOptions<RateLimitOptions>.
        services.AddOptions<RateLimiterOptions>()
            .Configure<IOptions<RateLimitOptions>>((options, rateLimitSettings) =>
            {
                var settings = rateLimitSettings.Value;

                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

                options.AddPolicy(RateLimitPolicies.General, context =>
                {
                    var partitionKey = context.User.FindFirstValue("sub")
                        ?? GetClientIp(context);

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
                    var partitionKey = GetClientIp(context);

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
                // Chain fixed window.
                var authWindowLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                    {
                        var path = context.Request.Path;
                        var isAuthEndpoint = path.StartsWithSegments("/api/auth/login", StringComparison.OrdinalIgnoreCase)
                            || path.StartsWithSegments("/api/auth/register", StringComparison.OrdinalIgnoreCase);

                        // Runs when a global endpoint isn't login or register.
                        if (!isAuthEndpoint)
                        {
                            return RateLimitPartition.GetNoLimiter(RateLimitPolicies.AnonymousFallbackKey);
                        }

                        return RateLimitPartition.GetFixedWindowLimiter(
                            partitionKey: GetClientIp(context),
                            factory: _ => new FixedWindowRateLimiterOptions
                            {
                                PermitLimit = settings.AuthPerMinute,
                                Window = TimeSpan.FromMinutes(1),
                                QueueLimit = 0,
                            });
                    });
                // Chain concurrency.
                var authConcurrencyLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                    {

                        var path = context.Request.Path;
                        var isAuthEndpoint = path.StartsWithSegments("/api/auth/login", StringComparison.OrdinalIgnoreCase)
                            || path.StartsWithSegments("/api/auth/register", StringComparison.OrdinalIgnoreCase);

                        // Runs when a global endpoint isn't login or register.
                        if (!isAuthEndpoint)
                        {
                            return RateLimitPartition.GetNoLimiter(RateLimitPolicies.AnonymousFallbackKey);
                        }
                        return RateLimitPartition.GetConcurrencyLimiter(
                            partitionKey: GetClientIp(context),
                            factory: _ => new ConcurrencyLimiterOptions
                            {
                                PermitLimit = settings.AuthConcurrency,
                                QueueLimit = 0,
                            }
                        );
                    });
                // CHAINING THEM TOGETHER OHHHHHHHHH YEAHHHH.
                options.GlobalLimiter = PartitionedRateLimiter.CreateChained(
                    authWindowLimiter,
                    authConcurrencyLimiter
                );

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

    private static string GetClientIp(HttpContext context)
    {
        var ip = context.Connection.RemoteIpAddress;

        if (ip is null)
            return RateLimitPolicies.AnonymousFallbackKey;

        if (ip.IsIPv4MappedToIPv6)
            ip = ip.MapToIPv4();

        if (ip.AddressFamily == AddressFamily.InterNetwork)
            return ip.ToString();

        if (ip.AddressFamily == AddressFamily.InterNetworkV6)
        {
            byte[] bytes = ip.GetAddressBytes();
            Array.Clear(bytes, 8, 8);
            return new IPAddress(bytes).ToString();
        }

        return ip.ToString();
    }

}
