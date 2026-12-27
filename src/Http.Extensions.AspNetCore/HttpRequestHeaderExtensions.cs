using System.Diagnostics.CodeAnalysis;
using Http.Extensions.Exceptions;
using Microsoft.AspNetCore.Http;

namespace Http.Extensions.AspNetCore;

/// <summary>Header readers for <see cref="HttpRequest"/>.</summary>
public static class HttpRequestHeaderExtensions
{
    /// <summary>Returns the first value of a header. The name is case-insensitive.</summary>
    /// <remarks>
    /// For repeated header lines this is the first line's value. A comma list sent in one line is not split.
    /// A header that is present but empty returns an empty string.
    /// </remarks>
    /// <param name="request">The request to read.</param>
    /// <param name="name">The header name.</param>
    /// <returns>The first value.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="request"/> or <paramref name="name"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="name"/> is empty or whitespace.</exception>
    /// <exception cref="HeaderNotFoundException">The header is not present.</exception>
    /// <example>
    /// <code>
    /// var tenantId = request.GetHeader("X-Tenant-Id");
    /// </code>
    /// </example>
    public static string GetHeader(this HttpRequest request, string name) =>
        request.TryGetHeader(name, out var value) ? value : throw new HeaderNotFoundException(name);

    /// <summary>Gets the first value of a header, if it is present. The name is case-insensitive.</summary>
    /// <param name="request">The request to read.</param>
    /// <param name="name">The header name.</param>
    /// <param name="value">The first value, which may be empty; null if the header is not present.</param>
    /// <returns>True if the header is present.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="request"/> or <paramref name="name"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="name"/> is empty or whitespace.</exception>
    /// <example>
    /// <code>
    /// if (request.TryGetHeader("X-Tenant-Id", out var tenantId)) { Use(tenantId); }
    /// </code>
    /// </example>
    public static bool TryGetHeader(this HttpRequest request, string name, [NotNullWhen(true)] out string? value)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        if (request.Headers.TryGetValue(name, out var values) && values.Count > 0)
        {
            value = values[0] ?? string.Empty;
            return true;
        }

        value = null;
        return false;
    }
}
