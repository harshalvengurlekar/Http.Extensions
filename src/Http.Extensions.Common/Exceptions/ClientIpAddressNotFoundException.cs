using Http.Extensions.Common;

namespace Http.Extensions.Exceptions;

/// <summary>Thrown when neither the configured headers nor the connection have a client IP address.</summary>
/// <example>
/// <code>
/// catch (ClientIpAddressNotFoundException exception) { Log(exception.CheckedHeaders); }
/// </code>
/// </example>
public sealed class ClientIpAddressNotFoundException : HttpExtensionsException
{
    /// <summary>Creates the exception.</summary>
    /// <param name="checkedHeaders">The names of the headers that were checked, which may be none.</param>
    public ClientIpAddressNotFoundException(IReadOnlyList<string> checkedHeaders)
        : base(ExceptionMessages.ClientIpAddressNotFound(checkedHeaders))
    {
        CheckedHeaders = checkedHeaders;
    }

    /// <summary>The names of the headers that were checked, which may be none.</summary>
    public IReadOnlyList<string> CheckedHeaders { get; }
}
