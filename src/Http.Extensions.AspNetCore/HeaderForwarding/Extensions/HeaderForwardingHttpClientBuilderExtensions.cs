using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;

namespace Http.Extensions.AspNetCore.HeaderForwarding;

/// <summary>Turns on header forwarding for HttpClients.</summary>
public static class HeaderForwardingHttpClientBuilderExtensions
{
    /// <summary>Lets a client send the headers that the rules forward to it.</summary>
    /// <remarks>
    /// <para>
    /// A header that the outgoing request already has is never changed. Outside an incoming request, such as in a
    /// background service, nothing is added.
    /// </para>
    /// <para>
    /// The headers are sent to every address that the client calls. Don't forward credentials to a client that also
    /// calls addresses you don't trust.
    /// </para>
    /// <para>To turn it on for all clients, use it in <c>ConfigureHttpClientDefaults</c>.</para>
    /// </remarks>
    /// <param name="builder">The client's builder.</param>
    /// <returns>The same builder, for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is null.</exception>
    /// <example>
    /// <code>
    /// builder.Services.AddHttpClient("PaymentsApi").AddHeaderForwarding();
    /// </code>
    /// </example>
    public static IHttpClientBuilder AddHeaderForwarding(this IHttpClientBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        HeaderForwardingServices.Register(builder.Services);
        builder.Services.AddSingleton(new HeaderForwardingClient(builder.Name));

        // AddHttpMessageHandler would be shorter, but it doesn't tell us the client's name, and builder.Name is null in
        // ConfigureHttpClientDefaults.
        builder.Services.Configure<HttpClientFactoryOptions>(
            builder.Name,
            options => options.HttpMessageHandlerBuilderActions.Add(AddHandler));

        return builder;
    }

    // HttpClientFactory calls this when it creates a client.
    private static void AddHandler(HttpMessageHandlerBuilder client)
    {
        var isAlreadyAdded = client.AdditionalHandlers.Any(handler => handler is HeaderForwardingHandler);

        if (!isAlreadyAdded)
        {
            var store = client.Services.GetRequiredService<HeaderForwardingStore>();
            client.AdditionalHandlers.Add(new HeaderForwardingHandler(store, client.Name ?? string.Empty));
        }
    }
}
