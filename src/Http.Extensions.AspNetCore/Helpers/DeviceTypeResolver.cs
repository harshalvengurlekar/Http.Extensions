using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Http.Extensions.AspNetCore;

// Does the work behind HttpRequestDeviceExtensions, which holds the public API and its XML docs.
internal static class DeviceTypeResolver
{
    private static readonly object CacheKey = new();

    private static readonly string[] DeviceHeaders =
        ["User-Agent", "Sec-CH-UA", "Sec-CH-UA-Mobile", "Sec-CH-UA-Platform"];

    public static bool TryResolve(HttpRequest request, out DeviceType deviceType)
    {
        ArgumentNullException.ThrowIfNull(request);

        var context = request.HttpContext;

        if (context.Items.TryGetValue(CacheKey, out var cached) && cached is DeviceType cachedType)
        {
            deviceType = cachedType;
            return true;
        }

        // Checked here and not in the detector, so that custom detectors behave the same.
        if (!DeviceHeaders.Any(header => request.TryGetHeader(header, out var value) && !string.IsNullOrWhiteSpace(value)))
        {
            deviceType = DeviceType.Unknown;
            return false;
        }

        // RequestServices is null when there is no host, for example in unit tests.
        var detector = context.RequestServices?.GetService<IDeviceDetector>() ?? DefaultDeviceDetector.Instance;

        deviceType = detector.Detect(request);
        context.Items[CacheKey] = deviceType;
        return true;
    }
}
