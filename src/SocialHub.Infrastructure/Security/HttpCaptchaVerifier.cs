using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.Http;
using SocialHub.Application.Abstractions.Security;
using System.Text.Json.Serialization;
using System.Net.Http.Json;
using System.Text.Json;


namespace SocialHub.Infrastructure.Security;


public sealed class HttpCaptchaVerifier : ICaptchaVerifier
{
    private readonly CaptchaOptions _options;
    private readonly HttpClient _httpClient;
    private readonly ILogger<HttpCaptchaVerifier> _logger;

    public HttpCaptchaVerifier(
        HttpClient httpClient,
        IOptions<CaptchaOptions> options,
        ILogger<HttpCaptchaVerifier> logger)
    {
        _options = options.Value;
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<CaptchaVerificationOutcome> VerifyAsync(
        string? token,
        string? clientIp,
        CancellationToken cancellationToken = default)
    {

        if (string.IsNullOrWhiteSpace(token))
        {

            return CaptchaVerificationOutcome.Invalid;
        }

        var formValues = new Dictionary<string, string>
        {
            ["secret"] = _options.SecretKey,
            ["response"] = token.Trim()
        };

        if (!string.IsNullOrWhiteSpace(clientIp))
        {
            formValues["remoteip"] = clientIp.Trim();
        }

        using var content = new FormUrlEncodedContent(formValues);

        try
        {
            using var response = await _httpClient.PostAsync(_options.VerifyUrl, content, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("CAPTCHA provider returned non-success status code: {StatusCode}", (int)response.StatusCode);
                return CaptchaVerificationOutcome.ProviderUnavailable;
            }

            var result = await response.Content.ReadFromJsonAsync<CaptchaSiteVerifyResponse>(
            cancellationToken: cancellationToken);

            if (result is null)
            {
                _logger.LogWarning("CAPTCHA provider returned an empty or null JSON payload.");
                return CaptchaVerificationOutcome.ProviderUnavailable;
            }

            if (result.Success)
            {
                if (!string.Equals(
                        result.Hostname?.Trim(),
                        _options.ExpectedHostname.Trim(),
                        StringComparison.OrdinalIgnoreCase))
                {
                    _logger.LogWarning(
                        "CAPTCHA hostname mismatch. Expected: {ExpectedHostname}, Received: {ReceivedHostname}",
                        _options.ExpectedHostname,
                        result.Hostname ?? "null");
                    return CaptchaVerificationOutcome.Invalid;
                }

                return CaptchaVerificationOutcome.Success;

            }
            var errorCodes = result.ErrorCodes is { Length: > 0 } ? string.Join(", ", result.ErrorCodes) : "none";
            _logger.LogWarning("CAPTCHA verification failed with error codes: {ErrorCodes}", errorCodes);
            return CaptchaVerificationOutcome.Invalid;

        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException or NotSupportedException)
        {
            _logger.LogWarning(ex, "CAPTCHA provider request failed.");
            return CaptchaVerificationOutcome.ProviderUnavailable;
        }
    }

    private sealed record CaptchaSiteVerifyResponse(
        [property: JsonPropertyName("success")] bool Success,
        [property: JsonPropertyName("error-codes")] string[]? ErrorCodes,
        [property: JsonPropertyName("hostname")] string? Hostname);
}