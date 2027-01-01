namespace Http.Extensions.AspNetCore.HeaderForwarding;

/// <summary>Adds the forwarded headers to each request that one HttpClient sends.</summary>
internal sealed class HeaderForwardingHandler : DelegatingHandler
{
    private readonly HeaderForwardingStore _store;
    private readonly string _clientName;

    public HeaderForwardingHandler(HeaderForwardingStore store, string clientName)
    {
        _store = store;
        _clientName = clientName;
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        AddForwardedHeaders(request);
        return base.SendAsync(request, cancellationToken);
    }

    // HttpClient.Send, the version without async, calls this one.
    protected override HttpResponseMessage Send(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        AddForwardedHeaders(request);
        return base.Send(request, cancellationToken);
    }

    private void AddForwardedHeaders(HttpRequestMessage request)
    {
        foreach (var header in _store.Headers)
        {
            var isForThisClient = header.ClientName is null || header.ClientName == _clientName;

            if (isForThisClient && !HasHeader(request, header.Name))
            {
                AddHeader(request, header);
            }
        }
    }

    // .NET keeps headers about the body, such as Content-Language, in request.Content.Headers, and all others in
    // request.Headers. That is why both methods below look in two places.
    private static bool HasHeader(HttpRequestMessage request, string name) =>
        request.Headers.NonValidated.Contains(name)
        || (request.Content is not null && request.Content.Headers.NonValidated.Contains(name));

    private static void AddHeader(HttpRequestMessage request, ForwardedHeader header)
    {
        var isAdded = request.Headers.TryAddWithoutValidation(header.Name, header.Values);

        if (!isAdded)
        {
            // A header about the body. Without a body, it is skipped.
            request.Content?.Headers.TryAddWithoutValidation(header.Name, header.Values);
        }
    }
}
