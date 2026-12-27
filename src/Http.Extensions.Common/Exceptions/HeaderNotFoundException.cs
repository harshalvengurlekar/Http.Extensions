using Http.Extensions.Common;

namespace Http.Extensions.Exceptions;

/// <summary>Thrown when a header is not present.</summary>
/// <example>
/// <code>
/// catch (HeaderNotFoundException exception) { Log(exception.HeaderName); }
/// </code>
/// </example>
public sealed class HeaderNotFoundException : HttpExtensionsException
{
    /// <summary>Creates the exception.</summary>
    /// <param name="headerName">The name of the missing header.</param>
    public HeaderNotFoundException(string headerName)
        : base(ExceptionMessages.HeaderNotFound(headerName))
    {
        HeaderName = headerName;
    }

    /// <summary>The name of the missing header.</summary>
    public string HeaderName { get; }
}
