using Http.Extensions.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;

namespace Http.Extensions.AspNetCore.Tests;

public class HttpRequestAuthorizationExtensionsTests
{
    private HttpRequest _request = null!;

    [SetUp]
    public void SetUp() => _request = new DefaultHttpContext().Request;

    [TestCase("Bearer abc", "abc")]
    [TestCase("bearer abc", "abc")]
    [TestCase("BEARER abc", "abc")]
    [TestCase("Bearer   abc  ", "abc")]
    [TestCase("Bearer aaa.bbb-_~+/==", "aaa.bbb-_~+/==")]
    [TestCase("Bearer Bearer", "Bearer")]
    public void Both_methods_return_the_trimmed_token(string header, string expected)
    {
        _request.Headers.Authorization = header;

        Assert.That(_request.GetBearerToken(), Is.EqualTo(expected));
        Assert.That(_request.TryGetBearerToken(out var token), Is.True);
        Assert.That(token, Is.EqualTo(expected));
    }

    [TestCase(null, BearerTokenFailureReason.HeaderMissing)]
    [TestCase("", BearerTokenFailureReason.NotBearerScheme)]
    [TestCase("Basic dXNlcjpwYXNz", BearerTokenFailureReason.NotBearerScheme)]
    [TestCase("Bearer", BearerTokenFailureReason.EmptyToken)]
    [TestCase("bEaReR", BearerTokenFailureReason.EmptyToken)]
    [TestCase("Bearer\t", BearerTokenFailureReason.EmptyToken)]
    [TestCase("Bearers", BearerTokenFailureReason.NotBearerScheme)]
    [TestCase("Bear", BearerTokenFailureReason.NotBearerScheme)]
    [TestCase("Bearerabc", BearerTokenFailureReason.NotBearerScheme)]
    [TestCase("Bearer\tabc", BearerTokenFailureReason.NotBearerScheme)]
    [TestCase(" Bearer abc", BearerTokenFailureReason.NotBearerScheme)]
    [TestCase("Bearer ", BearerTokenFailureReason.EmptyToken)]
    [TestCase("Bearer  \t ", BearerTokenFailureReason.EmptyToken)]
    public void Failures_throw_with_a_reason_and_Try_returns_false(string? header, BearerTokenFailureReason reason)
    {
        if (header is not null)
        {
            _request.Headers.Authorization = header;
        }

        var exception = Assert.Throws<BearerTokenNotFoundException>(() => _request.GetBearerToken())!;

        Assert.That(exception, Is.InstanceOf<HttpExtensionsException>());
        Assert.That(exception.Reason, Is.EqualTo(reason));
        Assert.That(_request.TryGetBearerToken(out var token), Is.False);
        Assert.That(token, Is.Null);
    }

    [Test]
    public void Message_does_not_leak_the_credentials()
    {
        _request.Headers.Authorization = "Basic top-secret";

        var exception = Assert.Throws<BearerTokenNotFoundException>(() => _request.GetBearerToken())!;

        Assert.That(exception.ToString(), Does.Not.Contain("top-secret"));
    }

    [Test]
    public void Each_reason_has_its_own_message()
    {
        var messages = Enum.GetValues<BearerTokenFailureReason>()
            .Append((BearerTokenFailureReason)99)
            .Select(reason => new BearerTokenNotFoundException(reason).Message);

        Assert.That(messages, Is.Unique);
    }

    [Test]
    public void Repeated_header_uses_the_first_value()
    {
        _request.Headers.Authorization = new StringValues(["Bearer one", "Bearer two"]);

        Assert.That(_request.GetBearerToken(), Is.EqualTo("one"));
    }

    [Test]
    public void Null_request_throws_from_both_methods()
    {
        HttpRequest request = null!;

        Assert.Throws<ArgumentNullException>(() => request.GetBearerToken());
        Assert.Throws<ArgumentNullException>(() => request.TryGetBearerToken(out _));
    }
}
