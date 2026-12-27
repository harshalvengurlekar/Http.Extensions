using Http.Extensions.Common;

namespace Http.Extensions.Exceptions;

/// <summary>Thrown when a request has no Bearer token.</summary>
/// <example>
/// <code>
/// catch (BearerTokenNotFoundException exception) { Log(exception.Reason); }
/// </code>
/// </example>
public sealed class BearerTokenNotFoundException : HttpExtensionsException
{
    /// <summary>Creates the exception.</summary>
    /// <param name="reason">Why no token could be read.</param>
    public BearerTokenNotFoundException(BearerTokenFailureReason reason)
        : base(GetMessage(reason))
    {
        Reason = reason;
    }

    /// <summary>Why no token could be read.</summary>
    public BearerTokenFailureReason Reason { get; }

    private static string GetMessage(BearerTokenFailureReason reason) => reason switch
    {
        BearerTokenFailureReason.HeaderMissing => ExceptionMessages.AuthorizationHeaderMissing,
        BearerTokenFailureReason.NotBearerScheme => ExceptionMessages.NotBearerScheme,
        BearerTokenFailureReason.EmptyToken => ExceptionMessages.EmptyBearerToken,
        _ => ExceptionMessages.BearerTokenNotFound,
    };
}
