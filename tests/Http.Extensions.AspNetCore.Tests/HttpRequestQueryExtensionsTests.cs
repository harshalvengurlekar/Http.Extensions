using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Http.Extensions.Exceptions;
using Microsoft.AspNetCore.Http;

namespace Http.Extensions.AspNetCore.Tests;

public class HttpRequestQueryExtensionsTests
{
    private HttpRequest _request = null!;

    [SetUp]
    public void SetUp() => _request = new DefaultHttpContext().Request;

    [TestCase("?q=shoes", "shoes")]
    [TestCase("?q=", "")]
    [TestCase("?q", "")]
    [TestCase("?q=a,b", "a,b")]
    [TestCase("?q=red+shoes%20%26%20Zo%C3%AB", "red shoes & Zoë")]
    [TestCase("?Q=shoes", "shoes")]
    [TestCase("?q=first&q=second", "first")]
    [TestCase("?q=&q=second", "")]
    public void All_methods_return_the_first_decoded_value(string query, string expected)
    {
        _request.QueryString = new QueryString(query);

        Assert.That(_request.GetQueryValue("q"), Is.EqualTo(expected));
        Assert.That(_request.GetQueryValue<string>("q"), Is.EqualTo(expected));
        Assert.That(_request.TryGetQueryValue("q", out var value), Is.True);
        Assert.That(value, Is.EqualTo(expected));
        Assert.That(_request.TryGetQueryValue<string>("q", out var typed), Is.True);
        Assert.That(typed, Is.EqualTo(expected));
    }

    private static IEnumerable<TestCaseData> SupportedValues()
    {
        yield return Case<byte>("255", 255);
        yield return Case<sbyte>("-128", -128);
        yield return Case<short>("-5", -5);
        yield return Case<ushort>("5", 5);
        yield return Case("-42", -42);
        yield return Case("42", 42u);
        yield return Case("9223372036854775807", long.MaxValue);
        yield return Case("18446744073709551615", ulong.MaxValue);
        yield return Case<nint>("7", 7);
        yield return Case<nuint>("7", 7);
        yield return Case("1.5", 1.5f);
        yield return Case("1.5", 1.5d);
        yield return Case("1.5", 1.5m);
        yield return Case("TRUE", true);
        yield return Case("false", false);
        yield return Case("x", 'x');
        yield return Case("0f8fad5b-d9cb-469f-a165-70867728950e", new Guid("0f8fad5b-d9cb-469f-a165-70867728950e"));
        yield return Case("2026-01-02", new DateOnly(2026, 1, 2));
        yield return Case("10:30", new TimeOnly(10, 30));
        yield return Case("01:30:00", TimeSpan.FromMinutes(90));
        yield return Case("sku-7", new Sku(7));
        yield return Case("acme", new Tenant("acme"));

        static TestCaseData Case<T>(string text, T expected) =>
            new TestCaseData(text, expected) { TypeArgs = [typeof(T)] }
                .SetArgDisplayNames(typeof(T).ToString(), text);
    }

    [TestCaseSource(nameof(SupportedValues))]
    public void Both_typed_methods_convert_supported_types<T>(string text, T expected)
        where T : IParsable<T>
    {
        SetValue(text);

        Assert.That(_request.GetQueryValue<T>("key"), Is.EqualTo(expected));
        Assert.That(_request.TryGetQueryValue<T>("key", out var value), Is.True);
        Assert.That(value, Is.EqualTo(expected));
    }

    [TestCase("2026-01-02T10:00:00Z", 10, DateTimeKind.Utc)]
    [TestCase("2026-01-02T10:00:00+02:00", 8, DateTimeKind.Utc)]
    [TestCase("2026-01-02T10:00:00", 10, DateTimeKind.Unspecified)]
    public void DateTime_does_not_depend_on_the_server_time_zone(string text, int hour, DateTimeKind kind)
    {
        SetValue(text);

        var value = _request.GetQueryValue<DateTime>("key");

        Assert.That(value, Is.EqualTo(new DateTime(2026, 1, 2, hour, 0, 0)));
        Assert.That(value.Kind, Is.EqualTo(kind));
    }

    [TestCase("2026-01-02T10:00:00Z", 0)]
    [TestCase("2026-01-02T10:00:00+02:00", 2)]
    [TestCase("2026-01-02T10:00:00", 0)]
    public void DateTimeOffset_keeps_its_offset_or_is_read_as_utc(string text, int offset)
    {
        SetValue(text);

        var value = _request.GetQueryValue<DateTimeOffset>("key");

        Assert.That(value.DateTime, Is.EqualTo(new DateTime(2026, 1, 2, 10, 0, 0)));
        Assert.That(value.Offset, Is.EqualTo(TimeSpan.FromHours(offset)));
    }

    [Test]
    [SetCulture("de-DE")]
    public void Conversion_ignores_the_current_culture()
    {
        SetValue("1.5");
        Assert.That(_request.GetQueryValue<decimal>("key"), Is.EqualTo(1.5m));

        SetValue("02/01/2026");
        Assert.That(_request.GetQueryValue<DateTime>("key"), Is.EqualTo(new DateTime(2026, 2, 1)));
    }

    [TestCase("abc", TypeArgs = [typeof(int)])]
    [TestCase("", TypeArgs = [typeof(int)])]
    [TestCase("1.5", TypeArgs = [typeof(int)])]
    [TestCase("2147483648", TypeArgs = [typeof(int)])]
    [TestCase("-1", TypeArgs = [typeof(uint)])]
    [TestCase("1", TypeArgs = [typeof(bool)])]
    [TestCase("ab", TypeArgs = [typeof(char)])]
    [TestCase("abc", TypeArgs = [typeof(Guid)])]
    [TestCase("2026-02-30", TypeArgs = [typeof(DateTime)])]
    [TestCase("abc", TypeArgs = [typeof(DateTimeOffset)])]
    [TestCase("7", TypeArgs = [typeof(Sku)])]
    [TestCase("", TypeArgs = [typeof(Tenant)])]
    public void Unconvertible_value_throws_or_returns_false<T>(string text)
        where T : IParsable<T>
    {
        SetValue(text);

        var exception = Assert.Throws<ValueConversionException>(() => _request.GetQueryValue<T>("key"))!;

        Assert.That(exception.ValueSource, Is.EqualTo("query parameter 'key'"));
        Assert.That(exception.Value, Is.EqualTo(text));
        Assert.That(exception.TargetType, Is.EqualTo(typeof(T)));
        Assert.That(_request.TryGetQueryValue<T>("key", out var value), Is.False);
        Assert.That(value, Is.EqualTo(default(T)));
    }

    [TestCase("Friday")]
    [TestCase("friday")]
    [TestCase("5")]
    public void Both_enum_methods_accept_names_and_numbers(string text)
    {
        SetValue(text);

        Assert.That(_request.GetQueryEnum<DayOfWeek>("key"), Is.EqualTo(DayOfWeek.Friday));
        Assert.That(_request.TryGetQueryEnum<DayOfWeek>("key", out var value), Is.True);
        Assert.That(value, Is.EqualTo(DayOfWeek.Friday));
    }

    [TestCase("Someday")]
    [TestCase("7")]
    [TestCase("")]
    [TestCase("Monday,Tuesday")]
    public void Undefined_enum_value_throws_or_returns_false(string text)
    {
        SetValue(text);

        var exception = Assert.Throws<ValueConversionException>(() => _request.GetQueryEnum<DayOfWeek>("key"))!;

        Assert.That(exception.ValueSource, Is.EqualTo("query parameter 'key'"));
        Assert.That(exception.Value, Is.EqualTo(text));
        Assert.That(exception.TargetType, Is.EqualTo(typeof(DayOfWeek)));
        Assert.That(_request.TryGetQueryEnum<DayOfWeek>("key", out var value), Is.False);
        Assert.That(value, Is.EqualTo(default(DayOfWeek)));
    }

    [Test]
    public void Conversion_failure_has_a_clear_message()
    {
        _request.QueryString = new QueryString("?page=abc");

        var exception = Assert.Throws<ValueConversionException>(() => _request.GetQueryValue<int>("page"))!;

        Assert.That(exception, Is.InstanceOf<HttpExtensionsException>());
        Assert.That(
            exception.Message,
            Is.EqualTo("Could not convert query parameter 'page' value 'abc' to System.Int32."));
    }

    [Test]
    public void Only_the_first_repeated_value_is_converted()
    {
        _request.QueryString = new QueryString("?id=abc&id=2");

        Assert.That(_request.TryGetQueryValue<int>("id", out _), Is.False);
    }

    [Test]
    public void Get_methods_throw_when_missing()
    {
        var exception = Assert.Throws<QueryParameterNotFoundException>(() => _request.GetQueryValue("page"))!;

        Assert.That(exception, Is.InstanceOf<HttpExtensionsException>());
        Assert.That(exception.ParameterName, Is.EqualTo("page"));
        Assert.That(exception.Message, Is.EqualTo("Query parameter 'page' was not found."));
        Assert.Throws<QueryParameterNotFoundException>(() => _request.GetQueryValue<int>("page"));
        Assert.Throws<QueryParameterNotFoundException>(() => _request.GetQueryEnum<DayOfWeek>("page"));
    }

    [Test]
    public void Try_methods_return_false_when_missing()
    {
        Assert.That(_request.TryGetQueryValue("page", out var text), Is.False);
        Assert.That(text, Is.Null);
        Assert.That(_request.TryGetQueryValue<int>("page", out var number), Is.False);
        Assert.That(number, Is.Zero);
        Assert.That(_request.TryGetQueryEnum<DayOfWeek>("page", out var day), Is.False);
        Assert.That(day, Is.EqualTo(default(DayOfWeek)));
    }

    [TestCase("", "")]
    [TestCase("?", "")]
    [TestCase("?page=2&q=shoes", "page=2|q=shoes")]
    [TestCase("?q=&flag", "q=|flag=")]
    [TestCase("?first+name=Zo%C3%AB%20%26%20co", "first name=Zoë & co")]
    [TestCase("?id=1&q=shoes&id=2", "id=1|id=2|q=shoes")]
    [TestCase("?id=1&ID=2", "ID=1|ID=2")]
    [TestCase("?ids=1,2", "ids=1,2")]
    public void GetAllQueryValues_returns_every_name_and_value(string query, string expected)
    {
        _request.QueryString = new QueryString(query);

        var values = _request.GetAllQueryValues();

        Assert.That(string.Join('|', values.Select(pair => $"{pair.Key}={pair.Value}")), Is.EqualTo(expected));
    }

    [Test]
    public void Null_request_throws_from_all_methods()
    {
        HttpRequest request = null!;

        Assert.Throws<ArgumentNullException>(() => request.GetAllQueryValues());
        Assert.Throws<ArgumentNullException>(() => request.GetQueryValue("key"));
        Assert.Throws<ArgumentNullException>(() => request.GetQueryValue<int>("key"));
        Assert.Throws<ArgumentNullException>(() => request.GetQueryEnum<DayOfWeek>("key"));
        Assert.Throws<ArgumentNullException>(() => request.TryGetQueryValue("key", out _));
        Assert.Throws<ArgumentNullException>(() => request.TryGetQueryValue<int>("key", out _));
        Assert.Throws<ArgumentNullException>(() => request.TryGetQueryEnum<DayOfWeek>("key", out _));
    }

    [Test]
    public void Null_key_throws_from_all_methods()
    {
        Assert.Throws<ArgumentNullException>(() => _request.GetQueryValue(null!));
        Assert.Throws<ArgumentNullException>(() => _request.GetQueryValue<int>(null!));
        Assert.Throws<ArgumentNullException>(() => _request.GetQueryEnum<DayOfWeek>(null!));
        Assert.Throws<ArgumentNullException>(() => _request.TryGetQueryValue(null!, out _));
        Assert.Throws<ArgumentNullException>(() => _request.TryGetQueryValue<int>(null!, out _));
        Assert.Throws<ArgumentNullException>(() => _request.TryGetQueryEnum<DayOfWeek>(null!, out _));
    }

    [TestCase("")]
    [TestCase(" ")]
    [TestCase("\t")]
    public void Blank_key_throws_from_all_methods(string key)
    {
        Assert.Throws<ArgumentException>(() => _request.GetQueryValue(key));
        Assert.Throws<ArgumentException>(() => _request.GetQueryValue<int>(key));
        Assert.Throws<ArgumentException>(() => _request.GetQueryEnum<DayOfWeek>(key));
        Assert.Throws<ArgumentException>(() => _request.TryGetQueryValue(key, out _));
        Assert.Throws<ArgumentException>(() => _request.TryGetQueryValue<int>(key, out _));
        Assert.Throws<ArgumentException>(() => _request.TryGetQueryEnum<DayOfWeek>(key, out _));
    }

    private void SetValue(string text) => _request.QueryString = QueryString.Create("key", text);

    // Implements the interface explicitly
    public readonly record struct Sku(int Number) : IParsable<Sku>
    {
        static Sku IParsable<Sku>.Parse(string s, IFormatProvider? provider) => throw new NotImplementedException();

        static bool IParsable<Sku>.TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out Sku result)
        {
            result = default;

            if (s is null || !s.StartsWith("sku-", StringComparison.Ordinal)
                || !int.TryParse(s.AsSpan(4), NumberStyles.None, provider, out var number))
            {
                return false;
            }

            result = new Sku(number);
            return true;
        }
    }

    public sealed record Tenant(string Name) : IParsable<Tenant>
    {
        public static Tenant Parse(string s, IFormatProvider? provider) => throw new NotImplementedException();

        public static bool TryParse(
            [NotNullWhen(true)] string? s,
            IFormatProvider? provider,
            [MaybeNullWhen(false)] out Tenant result)
        {
            result = string.IsNullOrEmpty(s) ? null : new Tenant(s);
            return result is not null;
        }
    }
}
