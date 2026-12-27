using Http.Extensions.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;

namespace Http.Extensions.AspNetCore.Tests;

public class HttpRequestHeaderExtensionsTests
{
    private HttpRequest _request = null!;

    [SetUp]
    public void SetUp() => _request = new DefaultHttpContext().Request;

    [TestCase("acme")]
    [TestCase("")]
    [TestCase("a, b")]
    [TestCase("Zoë")]
    public void Both_methods_return_the_value_as_sent(string sent)
    {
        _request.Headers["X-Test"] = sent;

        Assert.That(_request.GetHeader("X-Test"), Is.EqualTo(sent));
        Assert.That(_request.TryGetHeader("X-Test", out var value), Is.True);
        Assert.That(value, Is.EqualTo(sent));
    }

    [TestCase("x-test")]
    [TestCase("X-TEST")]
    public void Name_is_case_insensitive(string name)
    {
        _request.Headers["X-Test"] = "value";

        Assert.That(_request.GetHeader(name), Is.EqualTo("value"));
    }

    [TestCase("first")]
    [TestCase("")]
    public void Repeated_header_returns_the_first_value(string first)
    {
        _request.Headers["X-Test"] = new StringValues([first, "second"]);

        Assert.That(_request.GetHeader("X-Test"), Is.EqualTo(first));
    }

    [Test]
    public void GetHeader_throws_when_missing()
    {
        var exception = Assert.Throws<HeaderNotFoundException>(() => _request.GetHeader("X-Tenant-Id"))!;

        Assert.That(exception, Is.InstanceOf<HttpExtensionsException>());
        Assert.That(exception.HeaderName, Is.EqualTo("X-Tenant-Id"));
        Assert.That(exception.Message, Is.EqualTo("Header 'X-Tenant-Id' was not found."));
    }

    [Test]
    public void TryGetHeader_returns_false_when_missing()
    {
        Assert.That(_request.TryGetHeader("X-Test", out var value), Is.False);
        Assert.That(value, Is.Null);
    }

    [Test]
    public void Null_request_throws_from_both_methods()
    {
        HttpRequest request = null!;

        Assert.Throws<ArgumentNullException>(() => request.GetHeader("X-Test"));
        Assert.Throws<ArgumentNullException>(() => request.TryGetHeader("X-Test", out _));
    }

    [Test]
    public void Null_name_throws_from_both_methods()
    {
        Assert.Throws<ArgumentNullException>(() => _request.GetHeader(null!));
        Assert.Throws<ArgumentNullException>(() => _request.TryGetHeader(null!, out _));
    }

    [TestCase("")]
    [TestCase(" ")]
    [TestCase("\t")]
    public void Blank_name_throws_from_both_methods(string name)
    {
        Assert.Throws<ArgumentException>(() => _request.GetHeader(name));
        Assert.Throws<ArgumentException>(() => _request.TryGetHeader(name, out _));
    }
}
