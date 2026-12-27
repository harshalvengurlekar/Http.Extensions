using Http.Extensions.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;

namespace Http.Extensions.AspNetCore.Tests;

public class HttpRequestCookieExtensionsTests
{
    private HttpRequest _request = null!;

    [SetUp]
    public void SetUp() => _request = new DefaultHttpContext().Request;

    [TestCase("sid=abc", "abc")]
    [TestCase("a=1; sid=abc; b=2", "abc")]
    [TestCase("a=1;sid=abc", "abc")]
    [TestCase(" \tsid=abc \t; b=2", "abc")]
    [TestCase(";; sid=abc;", "abc")]
    [TestCase("sid=a=b==", "a=b==")]
    [TestCase("sid=a%20b%3Bc", "a b;c")]
    [TestCase("sid=a+b", "a+b")]
    [TestCase("sid=Zo%C3%AB", "Zoë")]
    [TestCase("sid=%zz", "%zz")]
    [TestCase("sid=\"quoted\"", "\"quoted\"")]
    [TestCase("sid=\"\"", "\"\"")]
    [TestCase("bad name=x; sid=ok", "ok")]
    [TestCase("sid=", "")]
    [TestCase("a=1; sid=", "")]
    [TestCase("sid= ; b=2", "")]
    [TestCase("sid=first; sid=last", "last")]
    [TestCase("sid=value; sid=", "value")]
    [TestCase("sid=; sid=value", "value")]
    [TestCase("sid=good; sid=not valid", "good")]
    [TestCase("sid=lower; SID=upper", "lower")]
    [TestCase("SID=upper; sid=lower", "lower")]
    public void Both_methods_return_the_value(string header, string expected)
    {
        _request.Headers.Cookie = header;

        Assert.That(_request.GetCookie("sid"), Is.EqualTo(expected));
        Assert.That(_request.TryGetCookie("sid", out var value), Is.True);
        Assert.That(value, Is.EqualTo(expected));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("other=1")]
    [TestCase("SID=upper")]
    [TestCase("xsid=1")]
    [TestCase("sidx=1")]
    [TestCase("sid")]
    [TestCase("sid =1")]
    [TestCase("sid= 1")]
    [TestCase("other=sid=1")]
    [TestCase("other=1,sid=2")]
    [TestCase("sid=a b")]
    [TestCase("sid=a,b")]
    [TestCase("sid=a\\b")]
    [TestCase("sid=Zoë")]
    [TestCase("sid=\"open")]
    [TestCase("sid=\"")]
    [TestCase("sid=a\"b")]
    public void Missing_or_malformed_cookie_is_not_found(string? header)
    {
        if (header is not null)
        {
            _request.Headers.Cookie = header;
        }

        var exception = Assert.Throws<CookieNotFoundException>(() => _request.GetCookie("sid"))!;

        Assert.That(exception, Is.InstanceOf<HttpExtensionsException>());
        Assert.That(exception.CookieName, Is.EqualTo("sid"));
        Assert.That(exception.Message, Is.EqualTo("Cookie 'sid' was not found."));
        Assert.That(_request.TryGetCookie("sid", out var value), Is.False);
        Assert.That(value, Is.Null);
    }

    [Test]
    public void All_Cookie_header_lines_are_read()
    {
        _request.Headers.Cookie = new StringValues(["a=1", "b=2"]);

        Assert.That(_request.GetCookie("a"), Is.EqualTo("1"));
        Assert.That(_request.GetCookie("b"), Is.EqualTo("2"));
    }

    [Test]
    public void Key_with_an_equals_sign_does_not_match_part_of_a_value()
    {
        _request.Headers.Cookie = "a=b=c";

        Assert.That(_request.TryGetCookie("a=b", out _), Is.False);
    }

    [Test]
    public void Null_request_throws_from_both_methods()
    {
        HttpRequest request = null!;

        Assert.Throws<ArgumentNullException>(() => request.GetCookie("sid"));
        Assert.Throws<ArgumentNullException>(() => request.TryGetCookie("sid", out _));
    }

    [Test]
    public void Null_key_throws_from_both_methods()
    {
        Assert.Throws<ArgumentNullException>(() => _request.GetCookie(null!));
        Assert.Throws<ArgumentNullException>(() => _request.TryGetCookie(null!, out _));
    }

    [TestCase("")]
    [TestCase(" ")]
    public void Blank_key_throws_from_both_methods(string key)
    {
        Assert.Throws<ArgumentException>(() => _request.GetCookie(key));
        Assert.Throws<ArgumentException>(() => _request.TryGetCookie(key, out _));
    }
}
