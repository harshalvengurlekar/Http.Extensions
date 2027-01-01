using Microsoft.Extensions.DependencyInjection;

namespace Http.Extensions.AspNetCore.HeaderForwarding;

/// <summary>Registers header forwarding.</summary>
public static class HeaderForwardingServiceCollectionExtensions
{
    /// <summary>Adds header forwarding, with the rules for which headers go to which clients.</summary>
    /// <remarks>
    /// <para>
    /// Also call <c>AddHeaderForwarding()</c> on each client, and <c>app.UseHttpHeaderForwarding()</c>. Without the latter,
    /// nothing is forwarded.
    /// </para>
    /// <para>If this is called more than once, the rules are combined.</para>
    /// </remarks>
    /// <param name="services">The services to add to.</param>
    /// <param name="configure">Adds the rules.</param>
    /// <returns>The same services, for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> or <paramref name="configure"/> is null.</exception>
    /// <example>
    /// <code>
    /// builder.Services.AddHttpHeaderForwarding(options =>
    /// {
    ///     options.Global("X-Correlation-ID");
    ///     options.ForRoute("v1/orders/{orderId}").ToClient("PaymentsApi").Headers("X-Tenant-Id");
    /// });
    /// </code>
    /// </example>
    public static IServiceCollection AddHttpHeaderForwarding(
        this IServiceCollection services,
        Action<HeaderForwardingOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);

        HeaderForwardingServices.Register(services);
        return services.Configure(configure);
    }
}
