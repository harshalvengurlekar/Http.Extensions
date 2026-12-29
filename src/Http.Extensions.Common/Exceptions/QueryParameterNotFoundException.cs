using Http.Extensions.Common;

namespace Http.Extensions.Exceptions;

/// <summary>Thrown when a query parameter is not present.</summary>
/// <example>
/// <code>
/// catch (QueryParameterNotFoundException exception) { Log(exception.ParameterName); }
/// </code>
/// </example>
public sealed class QueryParameterNotFoundException : HttpExtensionsException
{
    /// <summary>Creates the exception.</summary>
    /// <param name="parameterName">The name of the missing query parameter.</param>
    public QueryParameterNotFoundException(string parameterName)
        : base(ExceptionMessages.QueryParameterNotFound(parameterName))
    {
        ParameterName = parameterName;
    }

    /// <summary>The name of the missing query parameter.</summary>
    public string ParameterName { get; }
}
