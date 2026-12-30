namespace Http.Extensions.AspNetCore;

/// <summary>The settings of Http.Extensions. Configuring them is optional.</summary>
/// <example>
/// <code>
/// builder.Services.Configure&lt;HttpExtensionsOptions&gt;(options => options.Cookies.Domain = "example.com");
/// </code>
/// </example>
public sealed class HttpExtensionsOptions
{
    /// <summary>Where the client's IP address is read from.</summary>
    public ClientIpOptions ClientIp { get; } = new();

    /// <summary>Extra keywords and regular expressions for the built-in device detection.</summary>
    public DeviceDetectionOptions DeviceDetection { get; } = new();

    /// <summary>The defaults used when setting and deleting cookies.</summary>
    public CookieDefaultsOptions Cookies { get; } = new();
}
