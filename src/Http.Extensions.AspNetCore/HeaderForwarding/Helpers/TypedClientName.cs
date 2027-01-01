using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;

namespace Http.Extensions.AspNetCore.HeaderForwarding;

internal static class TypedClientName
{
    /// <summary>Returns the name that <c>AddHttpClient&lt;TClient&gt;()</c> gives to a client.</summary>
    // The naming code is internal to HttpClientFactory, so this registers the client in a temporary collection.
    [UnconditionalSuppressMessage(
        "Trimming", "IL2091", Justification = "Only the name is read. The client is never created from this collection.")]
    public static string Get<TClient>()
        where TClient : class =>
        new ServiceCollection().AddHttpClient<TClient>().Name;
}
