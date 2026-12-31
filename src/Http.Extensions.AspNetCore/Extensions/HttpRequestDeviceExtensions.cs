using Http.Extensions.Exceptions;
using Microsoft.AspNetCore.Http;

namespace Http.Extensions.AspNetCore;

/// <summary>Device type readers for <see cref="HttpRequest"/>.</summary>
public static class HttpRequestDeviceExtensions
{
    /// <summary>Returns the type of device that sent the request.</summary>
    /// <remarks>
    /// <para>
    /// Uses the registered <see cref="IDeviceDetector"/>, or the built-in one, which reads the User-Agent and
    /// Sec-CH-UA-Mobile headers. The result is kept for the rest of the request.
    /// </para>
    /// <para>
    /// The result is a best guess, because clients can send any User-Agent. With the built-in detector, iPads with
    /// iPadOS 13 or later are usually <see cref="DeviceType.Desktop"/>, because Safari sends the User-Agent of a Mac.
    /// Android devices that don't send <c>Mobile</c>, such as TVs and some apps on phones, are
    /// <see cref="DeviceType.Tablet"/>.
    /// </para>
    /// </remarks>
    /// <param name="request">The request to read.</param>
    /// <returns>The device type; <see cref="DeviceType.Unknown"/> if the device is not recognized.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="request"/> is null.</exception>
    /// <exception cref="DeviceTypeNotDetectedException">The request has no User-Agent or Client Hint headers.</exception>
    /// <example>
    /// <code>
    /// var deviceType = request.GetDeviceType();
    /// </code>
    /// </example>
    public static DeviceType GetDeviceType(this HttpRequest request) =>
        DeviceTypeResolver.TryResolve(request, out var deviceType) ? deviceType : throw new DeviceTypeNotDetectedException();

    /// <summary>Gets the type of device that sent the request, if it has headers to detect it from.</summary>
    /// <remarks>The device type is detected as in <see cref="GetDeviceType(HttpRequest)"/>.</remarks>
    /// <param name="request">The request to read.</param>
    /// <param name="deviceType">
    /// The device type; <see cref="DeviceType.Unknown"/> if the device is not recognized or there are no device headers.
    /// </param>
    /// <returns>
    /// True if the request has a User-Agent or Client Hint header, even if the device is not recognized.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="request"/> is null.</exception>
    /// <example>
    /// <code>
    /// if (request.TryGetDeviceType(out var deviceType)) { Use(deviceType); }
    /// </code>
    /// </example>
    public static bool TryGetDeviceType(this HttpRequest request, out DeviceType deviceType) =>
        DeviceTypeResolver.TryResolve(request, out deviceType);
}
