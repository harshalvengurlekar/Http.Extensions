namespace Http.Extensions.AspNetCore;

/// <summary>The settings of <c>GetClientIpAddress</c>.</summary>
/// <example>
/// <code>
/// builder.Services.Configure&lt;HttpExtensionsOptions&gt;(options => options.ClientIp.Headers = ["CF-Connecting-IP"]);
/// </code>
/// </example>
public sealed class ClientIpOptions
{
    /// <summary>
    /// The headers that can hold the client's IP address, in the order they are checked. Empty by default, which means
    /// that only the connection's remote IP address is used.
    /// </summary>
    /// <remarks>
    /// Only list headers that your proxy overwrites on every request. Clients can send any other header themselves,
    /// with any IP address.
    /// </remarks>
    public string[] Headers { get; set; } = [];
}
