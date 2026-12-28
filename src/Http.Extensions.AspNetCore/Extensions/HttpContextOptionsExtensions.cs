using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Http.Extensions.AspNetCore;

internal static class HttpContextOptionsExtensions
{
    /// <summary>Returns the configured options, or the defaults if nothing is configured.</summary>
    public static HttpExtensionsOptions GetHttpExtensionsOptions(this HttpContext context) =>
        // RequestServices is null when there is no host, for example in unit tests.
        context.RequestServices?.GetService<IOptions<HttpExtensionsOptions>>()?.Value ?? new HttpExtensionsOptions();
}
