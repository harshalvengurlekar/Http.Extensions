namespace Http.Extensions.Common;

internal static class ExceptionMessages
{
    public const string AuthorizationHeaderMissing = "The request has no Authorization header.";
    public const string NotBearerScheme = "The Authorization header does not use the Bearer scheme.";
    public const string EmptyBearerToken = "The Bearer token is empty.";
    public const string BearerTokenNotFound = "No Bearer token was found.";

    public static string HeaderNotFound(string name) => $"Header '{name}' was not found.";

    public static string CookieNotFound(string name) => $"Cookie '{name}' was not found.";

    public static string QueryParameterNotFound(string name) => $"Query parameter '{name}' was not found.";

    public static string ValueConversionFailed(string source, string? value, Type targetType) =>
        $"Could not convert {source} value '{value}' to {targetType}.";

    public static string ResponseAlreadyStarted(string operation) =>
        $"Cannot perform {operation} because the response has already started.";
}
