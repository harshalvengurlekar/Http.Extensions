using Http.Extensions.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Net.Http.Headers;
using SameSiteMode = Microsoft.AspNetCore.Http.SameSiteMode;

namespace Http.Extensions.AspNetCore.Tests;

public class HttpResponseCookieExtensionsTests
{
    private DefaultHttpContext _context = null!;
    private HttpResponse _response = null!;

    [SetUp]
    public void SetUp()
    {
        _context = new DefaultHttpContext();
        _response = _context.Response;
    }

    [Test]
    public void SetSessionCookie_has_no_expiry_and_uses_secure_defaults()
    {
        _response.SetSessionCookie("sid", "abc");

        Assert.That(_response.Headers.SetCookie.ToString(),
            Is.EqualTo("sid=abc; path=/; secure; samesite=lax; httponly"));
    }

    [Test]
    public void Defaults_apply_when_services_exist_but_nothing_is_configured()
    {
        using var services = new ServiceCollection().BuildServiceProvider();
        _context.RequestServices = services;

        _response.SetSessionCookie("sid", "abc");

        Assert.That(_response.Headers.SetCookie.ToString(),
            Is.EqualTo("sid=abc; path=/; secure; samesite=lax; httponly"));
    }

    [TestCase("")]
    [TestCase("a b+c;d=%,\"\\")]
    [TestCase("Zoë \U0001F600")]
    [TestCase("x\r\nSet-Cookie: admin=1")]
    public void Value_round_trips_through_GetCookie(string value)
    {
        _response.SetSessionCookie("sid", value);
        var header = _response.Headers.SetCookie.ToString();
        _context.Request.Headers.Cookie = header.Split(';')[0];

        Assert.That(header, Does.Not.Contain("\r").And.Not.Contain("\n"));
        Assert.That(_context.Request.GetCookie("sid"), Is.EqualTo(value));
    }

    [Test]
    public void SetCookie_with_expiry_sets_MaxAge_and_Expires()
    {
        var before = DateTimeOffset.UtcNow;

        _response.SetCookie("sid", "abc", TimeSpan.FromHours(2));

        var cookie = SingleCookie();
        Assert.That(cookie.MaxAge, Is.EqualTo(TimeSpan.FromHours(2)));
        Assert.That(cookie.Expires, Is.EqualTo(before.AddHours(2)).Within(TimeSpan.FromSeconds(5)));
        Assert.That(cookie.Secure && cookie.HttpOnly, Is.True);
    }

    [TestCase(TimeSpan.TicksPerSecond, 1)]
    [TestCase(TimeSpan.TicksPerSecond + 1, 1)]
    [TestCase(19_000_000L, 1)]
    [TestCase(20_000_000L, 2)]
    public void One_second_or_more_is_accepted_and_sent_in_whole_seconds(long ticks, int seconds)
    {
        _response.SetCookie("sid", "abc", TimeSpan.FromTicks(ticks));

        Assert.That(SingleCookie().MaxAge, Is.EqualTo(TimeSpan.FromSeconds(seconds)));
    }

    [Test]
    public void Huge_expiry_is_capped()
    {
        _response.SetCookie("sid", "abc", TimeSpan.MaxValue);

        Assert.That(SingleCookie().Expires!.Value.Year, Is.EqualTo(9999));
    }

    [TestCase(long.MinValue)]
    [TestCase(-1L)]
    [TestCase(0L)]
    [TestCase(1L)]
    [TestCase(5_000_000L)]
    [TestCase(TimeSpan.TicksPerSecond - 1)]
    public void Less_than_a_second_throws_and_sets_nothing(long ticks)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => _response.SetCookie("sid", "abc", TimeSpan.FromTicks(ticks)))!;

        Assert.That(exception.ParamName, Is.EqualTo("expiresIn"));
        Assert.That(_response.Headers.SetCookie, Is.Empty);
    }

    [Test]
    public void SetSessionCookie_appends_to_existing_cookies()
    {
        _response.SetSessionCookie("a", "1");
        _response.SetSessionCookie("b", "2");

        Assert.That(_response.Headers.SetCookie.Count, Is.EqualTo(2));
    }

    [Test]
    public void DeleteCookie_expires_the_cookie_with_the_same_attributes()
    {
        _response.DeleteCookie("__Host-sid");

        Assert.That(_response.Headers.SetCookie.ToString(), Is.EqualTo(
            "__Host-sid=; expires=Thu, 01 Jan 1970 00:00:00 GMT; path=/; secure; samesite=lax; httponly"));
    }

    [Test]
    public void DeleteCookie_replaces_a_cookie_set_earlier_in_the_response()
    {
        _response.SetSessionCookie("other", "keep");
        _response.SetSessionCookie("sid", "secret");

        _response.DeleteCookie("sid");

        var headers = _response.Headers.SetCookie.ToArray();
        Assert.That(headers, Has.Length.EqualTo(2));
        Assert.That(headers[0], Does.StartWith("other=keep;"));
        Assert.That(headers[1], Does.StartWith("sid=; expires="));
    }

    [TestCase("set")]
    [TestCase("expiry")]
    [TestCase("delete")]
    public void All_writers_use_the_configured_defaults(string method)
    {
        using var services = new ServiceCollection()
            .Configure<HttpExtensionsOptions>(options =>
            {
                options.Cookies.HttpOnly = false;
                options.Cookies.Secure = false;
                options.Cookies.SameSite = SameSiteMode.Strict;
                options.Cookies.Path = "/app";
                options.Cookies.Domain = "example.com";
            })
            .BuildServiceProvider();
        _context.RequestServices = services;

        Write(method, _response, "sid");

        var cookie = SingleCookie();
        Assert.That(cookie.HttpOnly, Is.False);
        Assert.That(cookie.Secure, Is.False);
        Assert.That(cookie.SameSite, Is.EqualTo(Microsoft.Net.Http.Headers.SameSiteMode.Strict));
        Assert.That(cookie.Path.Value, Is.EqualTo("/app"));
        Assert.That(cookie.Domain.Value, Is.EqualTo("example.com"));
    }

    [TestCase("set", "SetSessionCookie('session')")]
    [TestCase("options", "SetCookie('session')")]
    [TestCase("expiry", "SetCookie('session')")]
    [TestCase("delete", "DeleteCookie('session')")]
    public void All_writers_throw_after_the_response_has_started(string method, string operation)
    {
        _context.Features.Set<IHttpResponseFeature>(new StartedResponseFeature());

        var exception = Assert.Throws<ResponseAlreadyStartedException>(
            () => Write(method, _context.Response, "session"))!;

        Assert.That(exception, Is.InstanceOf<HttpExtensionsException>());
        Assert.That(exception.Operation, Is.EqualTo(operation));
        Assert.That(exception.Message,
            Is.EqualTo($"Cannot perform {operation} because the response has already started."));
    }

    [TestCase("set")]
    [TestCase("options")]
    [TestCase("expiry")]
    [TestCase("delete")]
    public void All_writers_validate_their_arguments(string method)
    {
        Assert.Throws<ArgumentNullException>(() => Write(method, null!, "sid"));
        Assert.Throws<ArgumentNullException>(() => Write(method, _response, null!));
        Assert.Throws<ArgumentException>(() => Write(method, _response, " "));
        Assert.Throws<ArgumentException>(() => Write(method, _response, "not valid"));
        Assert.Throws<ArgumentException>(() => Write(method, _response, "x;domain"));
    }

    [Test]
    public void Null_value_throws_from_both_overloads()
    {
        Assert.That(Assert.Throws<ArgumentNullException>(() => _response.SetSessionCookie("sid", null!))!.ParamName,
            Is.EqualTo("value"));
        Assert.That(Assert.Throws<ArgumentNullException>(
            () => _response.SetCookie("sid", null!, TimeSpan.FromHours(1)))!.ParamName, Is.EqualTo("value"));
    }

    [Test]
    public void Options_set_every_attribute()
    {
        var expires = new DateTimeOffset(2030, 1, 2, 3, 4, 5, TimeSpan.Zero);
        var options = new CookieOptions
        {
            Domain = "example.com",
            Path = "/shop",
            Expires = expires,
            MaxAge = TimeSpan.FromMinutes(5),
            Secure = true,
            HttpOnly = true,
            SameSite = SameSiteMode.None,
        };
        options.Extensions.Add("Partitioned");

        _response.SetCookie("sid", "abc", options);

        var cookie = SingleCookie();
        Assert.That(cookie.Domain.Value, Is.EqualTo("example.com"));
        Assert.That(cookie.Path.Value, Is.EqualTo("/shop"));
        Assert.That(cookie.Expires, Is.EqualTo(expires));
        Assert.That(cookie.MaxAge, Is.EqualTo(TimeSpan.FromMinutes(5)));
        Assert.That(cookie.Secure && cookie.HttpOnly, Is.True);
        Assert.That(cookie.SameSite, Is.EqualTo(Microsoft.Net.Http.Headers.SameSiteMode.None));
        Assert.That(cookie.Extensions.Select(extension => extension.Value), Does.Contain("Partitioned"));
    }

    [Test]
    public void Options_replace_the_configured_defaults()
    {
        using var services = new ServiceCollection()
            .Configure<HttpExtensionsOptions>(configured => configured.Cookies.Domain = "example.com")
            .BuildServiceProvider();
        _context.RequestServices = services;

        _response.SetCookie("sid", "abc", new CookieOptions());

        Assert.That(_response.Headers.SetCookie.ToString(), Is.EqualTo("sid=abc; path=/"));
    }

    [Test]
    public void Options_can_be_created_inline_with_new()
    {
        _response.SetCookie("sid", "abc", new() { HttpOnly = true });

        Assert.That(_response.Headers.SetCookie.ToString(), Is.EqualTo("sid=abc; path=/; httponly"));
    }

    [Test]
    public void Options_are_not_changed()
    {
        var options = new CookieOptions { MaxAge = TimeSpan.FromMilliseconds(500) };

        _response.SetCookie("sid", "abc", options);

        Assert.That(options.MaxAge, Is.EqualTo(TimeSpan.FromMilliseconds(500)));
        Assert.That(options.Expires, Is.Null);
        Assert.That(options.Secure || options.HttpOnly, Is.False);
    }

    [Test]
    public void Options_overload_rejects_null_value_and_null_options()
    {
        Assert.That(Assert.Throws<ArgumentNullException>(
            () => _response.SetCookie("sid", null!, new CookieOptions()))!.ParamName, Is.EqualTo("value"));
        Assert.That(Assert.Throws<ArgumentNullException>(
            () => _response.SetCookie("sid", "abc", null!))!.ParamName, Is.EqualTo("options"));
    }

    private static void Write(string method, HttpResponse response, string key)
    {
        switch (method)
        {
            case "set":
                response.SetSessionCookie(key, "value");
                break;
            case "options":
                response.SetCookie(key, "value", new CookieOptions());
                break;
            case "expiry":
                response.SetCookie(key, "value", TimeSpan.FromHours(1));
                break;
            default:
                response.DeleteCookie(key);
                break;
        }
    }

    private SetCookieHeaderValue SingleCookie() =>
        SetCookieHeaderValue.Parse(_response.Headers.SetCookie.ToString());

    private sealed class StartedResponseFeature : HttpResponseFeature
    {
        public override bool HasStarted => true;
    }
}
