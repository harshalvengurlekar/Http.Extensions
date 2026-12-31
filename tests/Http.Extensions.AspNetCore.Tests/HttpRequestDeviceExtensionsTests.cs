using Http.Extensions.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Http.Extensions.AspNetCore.Tests;

public class HttpRequestDeviceExtensionsTests
{
    private const string WindowsChrome =
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Safari/537.36";

    private const string AndroidTablet =
        "Mozilla/5.0 (Linux; Android 14; SM-X710) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Safari/537.36";

    private DefaultHttpContext _context = null!;
    private HttpRequest _request = null!;

    [SetUp]
    public void SetUp()
    {
        _context = new DefaultHttpContext();
        _request = _context.Request;
    }

    // Desktop
    [TestCase(WindowsChrome, DeviceType.Desktop)]
    [TestCase("Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.0 Safari/605.1.15", DeviceType.Desktop)]
    [TestCase("Mozilla/5.0 (X11; Ubuntu; Linux x86_64; rv:140.0) Gecko/20100101 Firefox/140.0", DeviceType.Desktop)]
    [TestCase("Mozilla/5.0 (X11; CrOS x86_64 14541.0.0) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Safari/537.36", DeviceType.Desktop)]
    [TestCase("Mozilla/4.0 (compatible; MSIE 8.0; Windows NT 6.1; Trident/4.0; Tablet PC 2.0)", DeviceType.Desktop)]
    // Mobile
    [TestCase("Mozilla/5.0 (iPhone; CPU iPhone OS 18_0 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.0 Mobile/15E148 Safari/604.1", DeviceType.Mobile)]
    [TestCase("Mozilla/5.0 (Linux; Android 10; K) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Mobile Safari/537.36", DeviceType.Mobile)]
    [TestCase("Mozilla/5.0 (Android 14; Mobile; rv:140.0) Gecko/140.0 Firefox/140.0", DeviceType.Mobile)]
    [TestCase("Mozilla/5.0 (Linux; Android 9; CUBOT X19) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/100.0.0.0 Mobile Safari/537.36", DeviceType.Mobile)]
    [TestCase("Mozilla/5.0 (compatible; MSIE 9.0; Windows Phone OS 7.5; Trident/5.0; IEMobile/9.0)", DeviceType.Mobile)]
    [TestCase("Mozilla/5.0 (Windows Phone 10.0; Android 6.0.1; Microsoft; Lumia 950) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/52.0 Mobile Safari/537.36 Edge/15.15063", DeviceType.Mobile)]
    [TestCase("Opera/9.80 (Android; Opera Mini/36.2.2254/119.132; U; en) Presto/2.12.423 Version/12.16", DeviceType.Mobile)]
    // Tablet
    [TestCase("Mozilla/5.0 (iPad; CPU OS 12_5 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/12.1 Mobile/15E148 Safari/604.1", DeviceType.Tablet)]
    [TestCase(AndroidTablet, DeviceType.Tablet)]
    [TestCase("Mozilla/5.0 (Android 14; Tablet; rv:140.0) Gecko/140.0 Firefox/140.0", DeviceType.Tablet)]
    [TestCase("Mozilla/5.0 (X11; U; Linux armv7l like Android; en-us) AppleWebKit/531.2+ (KHTML, like Gecko) Version/5.0 Safari/533.2+ Kindle/3.0+", DeviceType.Tablet)]
    [TestCase("Mozilla/5.0 (X11; Linux x86_64) AppleWebKit/537.36 (KHTML, like Gecko) Silk/120.0 like Chrome/120.0 Safari/537.36", DeviceType.Tablet)]
    // Bot
    [TestCase("Mozilla/5.0 (compatible; Googlebot/2.1; +http://www.google.com/bot.html)", DeviceType.Bot)]
    [TestCase("Mozilla/5.0 (Linux; Android 6.0.1; Nexus 5X) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Mobile Safari/537.36 (compatible; Googlebot/2.1)", DeviceType.Bot)]
    [TestCase("Mozilla/5.0 (compatible; Yahoo! Slurp; http://help.yahoo.com/help/us/ysearch/slurp)", DeviceType.Bot)]
    [TestCase("Mozilla/5.0 (compatible; Baiduspider/2.0)", DeviceType.Bot)]
    [TestCase("facebookexternalhit/1.1", DeviceType.Bot)]
    [TestCase("SOMEBOT/1.0", DeviceType.Bot)]
    // Unknown
    [TestCase("curl/8.5.0", DeviceType.Unknown)]
    [TestCase("Wget/1.21.4 (linux-gnu)", DeviceType.Unknown)]
    [TestCase("Microsoft-Service/1.0", DeviceType.Unknown)]
    public void User_agent_is_detected(string userAgent, DeviceType expected)
    {
        _request.Headers.UserAgent = userAgent;

        AssertDeviceType(expected);
    }

    [TestCase(null, "?1", DeviceType.Mobile)]
    [TestCase(null, "?0", DeviceType.Desktop)]
    [TestCase(null, "invalid", DeviceType.Unknown)]
    [TestCase(WindowsChrome, "?1", DeviceType.Mobile)]
    [TestCase(AndroidTablet, "?0", DeviceType.Tablet)]
    [TestCase("Googlebot/2.1", "?1", DeviceType.Bot)]
    [TestCase("SomeBrowser/1.0", "?0", DeviceType.Desktop)]
    public void Mobile_client_hint_is_combined_with_the_user_agent(string? userAgent, string hint, DeviceType expected)
    {
        _request.Headers.UserAgent = userAgent;
        _request.Headers["Sec-CH-UA-Mobile"] = hint;

        AssertDeviceType(expected);
    }

    [TestCase("Sec-CH-UA", "\"Chromium\";v=\"140\"")]
    [TestCase("Sec-CH-UA-Platform", "\"Windows\"")]
    public void Other_client_hints_count_as_device_headers(string name, string value)
    {
        _request.Headers[name] = value;

        AssertDeviceType(DeviceType.Unknown);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("  ")]
    public void Missing_device_headers_throw_or_return_false_without_calling_the_detector(string? userAgent)
    {
        var detector = new FakeDetector(DeviceType.Tablet);
        using var services = Register(detector);
        _request.Headers.UserAgent = userAgent;

        var exception = Assert.Throws<DeviceTypeNotDetectedException>(() => _request.GetDeviceType())!;

        Assert.That(exception, Is.InstanceOf<HttpExtensionsException>());
        Assert.That(
            exception.Message,
            Is.EqualTo("The request has no User-Agent or Client Hint headers, so the device type can't be detected."));
        Assert.That(_request.TryGetDeviceType(out var deviceType), Is.False);
        Assert.That(deviceType, Is.EqualTo(DeviceType.Unknown));
        Assert.That(detector.Calls, Is.Zero);
    }

    [TestCase(DeviceType.Tablet)]
    [TestCase(DeviceType.Unknown)]
    public void Registered_detector_is_used_once_per_request(DeviceType detected)
    {
        var detector = new FakeDetector(detected);
        using var services = Register(detector);
        _request.Headers.UserAgent = WindowsChrome;

        AssertDeviceType(detected);
        Assert.That(detector.Calls, Is.EqualTo(1));

        var nextRequest = new DefaultHttpContext { RequestServices = services }.Request;
        nextRequest.Headers.UserAgent = WindowsChrome;
        nextRequest.GetDeviceType();
        Assert.That(detector.Calls, Is.EqualTo(2));
    }

    [TestCase("UptimeChecker/1.0", DeviceType.Bot)]
    [TestCase("uptimechecker/1.0", DeviceType.Bot)]
    [TestCase("Scanner/2.0", DeviceType.Tablet)]
    [TestCase("Dalvik/2.1.0 (Linux; U; Android 14; Pixel 8)", DeviceType.Mobile)]
    [TestCase("Kiosk/3.0", DeviceType.Desktop)]
    [TestCase("Scanner/2.0 UptimeChecker/1.0", DeviceType.Bot)]
    [TestCase("Kiosk/3.0 Dalvik/2.1.0 Scanner/2.0", DeviceType.Tablet)]
    [TestCase("Kiosk/3.0 Dalvik/2.1.0", DeviceType.Mobile)]
    [TestCase("Kiosk/3.0 (iPad) Googlebot/2.1", DeviceType.Desktop)]
    [TestCase("Googlebot/2.1", DeviceType.Bot)]
    [TestCase(WindowsChrome, DeviceType.Desktop)]
    [TestCase("curl/8.5.0", DeviceType.Unknown)]
    public void Configured_keywords_are_checked_before_the_built_in_rules(string userAgent, DeviceType expected)
    {
        using var services = Configure(options =>
        {
            options.BotKeywords = ["OtherMonitor", "UptimeChecker"];
            options.TabletKeywords = ["Scanner"];
            options.MobileKeywords = ["Dalvik"];
            options.DesktopKeywords = ["Kiosk"];
        });
        _request.Headers.UserAgent = userAgent;

        AssertDeviceType(expected);
    }

    [Test]
    public void Each_list_works_when_it_is_the_only_one_set()
    {
        AssertOnly(options => options.BotKeywords = ["Acme"], DeviceType.Bot);
        AssertOnly(options => options.BotPatterns = ["Acme"], DeviceType.Bot);
        AssertOnly(options => options.TabletKeywords = ["Acme"], DeviceType.Tablet);
        AssertOnly(options => options.TabletPatterns = ["Acme"], DeviceType.Tablet);
        AssertOnly(options => options.MobileKeywords = ["Acme"], DeviceType.Mobile);
        AssertOnly(options => options.MobilePatterns = ["Acme"], DeviceType.Mobile);
        AssertOnly(options => options.DesktopKeywords = ["Acme"], DeviceType.Desktop);
        AssertOnly(options => options.DesktopPatterns = ["Acme"], DeviceType.Desktop);

        void AssertOnly(Action<DeviceDetectionOptions> configure, DeviceType expected)
        {
            using var services = Configure(configure);
            _context.Items.Clear();
            _request.Headers.UserAgent = "Acme/1.0";

            AssertDeviceType(expected);
        }
    }

    [Test]
    public void Configured_keywords_win_over_the_mobile_client_hint()
    {
        using var services = Configure(options => options.TabletKeywords = ["Scanner"]);
        _request.Headers.UserAgent = "Scanner/2.0";
        _request.Headers["Sec-CH-UA-Mobile"] = "?1";

        AssertDeviceType(DeviceType.Tablet);
    }

    [Test]
    public void Configured_keywords_are_literal_text_and_blank_ones_are_ignored()
    {
        using var services = Configure(options => options.BotKeywords = ["", " ", ".*", "App (v1"]);

        _request.Headers.UserAgent = WindowsChrome;
        AssertDeviceType(DeviceType.Desktop);

        _context.Items.Clear();
        _request.Headers.UserAgent = "App (v1)";
        AssertDeviceType(DeviceType.Bot);
    }

    [TestCase("Acme-Monitor/1.0", DeviceType.Bot)]
    [TestCase("ACME-MONITOR/12", DeviceType.Bot)]
    [TestCase("My Acme-Monitor/1.0", DeviceType.Unknown)]
    [TestCase("App/1.0 (WH-1234)", DeviceType.Tablet)]
    [TestCase("App/1.0 (WH-12)", DeviceType.Unknown)]
    [TestCase("Dalvik/2.1.0 (Linux; U; Android 14; Pixel 8)", DeviceType.Mobile)]
    [TestCase("Dalvik/2.1.0 (Linux; U; Android 14; SM-X710)", DeviceType.Tablet)]
    [TestCase("Kiosk-7 Googlebot/2.1", DeviceType.Desktop)]
    [TestCase("Kiosk-7 WH-1234", DeviceType.Tablet)]
    [TestCase("Kiosk-7 Keyword", DeviceType.Bot)]
    [TestCase(WindowsChrome, DeviceType.Desktop)]
    public void Configured_patterns_are_checked_before_the_built_in_rules(string userAgent, DeviceType expected)
    {
        using var services = Configure(options =>
        {
            options.BotKeywords = ["Keyword"];
            options.BotPatterns = ["", " ", @"^acme-monitor/\d+"];
            options.TabletPatterns = [@"\bWH-\d{4}\b"];
            options.MobilePatterns = [@"^Dalvik/.*\bPixel \d"];
            options.DesktopPatterns = [@"Kiosk-\d"];
        });
        _request.Headers.UserAgent = userAgent;

        AssertDeviceType(expected);
    }

    [TestCase("(")]
    [TestCase("(?<!cu)bot")]
    [TestCase(@"(a)\1")]
    public void Unsupported_pattern_is_rejected_when_set(string pattern)
    {
        var options = new DeviceDetectionOptions();

        var exceptions = new[]
        {
            Assert.Throws<ArgumentException>(() => options.BotPatterns = [pattern])!,
            Assert.Throws<ArgumentException>(() => options.TabletPatterns = [pattern])!,
            Assert.Throws<ArgumentException>(() => options.MobilePatterns = [pattern])!,
            Assert.Throws<ArgumentException>(() => options.DesktopPatterns = [pattern])!,
        };

        Assert.That(
            exceptions.Select(exception => exception.ParamName),
            Is.EqualTo(new[] { "BotPatterns", "TabletPatterns", "MobilePatterns", "DesktopPatterns" }));
        Assert.That(exceptions[0].Message, Does.StartWith($"'{pattern}' is not a supported regular expression."));
        Assert.That(options.BotPatterns, Is.Empty);
    }

    [Test]
    public void Slow_pattern_does_not_hang_on_a_crafted_user_agent()
    {
        using var services = Configure(options => options.BotPatterns = ["^(a+)+$"]);
        _request.Headers.UserAgent = new string('a', 5_000) + "!";

        var detection = Task.Run(() => _request.GetDeviceType());

        Assert.That(detection.Wait(TimeSpan.FromSeconds(5)), Is.True);
        Assert.That(detection.Result, Is.EqualTo(DeviceType.Unknown));
    }

    [Test]
    public void Built_in_detector_is_used_when_none_is_registered()
    {
        using var services = new ServiceCollection().BuildServiceProvider();
        _context.RequestServices = services;
        _request.Headers.UserAgent = WindowsChrome;

        AssertDeviceType(DeviceType.Desktop);
    }

    [Test]
    public void Null_request_throws_from_both_methods()
    {
        HttpRequest request = null!;

        Assert.Throws<ArgumentNullException>(() => request.GetDeviceType());
        Assert.Throws<ArgumentNullException>(() => request.TryGetDeviceType(out _));
    }

    private ServiceProvider Configure(Action<DeviceDetectionOptions> configure)
    {
        var services = new ServiceCollection()
            .Configure<HttpExtensionsOptions>(options => configure(options.DeviceDetection))
            .BuildServiceProvider();
        _context.RequestServices = services;
        return services;
    }

    private ServiceProvider Register(IDeviceDetector detector)
    {
        var services = new ServiceCollection().AddSingleton(detector).BuildServiceProvider();
        _context.RequestServices = services;
        return services;
    }

    private void AssertDeviceType(DeviceType expected)
    {
        Assert.That(_request.GetDeviceType(), Is.EqualTo(expected));
        Assert.That(_request.TryGetDeviceType(out var deviceType), Is.True);
        Assert.That(deviceType, Is.EqualTo(expected));
    }

    private sealed class FakeDetector(DeviceType result) : IDeviceDetector
    {
        public int Calls { get; private set; }

        public DeviceType Detect(HttpRequest request)
        {
            Calls++;
            return result;
        }
    }
}
