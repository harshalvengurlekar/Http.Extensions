using System.Buffers;
using Http.Extensions.Common;
using Http.Extensions.Exceptions;
using Microsoft.AspNetCore.Http;

namespace Http.Extensions.AspNetCore.HeaderForwarding;

/// <summary>Checks the rules when the app starts, so that mistakes are found before the first request.</summary>
/// <remarks>Route templates are checked by <see cref="RouteTemplateMatcher"/>, which reads them.</remarks>
internal static class HeaderForwardingValidator
{
    // All characters that HTTP allows in a header name
    private static readonly SearchValues<char> HeaderNameCharacters = SearchValues.Create(
        "!#$%&'*+-.0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ^_`abcdefghijklmnopqrstuvwxyz|~");

    // These describe the incoming connection and body. On another request, they would break it.
    private static readonly HashSet<string> ConnectionHeaders = new(StringComparer.OrdinalIgnoreCase)
    {
        "Connection", "Content-Length", "Keep-Alive", "Proxy-Connection", "TE", "Trailer", "Transfer-Encoding", "Upgrade",
    };

    /// <exception cref="HeaderForwardingConfigurationException">There is a mistake in the setup.</exception>
    public static void Validate(
        HeaderForwardingOptions options,
        IEnumerable<HeaderForwardingClient> clients,
        IEnumerable<Endpoint> endpoints,
        bool isBeforeRouting)
    {
        var endpointRules = endpoints
            .SelectMany(endpoint => endpoint.Metadata.GetOrderedMetadata<HeaderForwardingRule>())
            .ToList();

        // Before routing, the endpoint of a request isn't known yet, so its rules would be ignored.
        if (isBeforeRouting && endpointRules.Count > 0)
        {
            throw new HeaderForwardingConfigurationException(ExceptionMessages.HeaderForwardingBeforeRouting);
        }

        var clientNames = clients.Select(client => client.Name).ToList();

        foreach (var rule in options.Rules.Concat(endpointRules))
        {
            foreach (var headerName in rule.HeaderNames)
            {
                ValidateHeaderName(headerName);
            }

            ValidateClient(rule.ClientName, clientNames);
        }
    }

    private static void ValidateHeaderName(string name)
    {
        if (string.IsNullOrEmpty(name) || name.AsSpan().ContainsAnyExcept(HeaderNameCharacters))
        {
            throw new HeaderForwardingConfigurationException(ExceptionMessages.InvalidForwardedHeaderName(name));
        }

        if (ConnectionHeaders.Contains(name))
        {
            throw new HeaderForwardingConfigurationException(ExceptionMessages.ConnectionHeaderForwarded(name));
        }
    }

    private static void ValidateClient(string? clientName, List<string?> clientNames)
    {
        var isForAllClients = clientName is null;
        var isOnForAllClients = clientNames.Contains(null); // AddHeaderForwarding() in ConfigureHttpClientDefaults

        if (!isForAllClients && !isOnForAllClients && !clientNames.Contains(clientName))
        {
            throw new HeaderForwardingConfigurationException(ExceptionMessages.HeaderForwardingClientMissing(clientName!));
        }
    }
}
