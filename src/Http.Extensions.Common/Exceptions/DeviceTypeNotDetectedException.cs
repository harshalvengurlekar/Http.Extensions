using Http.Extensions.Common;

namespace Http.Extensions.Exceptions;

/// <summary>Thrown when a request has no headers from which the device type can be detected.</summary>
/// <example>
/// <code>
/// catch (DeviceTypeNotDetectedException exception) { Log(exception.Message); }
/// </code>
/// </example>
public sealed class DeviceTypeNotDetectedException : HttpExtensionsException
{
    /// <summary>Creates the exception.</summary>
    public DeviceTypeNotDetectedException()
        : base(ExceptionMessages.DeviceTypeNotDetected)
    {
    }
}
