using Http.Extensions.Common;

namespace Http.Extensions.Exceptions;

/// <summary>Thrown when a cookie is not present.</summary>
/// <example>
/// <code>
/// catch (CookieNotFoundException exception) { Log(exception.CookieName); }
/// </code>
/// </example>
public sealed class CookieNotFoundException : HttpExtensionsException
{
    /// <summary>Creates the exception.</summary>
    /// <param name="cookieName">The name of the missing cookie.</param>
    public CookieNotFoundException(string cookieName)
        : base(ExceptionMessages.CookieNotFound(cookieName))
    {
        CookieName = cookieName;
    }

    /// <summary>The name of the missing cookie.</summary>
    public string CookieName { get; }
}
