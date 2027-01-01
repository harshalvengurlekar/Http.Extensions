namespace Http.Extensions.AspNetCore.HeaderForwarding;

/// <summary>Registered for each client that calls <c>AddHeaderForwarding()</c>, so that the rules can be checked.</summary>
/// <param name="Name">The client's name; null if forwarding is on for all clients.</param>
internal sealed record HeaderForwardingClient(string? Name);
