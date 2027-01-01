namespace Http.Extensions.AspNetCore.HeaderForwarding;

/// <summary>Chooses the client of a route rule. Created by <see cref="HeaderForwardingOptions.ForRoute"/>.</summary>
/// <example>
/// <code>
/// options.ForRoute("v1/orders/{orderId}").ToClient("PaymentsApi").Headers("X-Tenant-Id");
/// </code>
/// </example>
public sealed class HeaderForwardingRouteBuilder
{
    private readonly HeaderForwardingOptions _options;
    private readonly string _routeTemplate;

    internal HeaderForwardingRouteBuilder(HeaderForwardingOptions options, string routeTemplate)
    {
        _options = options;
        _routeTemplate = routeTemplate;
    }

    /// <summary>Chooses a named client.</summary>
    /// <param name="clientName">The name that was passed to <c>AddHttpClient</c>. It is case-sensitive.</param>
    /// <returns>A builder to choose the headers with.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="clientName"/> is null.</exception>
    /// <example>
    /// <code>
    /// options.ForRoute("v1/orders/{orderId}").ToClient("PaymentsApi").Headers("X-Tenant-Id");
    /// </code>
    /// </example>
    public HeaderForwardingClientBuilder ToClient(string clientName)
    {
        ArgumentNullException.ThrowIfNull(clientName);
        return new HeaderForwardingClientBuilder(_options, _routeTemplate, clientName);
    }

    /// <summary>Chooses a typed client.</summary>
    /// <remarks>If the client was added with its own name, use <see cref="ToClient(string)"/> with that name.</remarks>
    /// <typeparam name="TClient">
    /// The type that was passed to <c>AddHttpClient</c>. For <c>AddHttpClient&lt;TClient, TImplementation&gt;</c>, the first one.
    /// </typeparam>
    /// <returns>A builder to choose the headers with.</returns>
    /// <example>
    /// <code>
    /// options.ForRoute("v1/shipping/{**path}").ToClient&lt;ShippingClient&gt;().Headers("X-Tenant-Id");
    /// </code>
    /// </example>
    public HeaderForwardingClientBuilder ToClient<TClient>()
        where TClient : class =>
        ToClient(TypedClientName.Get<TClient>());
}
