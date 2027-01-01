using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Http.Extensions.AspNetCore.HeaderForwarding;

internal static class HeaderForwardingServices
{
    /// <summary>Registers what header forwarding needs. Calling it more than once is fine.</summary>
    public static void Register(IServiceCollection services)
    {
        services.AddRoutingCore(); // to read route templates
        services.TryAddSingleton<HeaderForwardingStore>();
    }
}
