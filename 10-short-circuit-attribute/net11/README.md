# 10 - Short-circuit endpoints with an attribute

**Takeaway:** `[ShortCircuit]` runs an endpoint right after routing and skips
the rest of the middleware pipeline. The attribute is new in .NET 11 and,
unlike the `.ShortCircuit()` call, it works on MVC controllers too.

## Before and after

Some endpoints need nothing from the pipeline: a health check, `robots.txt`.
Running authentication, CORS or tenant middleware for them is wasted work.
Compare [`net10/Program.cs`](../net10/Program.cs) with
[`net11/Program.cs`](Program.cs).

Both programs register one middleware that adds an `X-Pipeline` header to every
response it sees. It stands in for the real middleware an app would have. The
client prints whether the header came back.

Before, the Minimal API `/health` endpoint can already skip the pipeline with
`.ShortCircuit()`, a convention available since .NET 8. `RobotsController` has
no such switch: attribute-routed controllers have no per-controller or
per-action way to opt in, so `/robots.txt` runs every middleware.

After, the same attribute marks both: `[ShortCircuit] () => "Healthy"` on the
lambda and `[ShortCircuit]` on the controller. `/sessions` is unchanged and
still runs the middleware.

Each program hosts the API on a free loopback port, calls it with `HttpClient`,
prints the results and stops. Nothing leaves the machine.

[Before project](../net10/ShortCircuitBefore.csproj) uses .NET 10 / C# 14;
[after project](ShortCircuitAfter.csproj) uses .NET 11 / C# 15.

## Run

From the **repository root**, after building the solution:

```powershell
dotnet run --project .\10-short-circuit-attribute\net10 --configuration Debug --no-build --no-restore
dotnet run --project .\10-short-circuit-attribute\net11 --configuration Debug --no-build --no-restore
```

Before prints:

```text
GET /sessions -> 200 Runtime Async, Union types (middleware ran)
GET /health -> 200 Healthy (middleware skipped)
GET /robots.txt -> 200 User-agent: * Disallow: (middleware ran)
```

After prints the same first two lines, then:

```text
GET /robots.txt -> 200 User-agent: * Disallow: (middleware skipped)
```

## Show it live

1. Show the middleware and explain that its header proves it ran.
2. Compare `/health`: `.ShortCircuit()` before, `[ShortCircuit]` after. Same
   behavior, now declared on the handler.
3. Compare `RobotsController`: the only change is `[ShortCircuit]`.
4. Run both and point to the last line: the controller now skips the
   middleware as well.

## Limitations

A short-circuited endpoint executes inside the routing middleware. Only the
middleware **after** routing is skipped. `WebApplication` adds routing at the
start of the pipeline unless you call `UseRouting()` yourself; middleware
placed before an explicit `UseRouting()` still runs.

Skipping middleware also skips what it enforces. An endpoint that combines
`[ShortCircuit]` with `[Authorize]` or `RequireCors(...)` throws
`InvalidOperationException` at request time, which becomes a 500. A fallback
authorization policy is **not** applied, because the authorization middleware
never runs: a short-circuited endpoint is public. Keep the attribute for
endpoints that need no authentication, CORS or other middleware.

`[ShortCircuit(410)]` also sets the status code before the handler runs. The
`.ShortCircuit()` convention and `MapShortCircuit(404, "robots.txt")`, which
answers a path with a status code and no handler, keep working unchanged. On
`MapControllers()` the convention applies to every controller at once.

Sources: [Short-circuit endpoints with an attribute](https://github.com/dotnet/core/blob/main/release-notes/11.0/preview/preview6/aspnetcore.md#short-circuit-endpoints-with-an-attribute),
[What's new in ASP.NET Core in .NET 11](https://learn.microsoft.com/en-us/aspnet/core/release-notes/aspnetcore-11),
[Short-circuit middleware after routing](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/routing#short-circuit-middleware-after-routing).

[Back to the demo index](../../README.md)
