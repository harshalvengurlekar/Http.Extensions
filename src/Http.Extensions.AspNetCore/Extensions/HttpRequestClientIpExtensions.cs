using System.Diagnostics.CodeAnalysis;
using System.Net;
using Http.Extensions.Exceptions;
using Microsoft.AspNetCore.Http;

namespace Http.Extensions.AspNetCore;

/// <summary>Client IP address readers for <see cref="HttpRequest"/>.</summary>
/// <remarks>
/// <b>Security:</b> clients can send the headers in <see cref="ClientIpOptions.Headers"/> themselves, with any IP
/// address, unless the app is only reachable through a proxy that overwrites them. Don't base security decisions on
/// the result otherwise.
/// </remarks>
public static class HttpRequestClientIpExtensions
{
    /// <summary>Returns the client's IP address.</summary>
    /// <remarks>
    /// <para>
    /// Returns the first valid IP address in the headers listed in <see cref="ClientIpOptions.Headers"/>. If none of them
    /// is present, or none is configured (the default), returns <see cref="ConnectionInfo.RemoteIpAddress"/>, which is
    /// the proxy's address if the app is behind one.
    /// </para>
    /// <para>
    /// In a comma list, such as <c>X-Forwarded-For</c>, only the first entry is used. Ports are removed, and IPv4
    /// addresses in IPv6 form (<c>::ffff:1.2.3.4</c>) are returned as IPv4.
    /// </para>
    /// <para>
    /// <b>Security:</b> clients can send these headers themselves, with any IP address, unless the app is only reachable
    /// through a proxy that overwrites them.
    /// </para>
    /// </remarks>
    /// <param name="request">The request to read.</param>
    /// <returns>The client's IP address.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="request"/> is null.</exception>
    /// <exception cref="InvalidClientIpAddressException">
    /// Configured headers are present, but none holds a valid IP address.
    /// </exception>
    /// <exception cref="ClientIpAddressNotFoundException">
    /// No configured header is present, and the connection has no remote IP address, for example in an in-memory test server.
    /// </exception>
    /// <example>
    /// <code>
    /// var ipAddress = request.GetClientIpAddress();
    /// </code>
    /// </example>
    public static IPAddress GetClientIpAddress(this HttpRequest request) => ClientIpAddressResolver.Resolve(request);

    /// <summary>Gets the client's IP address, if there is a valid one.</summary>
    /// <remarks>
    /// The address is found as in <see cref="GetClientIpAddress(HttpRequest)"/>, with the same security warning.
    /// </remarks>
    /// <param name="request">The request to read.</param>
    /// <param name="ipAddress">The client's IP address; null if there is no valid one.</param>
    /// <returns>True if a valid IP address was found.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="request"/> is null.</exception>
    /// <example>
    /// <code>
    /// if (request.TryGetClientIpAddress(out var ipAddress)) { Use(ipAddress); }
    /// </code>
    /// </example>
    public static bool TryGetClientIpAddress(this HttpRequest request, [NotNullWhen(true)] out IPAddress? ipAddress) =>
        ClientIpAddressResolver.TryResolve(request, out ipAddress);
}
