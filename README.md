# Http.Extensions

Extension methods that turn common ASP.NET Core HTTP reads and actions into single calls, with no dependencies beyond .NET.

> **Status:** early development (`1.0.0-alpha`). Not on NuGet yet.

## Getting started

Requires .NET 10. Until the packages are published, reference the project:

```bash
dotnet add reference path/to/src/Http.Extensions.AspNetCore/Http.Extensions.AspNetCore.csproj
```

```csharp
using Http.Extensions.AspNetCore;
using Http.Extensions.Exceptions;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapGet("/theme", (HttpRequest request) =>
    request.TryGetCookie("theme", out var theme) ? theme : "light");

app.MapPost("/theme/{name}", (string name, HttpResponse response) =>
    response.SetCookie("theme", name, TimeSpan.FromDays(30)));

app.Run();
```

## Methods

| Method | On | Try version | Description |
|---|---|---|---|
| `GetHeader(name)` | `HttpRequest` | `TryGetHeader` | First value of a header |
| `GetQueryValue(key)` | `HttpRequest` | `TryGetQueryValue` | First value of a query parameter |
| `GetQueryValue<T>(key)` | `HttpRequest` | `TryGetQueryValue<T>` | Same, converted to `T` |
| `GetQueryEnum<T>(key)` | `HttpRequest` | `TryGetQueryEnum<T>` | Same, as an enum |
| `GetAllQueryValues()` | `HttpRequest` | | All query parameters, as a list of key-value pairs |
| `GetBearerToken()` | `HttpRequest` | `TryGetBearerToken` | Token from `Authorization: Bearer …` |
| `GetCookie(key)` | `HttpRequest` | `TryGetCookie` | Cookie value |
| `SetSessionCookie(key, value)` | `HttpResponse` | | Cookie with no expiry |
| `SetCookie(key, value, expiresIn)` | `HttpResponse` | | Cookie that expires |
| `SetCookie(key, value, options)` | `HttpResponse` | | Cookie with your own `CookieOptions` |
| `DeleteCookie(key)` | `HttpResponse` | | Removes a cookie |

A `Get` method throws when the value is missing or invalid. Its `Try` version returns `false` instead.

### Headers

```csharp
var tenant = request.GetHeader("X-Tenant-Id");

if (request.TryGetHeader("X-Request-Source", out var source))
{
    Console.WriteLine(source);
}
```

- Names are case-insensitive.
- A repeated header returns its first value. A comma list sent in one line is returned whole.
- An empty header returns `""`.

### Query parameters

```csharp
var search = request.GetQueryValue("q");
var id = request.GetQueryValue<Guid>("id");
var day = request.GetQueryEnum<DayOfWeek>("day");

// 1 if the parameter is missing or not a number
var page = request.TryGetQueryValue<int>("page", out var number) ? number : 1;

foreach (var (key, value) in request.GetAllQueryValues())
{
    Console.WriteLine($"{key} = {value}");
}
```

- Names are case-insensitive, and a repeated parameter returns its first value.
- `GetAllQueryValues` returns every value: `?id=1&id=2` gives two `id` entries. Without parameters, the list is empty.
- An empty parameter (`?q=` or `?q`) returns `""`. It can't be converted to a number, date or enum.
- `GetQueryValue<T>` works with any type that implements `IParsable<T>`: numbers, `bool`, `Guid`, dates and times, and your own types.
- Values are read with the invariant culture: `1.5` is one and a half, but `1,5` is 15.
- Enums are read by name (ignoring case) or number. Undefined values and comma lists are rejected.
- A `DateTime` with an offset is converted to UTC. A `DateTimeOffset` without an offset is read as UTC.
- In a URL, the `+` of an offset such as `+02:00` must be sent as `%2B`, because a plain `+` means a space.

### Bearer token

```csharp
var token = request.GetBearerToken();

if (request.TryGetBearerToken(out var optionalToken))
{
    Console.WriteLine(optionalToken.Length);
}
```

The token is **not validated**. That is the job of your authentication middleware.

### Reading cookies

```csharp
var theme = request.GetCookie("theme");

if (request.TryGetCookie("language", out var language))
{
    Console.WriteLine(language);
}
```

- Names are **case-sensitive**, and an empty cookie returns `""`. This differs from `Request.Cookies`.
- A repeated name returns the last non-empty value.
- The `Cookie` header is read directly, so changes that middleware makes to `Request.Cookies` are not seen.

### Writing cookies

```csharp
// No expiry: lasts for the browser session
response.SetSessionCookie("wizard-step", "2");

// Expires in 30 days
response.SetCookie("theme", "dark", TimeSpan.FromDays(30));

// Full control: the defaults below are not applied
response.SetCookie("consent", "yes", new()
{
    Secure = true,
    HttpOnly = true,
    SameSite = SameSiteMode.Strict,
    MaxAge = TimeSpan.FromDays(365),
    IsEssential = true,
});

response.DeleteCookie("theme");
```

- `expiresIn` must be at least one second.
- Values are URL-encoded, but not encrypted or signed.
- `DeleteCookie` uses the defaults. For a cookie set with another path or domain, use `response.Cookies.Delete(key, options)`.
- Writing throws once the response has started. Check `response.HasStarted` where that can happen.

## Cookie defaults

`SetSessionCookie`, `SetCookie(key, value, expiresIn)` and `DeleteCookie` use `HttpOnly`, `Secure`, `SameSite=Lax` and `Path=/`. To change them:

```csharp
builder.Services.Configure<HttpExtensionsOptions>(options =>
{
    options.Cookies.SameSite = SameSiteMode.Strict;
    options.Cookies.Domain = "example.com";
});
```

## Exceptions

All are in `Http.Extensions.Exceptions` and derive from `HttpExtensionsException`. Invalid arguments throw the standard .NET argument exceptions, also from `Try` methods.

| Exception | Thrown by | Details |
|---|---|---|
| `HeaderNotFoundException` | `GetHeader` | `HeaderName` |
| `QueryParameterNotFoundException` | `GetQueryValue`, `GetQueryValue<T>`, `GetQueryEnum<T>` | `ParameterName` |
| `ValueConversionException` | `GetQueryValue<T>`, `GetQueryEnum<T>` | `ValueSource`, `Value`, `TargetType` |
| `BearerTokenNotFoundException` | `GetBearerToken` | `Reason`: `HeaderMissing`, `NotBearerScheme` or `EmptyToken` |
| `CookieNotFoundException` | `GetCookie` | `CookieName` |
| `ResponseAlreadyStartedException` | Cookie writes and deletes | `Operation` |

```csharp
try
{
    Console.WriteLine(request.GetBearerToken().Length);
}
catch (BearerTokenNotFoundException exception)
{
    Console.WriteLine(exception.Reason);
}
```

## Building

```bash
dotnet build
dotnet test
```

## License

[MIT](LICENSE)
