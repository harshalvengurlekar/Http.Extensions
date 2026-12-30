using System.Net;
using Http.Extensions.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Primitives;

namespace Http.Extensions.AspNetCore.Tests;

public class HttpRequestClientIpExtensionsTests
{
    private const string Cloudflare = "CF-Connecting-IP";
    private const string ForwardedFor = "X-Forwarded-For";

    private DefaultHttpContext _context = null!;
    private HttpRequest _request = null!;
    private ServiceProvider? _services;

    [SetUp]
    public void SetUp()
    {
        _context = new DefaultHttpContext();
        _context.Connection.RemoteIpAddress = IPAddress.Parse("10.0.0.1");
        _request = _context.Request;
    }

    [TearDown]
    public void TearDown()
    {
        _services?.Dispose();
        _services = null;
    }

    [Test]
    public void Headers_are_ignored_by_default()
    {
        _request.Headers[ForwardedFor] = "203.0.113.7";

        AssertClientIp("10.0.0.1");
    }

    [Test]
    public void Remote_address_is_used_when_no_configured_header_is_present()
    {
        ConfigureHeaders(Cloudflare, ForwardedFor);

        AssertClientIp("10.0.0.1");
    }

    [TestCase("::ffff:192.0.2.1", "192.0.2.1")]
    [TestCase("2001:db8::1", "2001:db8::1")]
    public void Remote_address_in_mapped_form_is_returned_as_ipv4(string remote, string expected)
    {
        _context.Connection.RemoteIpAddress = IPAddress.Parse(remote);

        AssertClientIp(expected);
    }

    [TestCase("203.0.113.7", "203.0.113.7")]
    [TestCase(" 203.0.113.7 ", "203.0.113.7")]
    [TestCase("203.0.113.7:5678", "203.0.113.7")]
    [TestCase("203.0.113.7, 10.0.0.2", "203.0.113.7")]
    [TestCase("203.0.113.7:5678,10.0.0.2", "203.0.113.7")]
    [TestCase("2001:db8::1", "2001:db8::1")]
    [TestCase("[2001:db8::1]", "2001:db8::1")]
    [TestCase("[2001:db8::1]:443", "2001:db8::1")]
    [TestCase("2001:DB8:0:0:0:0:0:1", "2001:db8::1")]
    [TestCase("::ffff:203.0.113.7", "203.0.113.7")]
    [TestCase("[::ffff:203.0.113.7]:443", "203.0.113.7")]
    public void Configured_header_is_parsed(string value, string expected)
    {
        ConfigureHeaders(ForwardedFor);
        _request.Headers[ForwardedFor] = value;

        AssertClientIp(expected);
    }

    [TestCase("")]
    [TestCase("hello")]
    [TestCase("unknown, 203.0.113.7")]
    [TestCase(", 203.0.113.7")]
    [TestCase("203.0.113.256")]
    [TestCase("203.0.113.7:99999")]
    [TestCase("203.0.113.0/24")]
    [TestCase("1")]
    [TestCase("1:80")]
    [TestCase("203.7")]
    [TestCase("010.0.0.1")]
    [TestCase("0x7f.0.0.1")]
    public void Invalid_header_throws_or_returns_false_instead_of_using_the_remote_address(string value)
    {
        ConfigureHeaders(Cloudflare, ForwardedFor);
        _request.Headers[ForwardedFor] = value;

        var exception = Assert.Throws<InvalidClientIpAddressException>(() => _request.GetClientIpAddress())!;

        Assert.That(exception.InvalidValues, Is.EqualTo(new Dictionary<string, string> { [ForwardedFor] = value }));
        Assert.That(_request.TryGetClientIpAddress(out var ipAddress), Is.False);
        Assert.That(ipAddress, Is.Null);
    }

    [Test]
    public void Headers_are_checked_in_the_configured_order()
    {
        _request.Headers[ForwardedFor] = "198.51.100.4";
        _request.Headers[Cloudflare] = "203.0.113.7";

        ConfigureHeaders(Cloudflare, ForwardedFor);
        AssertClientIp("203.0.113.7");

        ConfigureHeaders(ForwardedFor, Cloudflare);
        AssertClientIp("198.51.100.4");
    }

    [Test]
    public void Invalid_header_is_skipped_when_a_later_one_is_valid()
    {
        ConfigureHeaders(Cloudflare, ForwardedFor);
        _request.Headers[Cloudflare] = "hello";
        _request.Headers[ForwardedFor] = "198.51.100.4, 10.0.0.1";

        AssertClientIp("198.51.100.4");
    }

    [Test]
    public void Repeated_header_uses_the_first_line()
    {
        ConfigureHeaders(ForwardedFor);
        _request.Headers[ForwardedFor] = new StringValues(["203.0.113.7", "198.51.100.4"]);

        AssertClientIp("203.0.113.7");
    }

    [Test]
    public void Invalid_exception_lists_every_invalid_header()
    {
        ConfigureHeaders(Cloudflare, ForwardedFor);
        _request.Headers[Cloudflare] = "hello";
        _request.Headers[ForwardedFor] = "a, b";

        var exception = Assert.Throws<InvalidClientIpAddressException>(() => _request.GetClientIpAddress())!;

        Assert.That(exception, Is.InstanceOf<HttpExtensionsException>());
        Assert.That(exception.InvalidValues, Has.Count.EqualTo(2));
        Assert.That(
            exception.Message,
            Is.EqualTo("No client IP header holds a valid IP address: CF-Connecting-IP 'hello', X-Forwarded-For 'a, b'."));
    }

    [Test]
    public void Missing_address_throws_or_returns_false()
    {
        _context.Connection.RemoteIpAddress = null;

        var exception = Assert.Throws<ClientIpAddressNotFoundException>(() => _request.GetClientIpAddress())!;

        Assert.That(exception, Is.InstanceOf<HttpExtensionsException>());
        Assert.That(exception.CheckedHeaders, Is.Empty);
        Assert.That(exception.Message, Is.EqualTo("The connection has no remote IP address, and no client IP headers are configured."));
        Assert.That(_request.TryGetClientIpAddress(out var ipAddress), Is.False);
        Assert.That(ipAddress, Is.Null);
    }

    [Test]
    public void Missing_address_exception_lists_the_checked_headers()
    {
        _context.Connection.RemoteIpAddress = null;
        ConfigureHeaders(Cloudflare, ForwardedFor);

        var exception = Assert.Throws<ClientIpAddressNotFoundException>(() => _request.GetClientIpAddress())!;

        Assert.That(exception.CheckedHeaders, Is.EqualTo(new[] { Cloudflare, ForwardedFor }));
        Assert.That(
            exception.Message,
            Is.EqualTo("The connection has no remote IP address, and these headers are not present: CF-Connecting-IP, X-Forwarded-For."));
    }

    [Test]
    public void Null_request_throws_from_both_methods()
    {
        HttpRequest request = null!;

        Assert.Throws<ArgumentNullException>(() => request.GetClientIpAddress());
        Assert.Throws<ArgumentNullException>(() => request.TryGetClientIpAddress(out _));
    }

    private void ConfigureHeaders(params string[] headers)
    {
        _services?.Dispose();
        _services = new ServiceCollection()
            .Configure<HttpExtensionsOptions>(options => options.ClientIp.Headers = headers)
            .BuildServiceProvider();
        _context.RequestServices = _services;
    }

    private void AssertClientIp(string expected)
    {
        Assert.That(_request.GetClientIpAddress().ToString(), Is.EqualTo(expected));
        Assert.That(_request.TryGetClientIpAddress(out var ipAddress), Is.True);
        Assert.That(ipAddress!.ToString(), Is.EqualTo(expected));
    }
}
