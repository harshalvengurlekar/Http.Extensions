using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Net;
using System.Net.Sockets;

namespace Http.Extensions.Common;

/// <summary>Parses text from requests and responses, with the invariant culture.</summary>
internal static class ValueParser
{
    /// <summary>Parses text as any type that implements <see cref="IParsable{TSelf}"/>.</summary>
    public static bool TryParse<T>(string text, [MaybeNullWhen(false)] out T value)
        where T : IParsable<T>
    {
        // With .NET's default styles, the results of these two depend on the server's time zone.
        if (typeof(T) == typeof(DateTime))
        {
            var parsed = DateTime.TryParse(
                text, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out var date);
            value = (T)(object)date;
            return parsed;
        }

        if (typeof(T) == typeof(DateTimeOffset))
        {
            var parsed = DateTimeOffset.TryParse(
                text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var date);
            value = (T)(object)date;
            return parsed;
        }

        return T.TryParse(text, CultureInfo.InvariantCulture, out value);
    }

    /// <summary>Parses the name, ignoring case, or the number of a defined enum value.</summary>
    public static bool TryParseEnum<TEnum>(string text, out TEnum value)
        where TEnum : struct, Enum
    {
        // Enum.TryParse combines comma lists, even without [Flags]: "Monday,Tuesday" is Wednesday (1 | 2).
        if (!text.Contains(',') && Enum.TryParse(text, ignoreCase: true, out value) && Enum.IsDefined(value))
        {
            return true;
        }

        value = default;
        return false;
    }

    /// <summary>Parses an IPv4 or IPv6 address, and ignores a port after it.</summary>
    public static bool TryParseIpAddress(string text, [NotNullWhen(true)] out IPAddress? value)
    {
        value = IPEndPoint.TryParse(text, out var endpoint) ? endpoint.Address : null;

        // .NET also reads short, octal and hex IPv4 forms: "1" is 0.0.0.1 and "010.0.0.1" is 8.0.0.1.
        if (value?.AddressFamily == AddressFamily.InterNetwork && text.Split(':')[0] != value.ToString())
        {
            value = null;
        }

        return value is not null;
    }
}
