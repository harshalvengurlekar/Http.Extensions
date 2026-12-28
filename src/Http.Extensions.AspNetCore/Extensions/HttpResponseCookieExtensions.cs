using System.Runtime.CompilerServices;
using Http.Extensions.Exceptions;
using Microsoft.AspNetCore.Http;

namespace Http.Extensions.AspNetCore;

/// <summary>Cookie writers for <see cref="HttpResponse"/>.</summary>
/// <remarks>
/// The defaults come from <see cref="HttpExtensionsOptions.Cookies"/>: <c>HttpOnly</c>, <c>Secure</c>,
/// <c>SameSite=Lax</c> and <c>Path=/</c> unless configured otherwise.
/// They don't apply when <see cref="CookieOptions"/> are passed in.
/// </remarks>
public static class HttpResponseCookieExtensions
{
    /// <summary>
    /// Sets a session cookie, which has no expiry, using the configured defaults. The value is URL-encoded.
    /// </summary>
    /// <remarks>
    /// The browser deletes it when the browser session ends, though session restore can keep it for longer.
    /// It is unrelated to ASP.NET Core session state (<c>HttpContext.Session</c>).
    /// The cookie isn't marked essential, so a cookie-consent policy can suppress it.
    /// </remarks>
    /// <param name="response">The response to change.</param>
    /// <param name="key">The cookie name.</param>
    /// <param name="value">The value, which may be empty.</param>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="key"/> is not a valid cookie name.</exception>
    /// <exception cref="ResponseAlreadyStartedException">The response has already started.</exception>
    /// <example>
    /// <code>
    /// response.SetSessionCookie("theme", "dark");
    /// </code>
    /// </example>
    public static void SetSessionCookie(this HttpResponse response, string key, string value) =>
        ResponseCookieWriter.WriteSession(response, key, value);

    /// <summary>Sets a cookie that expires, using the configured defaults. The value is URL-encoded.</summary>
    /// <remarks>
    /// Max-Age is in whole seconds, so fractions are cut: 1.9 seconds is sent as 1 second.
    /// The cookie isn't marked essential, so a cookie-consent policy can suppress it.
    /// </remarks>
    /// <param name="response">The response to change.</param>
    /// <param name="key">The cookie name.</param>
    /// <param name="value">The value, which may be empty.</param>
    /// <param name="expiresIn">How long the cookie lives.</param>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="key"/> is not a valid cookie name.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="expiresIn"/> is less than one second.</exception>
    /// <exception cref="ResponseAlreadyStartedException">The response has already started.</exception>
    /// <example>
    /// <code>
    /// response.SetCookie("theme", "dark", TimeSpan.FromDays(30));
    /// </code>
    /// </example>
    public static void SetCookie(this HttpResponse response, string key, string value, TimeSpan expiresIn) =>
        ResponseCookieWriter.WriteExpiring(response, key, value, expiresIn);

    /// <summary>Sets a cookie using exactly the options given. The value is URL-encoded.</summary>
    /// <remarks>
    /// <para>
    /// The configured defaults are not applied, and the options are neither changed nor adjusted. A new
    /// <see cref="CookieOptions"/> has <c>Path=/</c> but is not <c>HttpOnly</c> or <c>Secure</c> and has no SameSite,
    /// so set those where you need them.
    /// </para>
    /// <para>
    /// <see cref="DeleteCookie"/> uses the configured defaults. To delete a cookie that was set with another path or
    /// domain, call <c>response.Cookies.Delete(key, options)</c> with the same options.
    /// </para>
    /// </remarks>
    /// <param name="response">The response to change.</param>
    /// <param name="key">The cookie name.</param>
    /// <param name="value">The value, which may be empty.</param>
    /// <param name="options">All the attributes of the cookie.</param>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="key"/> is not a valid cookie name.</exception>
    /// <exception cref="ResponseAlreadyStartedException">The response has already started.</exception>
    /// <example>
    /// <code>
    /// response.SetCookie("theme", "dark", new() { Secure = true, HttpOnly = true, SameSite = SameSiteMode.Strict });
    /// </code>
    /// </example>
    // Without the priority, passing new() { ... } is ambiguous with the TimeSpan overload.
    [OverloadResolutionPriority(1)]
    public static void SetCookie(this HttpResponse response, string key, string value, CookieOptions options) =>
        ResponseCookieWriter.WriteWithOptions(response, key, value, options);

    /// <summary>Deletes a cookie, using the configured defaults.</summary>
    /// <remarks>
    /// A cookie that was set with another path or domain is not deleted. Like ASP.NET Core, this also discards a
    /// cookie of the same name, in any casing, that was set earlier in the same response.
    /// </remarks>
    /// <param name="response">The response to change.</param>
    /// <param name="key">The cookie name.</param>
    /// <exception cref="ArgumentNullException"><paramref name="response"/> or <paramref name="key"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="key"/> is not a valid cookie name.</exception>
    /// <exception cref="ResponseAlreadyStartedException">The response has already started.</exception>
    /// <example>
    /// <code>
    /// response.DeleteCookie("theme");
    /// </code>
    /// </example>
    public static void DeleteCookie(this HttpResponse response, string key) =>
        ResponseCookieWriter.Delete(response, key);
}
