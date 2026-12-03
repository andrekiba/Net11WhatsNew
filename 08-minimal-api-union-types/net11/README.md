# 08 - Union types in Minimal APIs

**Takeaway:** a Minimal API endpoint can bind a C# 15 union straight from the
JSON body: clients send the plain shape of one case, with no `$type`
discriminator and no shared base class.

## Before and after

A booking request is either a specific seat (`{"seat":12}`) or a zone
(`{"zone":"Front"}`). Compare [`net10/Program.cs`](../net10/Program.cs) with
[`net11/Program.cs`](Program.cs).

Before, the alternatives must inherit from an abstract `BookingRequest`, and
the base lists every case with `[JsonDerivedType]`. System.Text.Json can only
pick the case from a **discriminator**, so the client must send
`{"$type":"seat","seat":12}`. The handler's `switch` needs a throwing fallback
because the base class is open.

After, `public union BookingRequest(SeatRequest, ZoneRequest);` names the
cases, which no longer inherit from anything. The client sends the plain shape.
`[JsonUnion(TypeClassifier = typeof(JsonUnionTypeStructuralClassifier))]` picks
the case from the JSON properties, and the handler's `switch` is exhaustive
without a fallback. The endpoint itself needs no ASP.NET-specific
configuration.

Each program hosts the API on a free loopback port, calls it with `HttpClient`,
prints the results and stops. Nothing leaves the machine.

[Before project](../net10/MinimalApiUnionsBefore.csproj) uses .NET 10 / C# 14;
[after project](MinimalApiUnionsAfter.csproj) uses .NET 11 / C# 15.

## Run

From the **repository root**, after building the solution:

```powershell
dotnet run --project .\08-minimal-api-union-types\net10 --configuration Debug --no-build --no-restore
dotnet run --project .\08-minimal-api-union-types\net11 --configuration Debug --no-build --no-restore
```

Before prints:

```text
POST {"$type":"seat","seat":12} -> 200 Reserved seat 12
POST {"$type":"zone","zone":"Front"} -> 200 Waitlisted for Front
POST {"room":"A"} -> 500
```

After prints:

```text
POST {"seat":12} -> 200 Reserved seat 12
POST {"zone":"Front"} -> 200 Waitlisted for Front
POST {"room":"A"} -> 400
```

## Show it live

1. Compare the request types: abstract base plus `[JsonDerivedType]` versus a
   union of two independent records.
2. Compare the request bodies: the `$type` discriminator disappears.
3. Compare the handlers: the throwing fallback disappears and the switch is
   exhaustive.
4. Point to the third request. Before, a body without `$type` makes
   System.Text.Json throw `NotSupportedException`, which becomes a **500**.
   After, a shape that matches no case throws `JsonException`, which becomes a
   **400**: the client's mistake is reported as a client error.

## Limitations

The case is chosen from the JSON alone, so the cases need distinguishable
shapes. Without the structural classifier, two object-shaped cases are
ambiguous and binding fails with 400. Cases that the same JSON token can
satisfy are not supported by the structural classifier either: with ASP.NET
Core's web defaults an `int` also accepts JSON strings, so a
`union(int, string)` cannot bind `"Front"`. Write a custom classifier for those.

Unions are bound only from JSON bodies, not from route values, query strings,
headers or forms. Responses work too: a handler can return a union, and the
JSON is the active case's own value. In .NET 10 a handler that returns an
abstract base already serializes the runtime type, so the request side is
where the difference shows. OpenAPI describes a union as `anyOf` its cases
(this demo does not reference the OpenAPI package).

Sources: [Unions in ASP.NET Core](https://github.com/dotnet/core/blob/main/release-notes/11.0/preview/preview6/aspnetcore.md#unions-in-aspnet-core),
[JSON union support](https://github.com/dotnet/core/blob/main/release-notes/11.0/preview/rc1/libraries.md#json-closed-type-polymorphism-and-union-support),
[Union types in C# 15](https://learn.microsoft.com/en-us/dotnet/csharp/whats-new/csharp-15#union-types).

[Back to the demo index](../../README.md)
