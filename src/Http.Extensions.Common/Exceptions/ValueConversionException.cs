using Http.Extensions.Common;

namespace Http.Extensions.Exceptions;

/// <summary>Thrown when a value is present but can't be converted to the requested type.</summary>
/// <remarks>The message contains the value as it was received.</remarks>
/// <example>
/// <code>
/// catch (ValueConversionException exception) { Log(exception.ValueSource, exception.TargetType); }
/// </code>
/// </example>
public sealed class ValueConversionException : HttpExtensionsException
{
    /// <summary>Creates the exception.</summary>
    /// <param name="valueSource">Where the value came from, for example <c>query parameter 'page'</c>.</param>
    /// <param name="value">The value that can't be converted.</param>
    /// <param name="targetType">The requested type.</param>
    /// <param name="innerException">The cause, if there is one.</param>
    public ValueConversionException(
        string valueSource,
        string? value,
        Type targetType,
        Exception? innerException = null)
        : base(ExceptionMessages.ValueConversionFailed(valueSource, value, targetType), innerException)
    {
        ValueSource = valueSource;
        Value = value;
        TargetType = targetType;
    }

    /// <summary>Where the value came from, for example <c>query parameter 'page'</c>.</summary>
    public string ValueSource { get; }

    /// <summary>The value that can't be converted.</summary>
    public string? Value { get; }

    /// <summary>The requested type.</summary>
    public Type TargetType { get; }
}
