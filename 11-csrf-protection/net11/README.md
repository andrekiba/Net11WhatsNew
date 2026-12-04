# 11 - Automatic cross-origin (CSRF) protection

**Takeaway:** a .NET 11 app rejects cross-site form posts out of the box,
using the `Sec-Fetch-Site` and `Origin` headers that browsers already send.
No antiforgery token, no token endpoint, no setup.

## Before and after

A feedback form posts a comment to a Minimal API endpoint that binds it with
`[FromForm]`. A malicious page on another site must not be able to submit that
form with the visitor's cookies. Compare
[`net10/Program.cs`](../net10/Program.cs) with [`net11/Program.cs`](Program.cs).

Before, protection is token-based. The app calls `AddAntiforgery()` and
`UseAntiforgery()`, exposes an endpoint that issues a token for the form's
hidden field, and every post must send the token back together with its
cookie. A form endpoint without `UseAntiforgery()` answers 500.

After, the endpoint is all there is. `WebApplication` injects
`CsrfProtectionMiddleware`, which validates endpoints that bind form data
(`[FromForm]`, `IFormFile`, `IFormCollection`). A request is allowed when the
browser says it is same-origin or a user-initiated navigation, or when it
carries no browser headers at all. A cross-site request is rejected with 400.

Each program hosts the API on a free loopback port and posts the form three
times with `HttpClient`, setting the browser headers by hand to simulate a
same-origin page, a page on `https://evil.example` and a non-browser client.
Nothing leaves the machine.

[Before project](../net10/CsrfProtectionBefore.csproj) uses .NET 10 / C# 14;
[after project](CsrfProtectionAfter.csproj) uses .NET 11 / C# 15.

## Run

From the **repository root**, after building the solution:

```powershell
dotnet run --project .\11-csrf-protection\net10 --configuration Debug --no-build --no-restore
dotnet run --project .\11-csrf-protection\net11 --configuration Debug --no-build --no-restore
```

Before prints:

```text
Same-origin form -> 200 Thanks for: Great talk
Cross-site form -> 400
Non-browser client -> 400
```

After prints the same first two lines, then:

```text
Non-browser client -> 200 Thanks for: Great talk
```

## Show it live

1. Compare the setup: `AddAntiforgery()`, `UseAntiforgery()` and the
   `/feedback/form` token endpoint disappear.
2. Compare the client: no cookie container, no token request, no hidden
   `__RequestVerificationToken` field.
3. Run both. The cross-site post is rejected in both versions.
4. Point to the last line. A CSRF attack abuses the cookies a **browser**
   attaches automatically. A client that sends no browser headers is not a
   browser, so .NET 11 lets it through; before, it also had to fetch a token.
   CSRF protection is not authentication: protect the endpoint as usual.

## Limitations

Only endpoints that bind form data are validated. A plain `MapPost` that reads
JSON, or a plain MVC `[HttpPost]`, passes through; a browser cannot send a
cross-origin `application/json` request without a CORS preflight. Opt an endpoint in with
form binding or `[ValidateAntiForgeryToken]`, and out with
`.DisableAntiforgery()` (Minimal APIs) or `[IgnoreAntiforgeryToken]` (MVC).

`same-site` counts as cross-origin: a form on `app.example.com` posting to
`api.example.com` is rejected too. Older browsers without `Sec-Fetch-Site` fall
back to comparing `Origin` with the request host. A rejected request gets a 400
with an empty body. To change the rules, register your own `ICsrfProtection`.
Token-based antiforgery still works and can be used alongside.

The demo sets `Sec-Fetch-Site` and `Origin` by hand. A real page cannot forge
them, because the browser sets them; a non-browser client can send anything,
but it does not have the visitor's cookies.

Sources: [Automatic cross-origin (CSRF) protection](https://github.com/dotnet/core/blob/main/release-notes/11.0/preview/preview6/aspnetcore.md#automatic-cross-origin-csrf-protection),
[Preview 7: default CSRF middleware only validates opted-in endpoints](https://github.com/dotnet/core/blob/main/release-notes/11.0/preview/preview7/aspnetcore.md#breaking-changes),
[Fetch Metadata: Sec-Fetch-Site](https://developer.mozilla.org/en-US/docs/Web/HTTP/Reference/Headers/Sec-Fetch-Site).

[Back to the demo index](../../README.md)
