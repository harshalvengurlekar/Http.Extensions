namespace Http.Extensions.AspNetCore;

/// <summary>The type of device that sent a request.</summary>
/// <example>
/// <code>
/// if (request.GetDeviceType() == DeviceType.Mobile) { ShowMobileMenu(); }
/// </code>
/// </example>
public enum DeviceType
{
    /// <summary>The device was not recognized, for example because the request was sent by a tool or another service.</summary>
    Unknown = 0,

    /// <summary>A desktop or laptop computer.</summary>
    Desktop = 1,

    /// <summary>A phone.</summary>
    Mobile = 2,

    /// <summary>A tablet or e-reader.</summary>
    Tablet = 3,

    /// <summary>A crawler or another automated client that identifies itself as one.</summary>
    Bot = 4,
}
