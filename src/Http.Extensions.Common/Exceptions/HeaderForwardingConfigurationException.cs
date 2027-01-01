namespace Http.Extensions.Exceptions;

/// <summary>Thrown when header forwarding is set up incorrectly, usually when the app starts.</summary>
/// <example>
/// <code>
/// catch (HeaderForwardingConfigurationException exception) { Log(exception.Message); }
/// </code>
/// </example>
public sealed class HeaderForwardingConfigurationException : HttpExtensionsException
{
    /// <summary>Creates the exception.</summary>
    /// <param name="message">The error message.</param>
    /// <param name="innerException">The cause, if there is one.</param>
    public HeaderForwardingConfigurationException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}
