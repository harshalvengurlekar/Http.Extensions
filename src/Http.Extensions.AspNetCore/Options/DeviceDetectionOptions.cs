using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace Http.Extensions.AspNetCore;

/// <summary>Extra keywords and regular expressions for the built-in device detection of <c>GetDeviceType</c>.</summary>
/// <remarks>
/// <para>
/// A keyword matches if the User-Agent contains it, and a pattern if it matches any part of the User-Agent. Both ignore
/// case. They are checked before the built-in rules, so they can also correct a result. If several lists match, the
/// order is bot, tablet, mobile, desktop.
/// </para>
/// <para>
/// Patterns use <see cref="RegexOptions.NonBacktracking"/>, so that no User-Agent can make them slow. It doesn't support
/// lookarounds, backreferences and atomic groups.
/// </para>
/// <para>Blank keywords and patterns are ignored. A custom <see cref="IDeviceDetector"/> doesn't use these options.</para>
/// </remarks>
/// <example>
/// <code>
/// builder.Services.Configure&lt;HttpExtensionsOptions&gt;(
///     options => options.DeviceDetection.BotKeywords = ["UptimeChecker"]);
/// builder.Services.Configure&lt;HttpExtensionsOptions&gt;(
///     options => options.DeviceDetection.TabletPatterns = [@"\bWH-\d{4}\b"]);
/// </code>
/// </example>
public sealed class DeviceDetectionOptions
{
    /// <summary>Keywords of <see cref="DeviceType.Bot"/>. Empty by default.</summary>
    public string[] BotKeywords { get; set; } = [];

    /// <summary>Keywords of <see cref="DeviceType.Tablet"/>. Empty by default.</summary>
    public string[] TabletKeywords { get; set; } = [];

    /// <summary>Keywords of <see cref="DeviceType.Mobile"/>. Empty by default.</summary>
    public string[] MobileKeywords { get; set; } = [];

    /// <summary>Keywords of <see cref="DeviceType.Desktop"/>. Empty by default.</summary>
    public string[] DesktopKeywords { get; set; } = [];

    /// <summary>Regular expressions of <see cref="DeviceType.Bot"/>. Empty by default.</summary>
    /// <exception cref="ArgumentException">A pattern is invalid or not supported.</exception>
    public string[] BotPatterns
    {
        get;
        set
        {
            BotRegexes = Compile(value);
            field = value;
        }
    } = [];

    /// <summary>Regular expressions of <see cref="DeviceType.Tablet"/>. Empty by default.</summary>
    /// <exception cref="ArgumentException">A pattern is invalid or not supported.</exception>
    public string[] TabletPatterns
    {
        get;
        set
        {
            TabletRegexes = Compile(value);
            field = value;
        }
    } = [];

    /// <summary>Regular expressions of <see cref="DeviceType.Mobile"/>. Empty by default.</summary>
    /// <exception cref="ArgumentException">A pattern is invalid or not supported.</exception>
    public string[] MobilePatterns
    {
        get;
        set
        {
            MobileRegexes = Compile(value);
            field = value;
        }
    } = [];

    /// <summary>Regular expressions of <see cref="DeviceType.Desktop"/>. Empty by default.</summary>
    /// <exception cref="ArgumentException">A pattern is invalid or not supported.</exception>
    public string[] DesktopPatterns
    {
        get;
        set
        {
            DesktopRegexes = Compile(value);
            field = value;
        }
    } = [];

    // False by default, so that the detector can skip all lists.
    internal bool HasRules =>
        BotKeywords.Length > 0 || BotRegexes.Length > 0
        || TabletKeywords.Length > 0 || TabletRegexes.Length > 0
        || MobileKeywords.Length > 0 || MobileRegexes.Length > 0
        || DesktopKeywords.Length > 0 || DesktopRegexes.Length > 0;

    internal Regex[] BotRegexes { get; private set; } = [];

    internal Regex[] TabletRegexes { get; private set; } = [];

    internal Regex[] MobileRegexes { get; private set; } = [];

    internal Regex[] DesktopRegexes { get; private set; } = [];

    // Compiled when set, so that it happens once and a mistake is reported when the options are created.
    // NonBacktracking keeps the matching time linear, because clients choose the User-Agent.
    private static Regex[] Compile(string[] patterns, [CallerMemberName] string propertyName = "")
    {
        ArgumentNullException.ThrowIfNull(patterns, propertyName);

        return patterns.Where(pattern => !string.IsNullOrWhiteSpace(pattern)).Select(Create).ToArray();

        Regex Create(string pattern)
        {
            try
            {
                return new Regex(
                    pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);
            }
            catch (Exception exception) when (exception is ArgumentException or NotSupportedException)
            {
                throw new ArgumentException(
                    $"'{pattern}' is not a supported regular expression. {exception.Message}", propertyName, exception);
            }
        }
    }
}
