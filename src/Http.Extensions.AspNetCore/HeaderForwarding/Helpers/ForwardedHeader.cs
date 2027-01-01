namespace Http.Extensions.AspNetCore.HeaderForwarding;

/// <summary>A header of the current request that must be forwarded.</summary>
/// <param name="Name">The header name.</param>
/// <param name="Values">The values. There are several if the header was sent more than once.</param>
/// <param name="ClientName">The client that gets the header; null for all clients.</param>
internal sealed record ForwardedHeader(string Name, string?[] Values, string? ClientName);
