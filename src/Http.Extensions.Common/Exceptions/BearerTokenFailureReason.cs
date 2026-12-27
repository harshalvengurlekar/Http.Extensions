namespace Http.Extensions.Exceptions;

/// <summary>Why no Bearer token could be read.</summary>
/// <example>
/// <code>
/// if (exception.Reason == BearerTokenFailureReason.HeaderMissing) { Challenge(); }
/// </code>
/// </example>
public enum BearerTokenFailureReason
{
    /// <summary>There is no Authorization header.</summary>
    HeaderMissing,

    /// <summary>The Authorization header doesn't use the Bearer scheme.</summary>
    NotBearerScheme,

    /// <summary>The scheme is Bearer, but the token is empty, including a bare <c>Bearer</c>.</summary>
    EmptyToken,
}
