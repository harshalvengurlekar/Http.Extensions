using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Http.Extensions.AspNetCore.HeaderForwarding;

/// <summary>Finds the headers to forward in each incoming request.</summary>
/// <remarks>
/// How header forwarding works:
/// <list type="number">
/// <item>When the app starts, <see cref="HeaderForwardingValidator"/> checks the rules.</item>
/// <item>When a request comes in, this middleware puts the headers to forward in the <see cref="HeaderForwardingStore"/>.</item>
/// <item>When the app calls another service, <see cref="HeaderForwardingHandler"/> adds them to the outgoing request.</item>
/// <item>When the request ends, this middleware clears the store.</item>
/// </list>
/// </remarks>
internal sealed class HeaderForwardingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly HeaderForwardingStore _store;
    private readonly List<HeaderForwardingRule> _globalRules = [];
    private readonly List<(RouteTemplateMatcher Matcher, HeaderForwardingRule Rule)> _routeRules = [];

    public HeaderForwardingMiddleware(
        RequestDelegate next,
        HeaderForwardingStore store,
        HeaderForwardingOptions options,
        ParameterPolicyFactory policyFactory)
    {
        _next = next;
        _store = store;

        foreach (var rule in options.Rules)
        {
            if (rule.RouteTemplate is null)
            {
                _globalRules.Add(rule);
            }
            else
            {
                _routeRules.Add((new RouteTemplateMatcher(rule.RouteTemplate, policyFactory), rule));
            }
        }
    }

    public async Task InvokeAsync(HttpContext context)
    {
        _store.Set(GetHeadersToForward(context));

        try
        {
            await _next(context);
        }
        finally
        {
            _store.Clear();
        }
    }

    private List<ForwardedHeader> GetHeadersToForward(HttpContext context)
    {
        var headers = new List<ForwardedHeader>();

        foreach (var rule in GetRules(context))
        {
            foreach (var name in rule.HeaderNames)
            {
                if (context.Request.Headers.TryGetValue(name, out var values))
                {
                    headers.Add(new ForwardedHeader(name, values.ToArray(), rule.ClientName));
                }
            }
        }

        return headers;
    }

    /// <summary>Returns all rules that apply to the request.</summary>
    private List<HeaderForwardingRule> GetRules(HttpContext context)
    {
        var rules = new List<HeaderForwardingRule>(_globalRules);

        foreach (var (matcher, rule) in _routeRules)
        {
            if (matcher.IsMatch(context))
            {
                rules.Add(rule);
            }
        }

        // Rules that were added to the endpoint with ForwardHeadersTo
        if (context.GetEndpoint() is { } endpoint)
        {
            rules.AddRange(endpoint.Metadata.GetOrderedMetadata<HeaderForwardingRule>());
        }

        return rules;
    }
}
