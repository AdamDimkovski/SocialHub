using SocialHub.Application.Abstractions.Security;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Caching.Memory;

namespace SocialHub.Infrastructure.Security;

// Implementation which checks if a user should have a captcha load for login attempts.
public sealed class InMemoryLoginFailureTracker : ILoginFailureTracker
{

    private readonly LoginFailureOptions _options;
    private readonly IMemoryCache _memoryCache;
    private readonly Lock _lock = new();

    public InMemoryLoginFailureTracker(
        IOptions<LoginFailureOptions> options,
        IMemoryCache memoryCache)
    {
        _options = options.Value;
        _memoryCache = memoryCache;
    }

    private static string IpOnlyKey(string clientIp)
    {
        return $"login_fail:ip:{clientIp}";
    }
    private static string IpPlusIdentifierKey(string clientIp, string normalisedIdentifier)
    {
        return $"login_fail:pair:{clientIp}:{normalisedIdentifier}";
    }
    private void IncrementKey(string key, TimeSpan slidingExpiration)
    {
        int currentCount = _memoryCache.Get<int>(key);
        
        _memoryCache.Set(key, currentCount + 1, new MemoryCacheEntryOptions { SlidingExpiration = slidingExpiration });
    }
    public bool IsCaptchaRequired(string clientIp, string normalisedIdentifier)
    {
        int IpKey =_memoryCache.Get<int>(IpOnlyKey(clientIp));

        if (IpKey >= _options.TotalLoginThreshold)
        {
            return true;
        }

        int IpIdentifierKey =_memoryCache.Get<int>(IpPlusIdentifierKey(clientIp, normalisedIdentifier));

        if(IpIdentifierKey >= _options.LowerLoginThreshold)
        {
            return true;
        }

        return false;
    }

    public void IncrementLoginAttempts (string clientIp, string normalisedIdentifier)
    {
        TimeSpan slidingWindow = TimeSpan.FromMinutes(_options.SlidingExpirationMinutes);

        lock (_lock)
        {
            IncrementKey(IpOnlyKey(clientIp), slidingWindow);
            IncrementKey(IpPlusIdentifierKey(clientIp, normalisedIdentifier), slidingWindow);
        }
    }

    public void ResetLoginAttempts (string clientIp, string normalisedIdentifier)
    {
        _memoryCache.Remove(IpPlusIdentifierKey(clientIp, normalisedIdentifier));
    }
}