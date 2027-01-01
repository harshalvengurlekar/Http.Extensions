namespace Http.Extensions.AspNetCore.HeaderForwarding;

/// <summary>Remembers the headers to forward while a request is handled.</summary>
/// <remarks>
/// There is one store for the whole app, but each request only sees its own headers. That is what
/// <see cref="AsyncLocal{T}"/> does: its value belongs to the async code that set it, and to everything that code calls.
/// </remarks>
internal sealed class HeaderForwardingStore
{
    private readonly AsyncLocal<Box?> _box = new();

    /// <summary>The headers of the current request. Empty outside a request.</summary>
    public IReadOnlyList<ForwardedHeader> Headers => _box.Value?.Headers ?? [];

    public void Set(IReadOnlyList<ForwardedHeader> headers) => _box.Value = new Box { Headers = headers };

    /// <summary>Removes the headers, also for background work that the request started.</summary>
    public void Clear()
    {
        if (_box.Value is { } box)
        {
            box.Headers = [];
        }
    }

    // Why a box? Background work gets its own copy of the AsyncLocal, which we can't reach when the request ends.
    // But that copy points to the same box, so emptying the box works everywhere.
    private sealed class Box
    {
        // Volatile: other threads see the change immediately.
        private volatile IReadOnlyList<ForwardedHeader> _headers = [];

        public IReadOnlyList<ForwardedHeader> Headers
        {
            get => _headers;
            set => _headers = value;
        }
    }
}
