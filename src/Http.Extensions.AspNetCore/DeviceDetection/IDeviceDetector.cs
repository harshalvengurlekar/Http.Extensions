using Microsoft.AspNetCore.Http;

namespace Http.Extensions.AspNetCore;

/// <summary>Detects the device type of a request. Register your own to replace the built-in one.</summary>
/// <example>
/// <code>
/// builder.Services.AddSingleton&lt;IDeviceDetector, MyDeviceDetector&gt;();
/// </code>
/// </example>
public interface IDeviceDetector
{
    /// <summary>Detects the device type of a request.</summary>
    /// <remarks>
    /// Called at most once per request, unless it throws, and only if the request has a User-Agent or Client Hint header.
    /// </remarks>
    /// <param name="request">The request to read.</param>
    /// <returns>The device type; <see cref="DeviceType.Unknown"/> if it can't be recognized.</returns>
    DeviceType Detect(HttpRequest request);
}
