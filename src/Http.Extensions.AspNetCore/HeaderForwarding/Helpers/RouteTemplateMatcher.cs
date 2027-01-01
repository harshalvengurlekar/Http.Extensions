using Http.Extensions.Common;
using Http.Extensions.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.AspNetCore.Routing.Template;

namespace Http.Extensions.AspNetCore.HeaderForwarding;

/// <summary>Checks if the path of a request matches a route template, such as <c>v1/orders/{orderId:int}</c>.</summary>
internal sealed class RouteTemplateMatcher
{
    private readonly TemplateMatcher _pathMatcher;

    // The constraints, such as "int" in {orderId:int}, with the name of their parameter. ASP.NET Core's TemplateMatcher
    // ignores them, so we check them ourselves.
    private readonly List<(string ParameterName, IRouteConstraint Constraint)> _constraints;

    /// <exception cref="HeaderForwardingConfigurationException">The template is invalid.</exception>
    public RouteTemplateMatcher(string routeTemplate, ParameterPolicyFactory policyFactory)
    {
        try
        {
            var pattern = RoutePatternFactory.Parse(routeTemplate);

            _pathMatcher = new TemplateMatcher(new RouteTemplate(pattern), new RouteValueDictionary(pattern.Defaults));
            _constraints = GetConstraints(pattern, policyFactory);
        }
        // The first is for wrong syntax, and the others are for unknown or wrongly used constraints.
        catch (Exception exception) when (exception is RoutePatternException or InvalidOperationException or RouteCreationException)
        {
            throw new HeaderForwardingConfigurationException(
                ExceptionMessages.InvalidRouteTemplate(routeTemplate, exception.Message), exception);
        }
    }

    public bool IsMatch(HttpContext context)
    {
        // TryMatch fills this with the parameters, for example orderId = 42.
        var values = new RouteValueDictionary();

        if (!_pathMatcher.TryMatch(context.Request.Path, values))
        {
            return false;
        }

        foreach (var (parameterName, constraint) in _constraints)
        {
            if (!constraint.Match(context, route: null, parameterName, values, RouteDirection.IncomingRequest))
            {
                return false;
            }
        }

        return true;
    }

    private static List<(string ParameterName, IRouteConstraint Constraint)> GetConstraints(
        RoutePattern pattern,
        ParameterPolicyFactory policyFactory)
    {
        var constraints = new List<(string, IRouteConstraint)>();

        // "Policy" is ASP.NET Core's word for everything after the colon. Most policies are constraints.
        foreach (var (parameterName, policies) in pattern.ParameterPolicies)
        {
            foreach (var policy in policies)
            {
                if (policyFactory.Create(pattern.GetParameter(parameterName), policy) is IRouteConstraint constraint)
                {
                    constraints.Add((parameterName, constraint));
                }
            }
        }

        return constraints;
    }
}
