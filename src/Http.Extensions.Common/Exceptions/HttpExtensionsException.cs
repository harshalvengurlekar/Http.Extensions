namespace Http.Extensions.Exceptions;

/// <summary>The base class of the exceptions thrown by Http.Extensions.</summary>
/// <example>
/// <code>
/// try { var tenant = request.GetHeader("X-Tenant-Id"); }
/// catch (HttpExtensionsException exception) { Log(exception); }
/// </code>
/// </example>
public class HttpExtensionsException : Exception
{
    /// <summary>Creates the exception.</summary>
    /// <param name="message">The error message.</param>
    public HttpExtensionsException(string message)
        : base(message)
    {
    }

    /// <summary>Creates the exception with the exception that caused it.</summary>
    /// <param name="message">The error message.</param>
    /// <param name="innerException">The cause, if there is one.</param>
    public HttpExtensionsException(string message, Exception? innerException)
        : base(message, innerException)
    {
    }
}
