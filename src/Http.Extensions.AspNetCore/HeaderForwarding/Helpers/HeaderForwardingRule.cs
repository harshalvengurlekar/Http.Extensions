namespace Http.Extensions.AspNetCore.HeaderForwarding;

/// <summary>One rule: which headers go to which client, and for which requests.</summary>
/// <param name="HeaderNames">The headers to forward.</param>
/// <param name="ClientName">The client that gets them; null for all clients.</param>
/// <param name="RouteTemplate">
/// The paths that the rule is for; null for a global rule, or a rule on an endpoint, which is stored on that endpoint.
/// </param>
internal sealed record HeaderForwardingRule(string[] HeaderNames, string? ClientName = null, string? RouteTemplate = null);
