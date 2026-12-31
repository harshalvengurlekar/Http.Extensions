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
| `GetClientIpAddress()` | `HttpRequest` | `TryGetClientIpAddress` | IP address of the client |
| `GetDeviceType()` | `HttpRequest` | `TryGetDeviceType` | `Desktop`, `Mobile`, `Tablet`, `Bot` or `Unknown` |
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

### Client IP address

```csharp
var ipAddress = request.GetClientIpAddress();

if (request.TryGetClientIpAddress(out var optionalIpAddress))
{
    Console.WriteLine(optionalIpAddress);
}
```

By default this is the connection's remote IP address. Behind a proxy, that is the proxy's address, so list the headers in which your proxy sends the client's:

```csharp
builder.Services.Configure<HttpExtensionsOptions>(options =>
{
    options.ClientIp.Headers = ["CF-Connecting-IP", "X-Forwarded-For"];
});
```

- Headers are checked in order, and the first valid IP address is returned. If none of them is present, the remote IP address is used.
- If headers are present but none is valid, `GetClientIpAddress` throws. It doesn't fall back to the remote IP address.
- In a comma list, only the first entry is used. Ports are removed, and `::ffff:1.2.3.4` is returned as `1.2.3.4`.

> **Security:** only list headers that your proxy **overwrites**. Many proxies add to the `X-Forwarded-For` that the client sent, so its first entry can be faked. In that case, leave `Headers` empty and use ASP.NET Core's [forwarded headers middleware](https://learn.microsoft.com/aspnet/core/host-and-deploy/proxy-load-balancer), which updates the remote IP address from trusted proxies only.

### Device type

```csharp
var deviceType = request.GetDeviceType();

if (request.TryGetDeviceType(out var type) && type == DeviceType.Mobile)
{
    Console.WriteLine("Sent from a phone");
}
```

- The type is detected from the `User-Agent` and `Sec-CH-UA-Mobile` headers, once per request. It is a best guess, because clients can send any `User-Agent`.
- A device that isn't recognized, such as `curl`, is `Unknown`. `GetDeviceType` only throws if the request has no `User-Agent` or Client Hint headers at all.
- iPads with iPadOS 13 or later are usually `Desktop`, because Safari sends the `User-Agent` of a Mac.
- Android devices that don't send `Mobile`, such as TVs and some apps on phones, are `Tablet`.

To recognize more devices, or to correct a result, add your own keywords or regular expressions:

```csharp
builder.Services.Configure<HttpExtensionsOptions>(options =>
{
    options.DeviceDetection.BotKeywords = ["UptimeChecker"];
    options.DeviceDetection.MobileKeywords = ["Dalvik"]; // Android apps
    options.DeviceDetection.TabletPatterns = [@"\bWH-\d{4}\b"]; // for example WH-1234
});
```

- `Bot`, `Tablet`, `Mobile` and `Desktop` each have a `Keywords` and a `Patterns` list.
- A keyword is plain text that the `User-Agent` contains. A pattern is a regular expression that matches any part of it. Both ignore case.
- Patterns use .NET's `NonBacktracking` mode, so no `User-Agent` can make them slow. It doesn't support lookarounds (`(?<!…)`, `(?=…)`), backreferences and atomic groups. An unsupported pattern throws `ArgumentException` when the options are first used, or at startup if you add `builder.Services.AddOptions<HttpExtensionsOptions>().ValidateOnStart()`.
- Both are checked before the built-in rules, in the order bot, tablet, mobile, desktop.

To replace the detection completely, implement `IDeviceDetector` and register it:

```csharp
builder.Services.AddSingleton<IDeviceDetector, MyDeviceDetector>();
```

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
| `InvalidClientIpAddressException` | `GetClientIpAddress` | `InvalidValues` |
| `ClientIpAddressNotFoundException` | `GetClientIpAddress` | `CheckedHeaders` |
| `DeviceTypeNotDetectedException` | `GetDeviceType` | |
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
