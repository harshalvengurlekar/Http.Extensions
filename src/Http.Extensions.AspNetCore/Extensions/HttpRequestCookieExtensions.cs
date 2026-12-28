using System.Buffers;
using System.Diagnostics.CodeAnalysis;
using Http.Extensions.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;

namespace Http.Extensions.AspNetCore;

/// <summary>Cookie readers for <see cref="HttpRequest"/>.</summary>
/// <remarks>
/// These read the Cookie header instead of <see cref="HttpRequest.Cookies"/>, which ignores the case of names and
/// drops empty cookies. As a result, changes that middleware makes to <see cref="HttpRequest.Cookies"/> are not seen.
/// </remarks>
public static class HttpRequestCookieExtensions
{
    private const string Whitespace = " \t\r\n";

    // The characters that ASP.NET Core accepts in a cookie value: visible ASCII except " , ; and \
    private static readonly SearchValues<char> ValueCharacters = SearchValues.Create(
        "!#$%&'()*+-./0123456789:<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[]^_`abcdefghijklmnopqrstuvwxyz{|}~");

    /// <summary>Returns the URL-decoded value of a cookie. The name is case-sensitive.</summary>
    /// <remarks>
    /// A cookie that is present but empty returns an empty string. If the name is repeated, the last non-empty
    /// value is returned, as in <see cref="HttpRequest.Cookies"/>. Malformed cookies count as not present.
    /// </remarks>
    /// <param name="request">The request to read.</param>
    /// <param name="key">The cookie name.</param>
    /// <returns>The value.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="request"/> or <paramref name="key"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="key"/> is empty or whitespace.</exception>
    /// <exception cref="CookieNotFoundException">The cookie is not present.</exception>
    /// <example>
    /// <code>
    /// var theme = request.GetCookie("theme");
    /// </code>
    /// </example>
    public static string GetCookie(this HttpRequest request, string key) =>
        request.TryGetCookie(key, out var value) ? value : throw new CookieNotFoundException(key);

    /// <summary>Gets the URL-decoded value of a cookie, if it is present. The name is case-sensitive.</summary>
    /// <param name="request">The request to read.</param>
    /// <param name="key">The cookie name.</param>
    /// <param name="value">The value, which may be empty; null if the cookie is not present.</param>
    /// <returns>True if the cookie is present.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="request"/> or <paramref name="key"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="key"/> is empty or whitespace.</exception>
    /// <example>
    /// <code>
    /// if (request.TryGetCookie("theme", out var theme)) { Use(theme); }
    /// </code>
    /// </example>
    public static bool TryGetCookie(this HttpRequest request, string key, [NotNullWhen(true)] out string? value)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        value = FindCookieValue(request.Headers.Cookie, key);
        return value is not null;
    }

    // Returns the last non-empty value, "" if the cookie is only present empty, or null if it isn't present.
    // Uses foreach because LINQ can't work on spans, and would allocate for every cookie in the header.
    private static string? FindCookieValue(StringValues headers, string key)
    {
        string? found = null;

        foreach (var header in headers)
        {
            var cookies = header.AsSpan();

            foreach (var range in cookies.Split(';'))
            {
                var cookie = cookies[range].Trim(Whitespace);
                var separator = cookie.IndexOf('=');

                if (separator < 0 || !cookie[..separator].SequenceEqual(key))
                {
                    continue;
                }

                var raw = cookie[(separator + 1)..];

                if (raw.IsEmpty)
                {
                    found ??= string.Empty;
                }
                else if (IsValidValue(raw))
                {
                    found = Uri.UnescapeDataString(raw);
                }
            }
        }

        return found;
    }

    private static bool IsValidValue(ReadOnlySpan<char> value)
    {
        // A value may be in double quotes. They are part of the value, as in ASP.NET Core.
        if (value.Length >= 2 && value[0] == '"' && value[^1] == '"')
        {
            value = value[1..^1];
        }

        return !value.ContainsAnyExcept(ValueCharacters);
    }
}
