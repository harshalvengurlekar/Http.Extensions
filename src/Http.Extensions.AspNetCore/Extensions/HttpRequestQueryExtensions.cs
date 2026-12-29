using System.Diagnostics.CodeAnalysis;
using Http.Extensions.Common;
using Http.Extensions.Exceptions;
using Microsoft.AspNetCore.Http;

namespace Http.Extensions.AspNetCore;

/// <summary>Query-string readers for <see cref="HttpRequest"/>.</summary>
public static class HttpRequestQueryExtensions
{
    /// <summary>Returns the first URL-decoded value of a query parameter. The name is case-insensitive.</summary>
    /// <remarks>A parameter that is present but empty (<c>?q=</c> or <c>?q</c>) returns an empty string.</remarks>
    /// <param name="request">The request to read.</param>
    /// <param name="key">The query parameter name.</param>
    /// <returns>The first value.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="request"/> or <paramref name="key"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="key"/> is empty or whitespace.</exception>
    /// <exception cref="QueryParameterNotFoundException">The query parameter is not present.</exception>
    /// <example>
    /// <code>
    /// var search = request.GetQueryValue("q");
    /// </code>
    /// </example>
    public static string GetQueryValue(this HttpRequest request, string key) =>
        request.TryGetQueryValue(key, out var value) ? value : throw new QueryParameterNotFoundException(key);

    /// <summary>
    /// Returns the first value of a query parameter, converted to <typeparamref name="T"/>. The name is case-insensitive.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Works with every type that implements <see cref="IParsable{TSelf}"/>, such as the numeric types,
    /// <see cref="bool"/>, <see cref="Guid"/> and the date and time types. For enums, use
    /// <see cref="GetQueryEnum{TEnum}(HttpRequest, string)"/>.
    /// </para>
    /// <para>
    /// Values are read with the invariant culture, in which a comma separates thousands: <c>1,5</c> is 15 as a
    /// <see cref="decimal"/>.
    /// </para>
    /// <para>
    /// A <see cref="DateTime"/> with an offset is converted to UTC, and one without is returned as
    /// <see cref="DateTimeKind.Unspecified"/>. A <see cref="DateTimeOffset"/> without an offset is read as UTC.
    /// </para>
    /// </remarks>
    /// <typeparam name="T">The type to convert to.</typeparam>
    /// <param name="request">The request to read.</param>
    /// <param name="key">The query parameter name.</param>
    /// <returns>The converted value.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="request"/> or <paramref name="key"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="key"/> is empty or whitespace.</exception>
    /// <exception cref="QueryParameterNotFoundException">The query parameter is not present.</exception>
    /// <exception cref="ValueConversionException">The value can't be converted to <typeparamref name="T"/>.</exception>
    /// <example>
    /// <code>
    /// var page = request.GetQueryValue&lt;int&gt;("page");
    /// </code>
    /// </example>
    public static T GetQueryValue<T>(this HttpRequest request, string key)
        where T : IParsable<T>
    {
        var text = request.GetQueryValue(key);
        return ValueParser.TryParse<T>(text, out var value) ? value : throw ConversionFailed(key, text, typeof(T));
    }

    /// <summary>Returns the first value of a query parameter as an enum. The name is case-insensitive.</summary>
    /// <remarks>
    /// The value can be the enum member's name, ignoring case, or its number. It must be defined, and comma lists are
    /// rejected.
    /// </remarks>
    /// <typeparam name="TEnum">The enum type.</typeparam>
    /// <param name="request">The request to read.</param>
    /// <param name="key">The query parameter name.</param>
    /// <returns>The enum value.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="request"/> or <paramref name="key"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="key"/> is empty or whitespace.</exception>
    /// <exception cref="QueryParameterNotFoundException">The query parameter is not present.</exception>
    /// <exception cref="ValueConversionException">The value is not defined in <typeparamref name="TEnum"/>.</exception>
    /// <example>
    /// <code>
    /// var day = request.GetQueryEnum&lt;DayOfWeek&gt;("day");
    /// </code>
    /// </example>
    public static TEnum GetQueryEnum<TEnum>(this HttpRequest request, string key)
        where TEnum : struct, Enum
    {
        var text = request.GetQueryValue(key);
        return ValueParser.TryParseEnum<TEnum>(text, out var value) ? value : throw ConversionFailed(key, text, typeof(TEnum));
    }

    /// <summary>Gets the first URL-decoded value of a query parameter, if it is present. The name is case-insensitive.</summary>
    /// <param name="request">The request to read.</param>
    /// <param name="key">The query parameter name.</param>
    /// <param name="value">The first value, which may be empty; null if the query parameter is not present.</param>
    /// <returns>True if the query parameter is present.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="request"/> or <paramref name="key"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="key"/> is empty or whitespace.</exception>
    /// <example>
    /// <code>
    /// if (request.TryGetQueryValue("q", out var search)) { Use(search); }
    /// </code>
    /// </example>
    public static bool TryGetQueryValue(this HttpRequest request, string key, [NotNullWhen(true)] out string? value)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        if (request.Query.TryGetValue(key, out var values) && values.Count > 0)
        {
            value = values[0] ?? string.Empty;
            return true;
        }

        value = null;
        return false;
    }

    /// <summary>
    /// Gets the first value of a query parameter, converted to <typeparamref name="T"/>, if it is present and can be
    /// converted. The name is case-insensitive.
    /// </summary>
    /// <remarks>Values are converted as in <see cref="GetQueryValue{T}(HttpRequest, string)"/>.</remarks>
    /// <typeparam name="T">The type to convert to.</typeparam>
    /// <param name="request">The request to read.</param>
    /// <param name="key">The query parameter name.</param>
    /// <param name="value">The converted value; the default of <typeparamref name="T"/> if there is none.</param>
    /// <returns>True if the query parameter is present and was converted.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="request"/> or <paramref name="key"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="key"/> is empty or whitespace.</exception>
    /// <example>
    /// <code>
    /// var page = request.TryGetQueryValue&lt;int&gt;("page", out var number) ? number : 1;
    /// </code>
    /// </example>
    public static bool TryGetQueryValue<T>(this HttpRequest request, string key, [MaybeNullWhen(false)] out T value)
        where T : IParsable<T>
    {
        value = default;
        return request.TryGetQueryValue(key, out string? text) && ValueParser.TryParse(text, out value);
    }

    /// <summary>
    /// Gets the first value of a query parameter as an enum, if it is present and defined. The name is case-insensitive.
    /// </summary>
    /// <remarks>Values are read as in <see cref="GetQueryEnum{TEnum}(HttpRequest, string)"/>.</remarks>
    /// <typeparam name="TEnum">The enum type.</typeparam>
    /// <param name="request">The request to read.</param>
    /// <param name="key">The query parameter name.</param>
    /// <param name="value">The enum value; the default of <typeparamref name="TEnum"/> if there is none.</param>
    /// <returns>True if the query parameter is present and its value is defined.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="request"/> or <paramref name="key"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="key"/> is empty or whitespace.</exception>
    /// <example>
    /// <code>
    /// if (request.TryGetQueryEnum&lt;DayOfWeek&gt;("day", out var day)) { Use(day); }
    /// </code>
    /// </example>
    public static bool TryGetQueryEnum<TEnum>(this HttpRequest request, string key, out TEnum value)
        where TEnum : struct, Enum
    {
        value = default;
        return request.TryGetQueryValue(key, out string? text) && ValueParser.TryParseEnum(text, out value);
    }

    /// <summary>Returns all query parameters as a list of URL-decoded names and values.</summary>
    /// <remarks>
    /// A repeated parameter has one entry per value, next to each other. Names that differ only in case count as
    /// repeated, and are all returned with the same casing. A parameter that is present but empty has an empty string as its value.
    /// </remarks>
    /// <param name="request">The request to read.</param>
    /// <returns>The query parameters; an empty list if there are none.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="request"/> is null.</exception>
    /// <example>
    /// <code>
    /// foreach (var (key, value) in request.GetAllQueryValues()) { Use(key, value); }
    /// </code>
    /// </example>
    public static IReadOnlyList<KeyValuePair<string, string>> GetAllQueryValues(this HttpRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        return request.Query
            .SelectMany(
                parameter => parameter.Value,
                (parameter, value) => KeyValuePair.Create(parameter.Key, value ?? string.Empty))
            .ToList();
    }

    private static ValueConversionException ConversionFailed(string key, string text, Type targetType) =>
        new($"query parameter '{key}'", text, targetType);
}
