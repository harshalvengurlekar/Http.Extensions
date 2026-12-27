using System.Diagnostics.CodeAnalysis;
using Http.Extensions.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.Net.Http.Headers;

namespace Http.Extensions.AspNetCore;

/// <summary>Authorization readers for <see cref="HttpRequest"/>.</summary>
public static class HttpRequestAuthorizationExtensions
{
    private const string BearerScheme = "Bearer";
    private const string BearerPrefix = BearerScheme + " ";

    /// <summary>Returns the trimmed token from <c>Authorization: Bearer …</c>.</summary>
    /// <remarks>
    /// Doesn't validate the token; that is the authentication middleware's job.
    /// The scheme is case-insensitive. Only the first Authorization value is read.
    /// A bare <c>Bearer</c> counts as an empty token, because servers trim the space from <c>Bearer </c>.
    /// </remarks>
    /// <param name="request">The request to read.</param>
    /// <returns>The token.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="request"/> is null.</exception>
    /// <exception cref="BearerTokenNotFoundException">
    /// There is no Authorization header, the scheme isn't Bearer, or the token is empty.
    /// </exception>
    /// <example>
    /// <code>
    /// var token = request.GetBearerToken();
    /// </code>
    /// </example>
    public static string GetBearerToken(this HttpRequest request) =>
        TryRead(request, out var token, out var reason) ? token : throw new BearerTokenNotFoundException(reason);

    /// <summary>Gets the trimmed token from <c>Authorization: Bearer …</c>, if there is one.</summary>
    /// <remarks>Doesn't validate the token; that is the authentication middleware's job.</remarks>
    /// <param name="request">The request to read.</param>
    /// <param name="token">The token, or null if there is none.</param>
    /// <returns>True if a token was found.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="request"/> is null.</exception>
    /// <example>
    /// <code>
    /// if (request.TryGetBearerToken(out var token)) { Use(token); }
    /// </code>
    /// </example>
    public static bool TryGetBearerToken(this HttpRequest request, [NotNullWhen(true)] out string? token) =>
        TryRead(request, out token, out _);

    private static bool TryRead(
        HttpRequest request, [NotNullWhen(true)] out string? token, out BearerTokenFailureReason reason)
    {
        ArgumentNullException.ThrowIfNull(request);

        token = null;
        reason = default;

        if (!request.TryGetHeader(HeaderNames.Authorization, out var header))
        {
            reason = BearerTokenFailureReason.HeaderMissing;
            return false;
        }

        if (header.AsSpan().TrimEnd().Equals(BearerScheme, StringComparison.OrdinalIgnoreCase))
        {
            reason = BearerTokenFailureReason.EmptyToken;
            return false;
        }

        if (!header.StartsWith(BearerPrefix, StringComparison.OrdinalIgnoreCase))
        {
            reason = BearerTokenFailureReason.NotBearerScheme;
            return false;
        }

        token = header[BearerPrefix.Length..].Trim();
        return true;
    }
}
