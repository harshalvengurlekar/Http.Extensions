using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;

namespace Http.Extensions.AspNetCore;

internal sealed partial class DefaultDeviceDetector : IDeviceDetector
{
    public static readonly DefaultDeviceDetector Instance = new();

    public DeviceType Detect(HttpRequest request)
    {
        var userAgent = request.TryGetHeader("User-Agent", out var value) ? value : string.Empty;

        return DetectConfigured(userAgent, request.HttpContext.GetHttpExtensionsOptions().DeviceDetection)
            ?? DetectBuiltIn(request, userAgent);
    }

    private static DeviceType? DetectConfigured(string userAgent, DeviceDetectionOptions options)
    {
        if (!options.HasRules)
        {
            return null;
        }

        return Matches(userAgent, options.BotKeywords, options.BotRegexes) ? DeviceType.Bot
            : Matches(userAgent, options.TabletKeywords, options.TabletRegexes) ? DeviceType.Tablet
            : Matches(userAgent, options.MobileKeywords, options.MobileRegexes) ? DeviceType.Mobile
            : Matches(userAgent, options.DesktopKeywords, options.DesktopRegexes) ? DeviceType.Desktop
            : null;
    }

    // Every text contains "", so a blank keyword would match all requests.
    private static bool Matches(string userAgent, string[] keywords, Regex[] regexes) =>
        keywords.Any(keyword => !string.IsNullOrWhiteSpace(keyword)
            && userAgent.Contains(keyword, StringComparison.OrdinalIgnoreCase))
        || regexes.Any(regex => regex.IsMatch(userAgent));

    // The order of the checks matters: bots imitate phones and desktops, iPads send "Mobile", and Android sends "Linux".
    private static DeviceType DetectBuiltIn(HttpRequest request, string userAgent)
    {
        var mobileHint = request.TryGetHeader("Sec-CH-UA-Mobile", out var hint) ? hint.Trim() : string.Empty;

        if (BotPattern().IsMatch(userAgent))
        {
            return DeviceType.Bot;
        }

        if (mobileHint == "?1")
        {
            return DeviceType.Mobile;
        }

        var isMobile = MobilePattern().IsMatch(userAgent);

        // Android phones send "Mobile", and Android tablets don't.
        if (TabletPattern().IsMatch(userAgent)
            || (!isMobile && userAgent.Contains("Android", StringComparison.OrdinalIgnoreCase)))
        {
            return DeviceType.Tablet;
        }

        if (isMobile)
        {
            return DeviceType.Mobile;
        }

        return mobileHint == "?0" || DesktopPattern().IsMatch(userAgent) ? DeviceType.Desktop : DeviceType.Unknown;
    }

    // CUBOT is a phone brand. The second line has crawlers whose names don't contain a general keyword.
    [GeneratedRegex(
        "(?<!cu)bot|crawler|spider|slurp"
        + "|facebookexternalhit|facebookcatalog|meta-external|mediapartners-google|apis-google|feedfetcher-google"
        + "|google-inspectiontool|googleother|bingpreview|ia_archiver|chatgpt-user|claude-user|perplexity-user",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex BotPattern();

    // Internet Explorer sends "Tablet PC" on ordinary Windows computers.
    [GeneratedRegex("ipad|tablet(?! pc)|kindle|silk/", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex TabletPattern();

    [GeneratedRegex("mobi|iphone|ipod|windows phone|opera mini", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex MobilePattern();

    // Case-sensitive, because "Microsoft" contains "cros", and tools such as Wget send "linux-gnu".
    [GeneratedRegex("Windows NT|Macintosh|X11|Linux|CrOS")]
    private static partial Regex DesktopPattern();
}
