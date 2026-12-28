using Http.Extensions.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Http.Extensions.AspNetCore;

// Does the work behind HttpResponseCookieExtensions, which holds the public API and its XML docs.
internal static class ResponseCookieWriter
{
    // Max-Age is in whole seconds, so anything shorter would be sent as 0, which deletes the cookie.
    private static readonly TimeSpan MinimumExpiresIn = TimeSpan.FromSeconds(1);

    public static void WriteSession(HttpResponse response, string key, string value)
    {
        ValidateTarget(response, key);
        ArgumentNullException.ThrowIfNull(value);
        ThrowIfStarted(response, key, nameof(HttpResponseCookieExtensions.SetSessionCookie));

        response.Cookies.Append(key, value, CreateDefaultOptions(response));
    }

    public static void WriteExpiring(HttpResponse response, string key, string value, TimeSpan expiresIn)
    {
        ValidateTarget(response, key);
        ArgumentNullException.ThrowIfNull(value);
        ArgumentOutOfRangeException.ThrowIfLessThan(expiresIn, MinimumExpiresIn);
        ThrowIfStarted(response, key, nameof(HttpResponseCookieExtensions.SetCookie));

        var now = DateTimeOffset.UtcNow;

        var options = CreateDefaultOptions(response);
        options.MaxAge = expiresIn;
        options.Expires = expiresIn < DateTimeOffset.MaxValue - now ? now + expiresIn : DateTimeOffset.MaxValue;

        response.Cookies.Append(key, value, options);
    }

    public static void WriteWithOptions(HttpResponse response, string key, string value, CookieOptions options)
    {
        ValidateTarget(response, key);
        ArgumentNullException.ThrowIfNull(value);
        ArgumentNullException.ThrowIfNull(options);
        ThrowIfStarted(response, key, nameof(HttpResponseCookieExtensions.SetCookie));

        response.Cookies.Append(key, value, options);
    }

    public static void Delete(HttpResponse response, string key)
    {
        ValidateTarget(response, key);
        ThrowIfStarted(response, key, nameof(HttpResponseCookieExtensions.DeleteCookie));

        // All defaults, not just Path and Domain: browsers ignore deleting a __Host- or __Secure- cookie without Secure.
        response.Cookies.Delete(key, CreateDefaultOptions(response));
    }

    private static void ValidateTarget(HttpResponse response, string key)
    {
        ArgumentNullException.ThrowIfNull(response);
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
    }

    private static void ThrowIfStarted(HttpResponse response, string key, string operation)
    {
        if (response.HasStarted)
        {
            throw new ResponseAlreadyStartedException($"{operation}('{key}')");
        }
    }

    private static CookieOptions CreateDefaultOptions(HttpResponse response)
    {
        // RequestServices is null when there is no host, for example in unit tests.
        var configured = response.HttpContext.RequestServices?.GetService<IOptions<HttpExtensionsOptions>>();
        var defaults = configured?.Value.Cookies ?? new CookieDefaultsOptions();

        return new CookieOptions
        {
            HttpOnly = defaults.HttpOnly,
            Secure = defaults.Secure,
            SameSite = defaults.SameSite,
            Path = defaults.Path,
            Domain = defaults.Domain,
        };
    }
}
