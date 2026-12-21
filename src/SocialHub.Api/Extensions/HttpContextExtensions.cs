using SocialHub.Api.RateLimiting;
using System.Net.Sockets;
using System.Net;

namespace SocialHub.Api.Extensions;

public static class HttpContextExtensions
{
    public static string GetClientIp(this HttpContext context)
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