using Http.Extensions.Common;

namespace Http.Extensions.Exceptions;

/// <summary>Thrown when client IP headers are present, but none holds a valid IP address.</summary>
/// <remarks>The message contains the values as they were received.</remarks>
/// <example>
/// <code>
/// catch (InvalidClientIpAddressException exception) { Log(exception.InvalidValues); }
/// </code>
/// </example>
public sealed class InvalidClientIpAddressException : HttpExtensionsException
{
    /// <summary>Creates the exception.</summary>
    /// <param name="invalidValues">The names of the headers that are present, with their invalid values.</param>
    public InvalidClientIpAddressException(IReadOnlyDictionary<string, string> invalidValues)
        : base(ExceptionMessages.InvalidClientIpAddress(invalidValues))
    {
        InvalidValues = invalidValues;
    }

    /// <summary>The names of the headers that are present, with their invalid values.</summary>
    public IReadOnlyDictionary<string, string> InvalidValues { get; }
}
