using Microsoft.AspNetCore.Http;

namespace Http.Extensions.AspNetCore;

/// <summary>The defaults used by <c>SetSessionCookie</c>, <c>SetCookie</c> and <c>DeleteCookie</c>.</summary>
/// <remarks>They don't apply to the <c>SetCookie</c> overload that takes <c>CookieOptions</c>.</remarks>
/// <example>
/// <code>
/// builder.Services.Configure&lt;HttpExtensionsOptions&gt;(options => options.Cookies.SameSite = SameSiteMode.Strict);
/// </code>
/// </example>
public sealed class CookieDefaultsOptions
{
    /// <summary>Hides the cookie from JavaScript. True by default.</summary>
    public bool HttpOnly { get; set; } = true;

    /// <summary>Sends the cookie over HTTPS only. True by default.</summary>
    public bool Secure { get; set; } = true;

    /// <summary>The SameSite mode. <see cref="SameSiteMode.Lax"/> by default.</summary>
    public SameSiteMode SameSite { get; set; } = SameSiteMode.Lax;

    /// <summary>The path of the cookie. <c>/</c> by default.</summary>
    public string Path { get; set; } = "/";

    /// <summary>The domain of the cookie. Null by default, which means the current host only.</summary>
    public string? Domain { get; set; }
}
