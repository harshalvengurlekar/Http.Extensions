using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Http.Extensions.AspNetCore.HeaderForwarding;

/// <summary>Adds header forwarding rules to endpoints.</summary>
/// <remarks>They are combined with the rules in <see cref="HeaderForwardingOptions"/>.</remarks>
public static class HeaderForwardingEndpointConventionBuilderExtensions
{
    /// <summary>Forwards headers from requests to this endpoint to a named client.</summary>
    /// <typeparam name="TBuilder">The type of the endpoint's builder.</typeparam>
    /// <param name="builder">The endpoint or group of endpoints.</param>
    /// <param name="clientName">The name that was passed to <c>AddHttpClient</c>. It is case-sensitive.</param>
    /// <param name="headerNames">The header names.</param>
    /// <returns>The same builder, for chaining.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="builder"/>, <paramref name="clientName"/> or <paramref name="headerNames"/> is null.
    /// </exception>
    /// <example>
    /// <code>
    /// app.MapGet("v1/orders/{orderId}", handler).ForwardHeadersTo("PaymentsApi", "X-Tenant-Id");
    /// </code>
    /// </example>
    public static TBuilder ForwardHeadersTo<TBuilder>(this TBuilder builder, string clientName, params string[] headerNames)
        where TBuilder : IEndpointConventionBuilder
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(clientName);
        ArgumentNullException.ThrowIfNull(headerNames);

        // Metadata is data that is attached to an endpoint. HeaderForwardingMiddleware reads it.
        return builder.WithMetadata(new HeaderForwardingRule(headerNames, clientName));
    }

    /// <summary>Forwards headers from requests to this endpoint to a typed client.</summary>
    /// <typeparam name="TClient">The type that was passed to <c>AddHttpClient</c>.</typeparam>
    /// <param name="builder">The endpoint.</param>
    /// <param name="headerNames">The header names.</param>
    /// <returns>The same builder, for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> or <paramref name="headerNames"/> is null.</exception>
    /// <example>
    /// <code>
    /// app.MapGet("v1/shipments/{id}", handler).ForwardHeadersToClient&lt;ShippingClient&gt;("X-Tenant-Id");
    /// </code>
    /// </example>
    public static RouteHandlerBuilder ForwardHeadersToClient<TClient>(
        this RouteHandlerBuilder builder,
        params string[] headerNames)
        where TClient : class =>
        builder.ForwardHeadersTo(TypedClientName.Get<TClient>(), headerNames);

    /// <summary>Forwards headers from requests to this group of endpoints to a typed client.</summary>
    /// <typeparam name="TClient">The type that was passed to <c>AddHttpClient</c>.</typeparam>
    /// <param name="builder">The group of endpoints.</param>
    /// <param name="headerNames">The header names.</param>
    /// <returns>The same builder, for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> or <paramref name="headerNames"/> is null.</exception>
    /// <example>
    /// <code>
    /// var shipments = app.MapGroup("v1/shipments").ForwardHeadersToClient&lt;ShippingClient&gt;("X-Tenant-Id");
    /// </code>
    /// </example>
    public static RouteGroupBuilder ForwardHeadersToClient<TClient>(
        this RouteGroupBuilder builder,
        params string[] headerNames)
        where TClient : class =>
        builder.ForwardHeadersTo(TypedClientName.Get<TClient>(), headerNames);

    /// <summary>Forwards headers from requests to these endpoints, such as controllers, to a typed client.</summary>
    /// <remarks>
    /// This returns the general <see cref="IEndpointConventionBuilder"/>, so call it after the methods that need the
    /// specific type of the builder.
    /// </remarks>
    /// <typeparam name="TClient">The type that was passed to <c>AddHttpClient</c>.</typeparam>
    /// <param name="builder">The endpoints.</param>
    /// <param name="headerNames">The header names.</param>
    /// <returns>The same builder, for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> or <paramref name="headerNames"/> is null.</exception>
    /// <example>
    /// <code>
    /// app.MapControllers().ForwardHeadersToClient&lt;ShippingClient&gt;("X-Tenant-Id");
    /// </code>
    /// </example>
    public static IEndpointConventionBuilder ForwardHeadersToClient<TClient>(
        this IEndpointConventionBuilder builder,
        params string[] headerNames)
        where TClient : class =>
        builder.ForwardHeadersTo(TypedClientName.Get<TClient>(), headerNames);
}
