using Http.Extensions.Common;

namespace Http.Extensions.Exceptions;

/// <summary>Thrown when a response can't be changed because it has already started.</summary>
/// <example>
/// <code>
/// catch (ResponseAlreadyStartedException exception) { Log(exception.Operation); }
/// </code>
/// </example>
public sealed class ResponseAlreadyStartedException : HttpExtensionsException
{
    /// <summary>Creates the exception.</summary>
    /// <param name="operation">The operation that failed, for example <c>SetCookie('session')</c>.</param>
    public ResponseAlreadyStartedException(string operation)
        : base(ExceptionMessages.ResponseAlreadyStarted(operation))
    {
        Operation = operation;
    }

    /// <summary>The operation that failed.</summary>
    public string Operation { get; }
}
