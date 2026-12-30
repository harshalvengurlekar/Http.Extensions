namespace Http.Extensions.Common;

internal static class ExceptionMessages
{
    public const string AuthorizationHeaderMissing = "The request has no Authorization header.";
    public const string NotBearerScheme = "The Authorization header does not use the Bearer scheme.";
    public const string EmptyBearerToken = "The Bearer token is empty.";
    public const string BearerTokenNotFound = "No Bearer token was found.";
    public const string DeviceTypeNotDetected =
        "The request has no User-Agent or Client Hint headers, so the device type can't be detected.";

    public static string HeaderNotFound(string name) => $"Header '{name}' was not found.";

    public static string CookieNotFound(string name) => $"Cookie '{name}' was not found.";

    public static string QueryParameterNotFound(string name) => $"Query parameter '{name}' was not found.";

    public static string ValueConversionFailed(string source, string? value, Type targetType) =>
        $"Could not convert {source} value '{value}' to {targetType}.";

    public static string InvalidClientIpAddress(IReadOnlyDictionary<string, string> invalidValues) =>
        $"No client IP header holds a valid IP address: {string.Join(", ", invalidValues.Select(header => $"{header.Key} '{header.Value}'"))}.";

    public static string ClientIpAddressNotFound(IReadOnlyList<string> checkedHeaders) =>
        checkedHeaders.Count == 0
            ? "The connection has no remote IP address, and no client IP headers are configured."
            : $"The connection has no remote IP address, and these headers are not present: {string.Join(", ", checkedHeaders)}.";

    public static string ResponseAlreadyStarted(string operation) =>
        $"Cannot perform {operation} because the response has already started.";
}
