using System.Diagnostics.CodeAnalysis;
using System.Net;
using Http.Extensions.Common;
using Http.Extensions.Exceptions;
using Microsoft.AspNetCore.Http;

namespace Http.Extensions.AspNetCore;

// Does the work behind HttpRequestClientIpExtensions, which holds the public API and its XML docs.
internal static class ClientIpAddressResolver
{
    public static IPAddress Resolve(HttpRequest request)
    {
        if (TryResolve(request, out var ipAddress, out var headers, out var invalidValues))
        {
            return ipAddress;
        }

        throw invalidValues is null
            ? new ClientIpAddressNotFoundException(headers)
            : new InvalidClientIpAddressException(invalidValues);
    }

    public static bool TryResolve(HttpRequest request, [NotNullWhen(true)] out IPAddress? ipAddress) =>
        TryResolve(request, out ipAddress, out _, out _);

    // invalidValues holds the headers that are present without a valid IP address, or is null if there are none.
    private static bool TryResolve(
        HttpRequest request,
        [NotNullWhen(true)] out IPAddress? ipAddress,
        out string[] headers,
        out Dictionary<string, string>? invalidValues)
    {
        ArgumentNullException.ThrowIfNull(request);

        headers = request.HttpContext.GetHttpExtensionsOptions().ClientIp.Headers;
        invalidValues = null;

        foreach (var header in headers)
        {
            if (!request.TryGetHeader(header, out var value))
            {
                continue;
            }

            // X-Forwarded-For is a list that starts with the client, followed by the proxies.
            if (ValueParser.TryParseIpAddress(value.Split(',')[0].Trim(), out ipAddress))
            {
                ipAddress = Normalize(ipAddress);
                return true;
            }

            invalidValues ??= new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            invalidValues[header] = value;
        }

        // A present but invalid header means there is a proxy, so the remote IP address would be the proxy's.
        var remote = invalidValues is null ? request.HttpContext.Connection.RemoteIpAddress : null;
        ipAddress = remote is null ? null : Normalize(remote);
        return ipAddress is not null;
    }

    // Servers that listen on IPv6 report IPv4 clients as ::ffff:1.2.3.4.
    private static IPAddress Normalize(IPAddress ipAddress) =>
        ipAddress.IsIPv4MappedToIPv6 ? ipAddress.MapToIPv4() : ipAddress;
}
