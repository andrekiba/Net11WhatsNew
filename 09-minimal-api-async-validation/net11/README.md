# 09 - Async validation in Minimal APIs

**Takeaway:** a validation rule that needs I/O, such as a database lookup, can
be an attribute that Minimal API validation awaits for you, before the
handler runs and alongside the other rules.

## Before and after

A talk proposal needs a title and a speaker who is already registered.
Checking the speaker means querying `SpeakerRegistry`, which is asynchronous.
Compare [`net10/Program.cs`](../net10/Program.cs) with
[`net11/Program.cs`](Program.cs).

Both projects call `builder.Services.AddValidation()`, which arrived in
.NET 10 and validates `[Required]` automatically. Before, validation runs only
synchronous rules, so the speaker check lives in the handler: it injects the
registry, awaits it, and builds `Results.ValidationProblem` by hand.

After, `[RegisteredSpeaker]` derives from `AsyncValidationAttribute` and
overrides `IsValidAsync`. It gets the registry from the `ValidationContext`
with `GetRequiredService` and passes its cancellation token on. The
handler shrinks to `(TalkProposal proposal) => Results.Ok("Accepted")`.

Each program hosts the API on a free loopback port, posts three proposals with
`HttpClient`, prints the status and the validation errors, and stops. Nothing
leaves the machine.

[Before project](../net10/AsyncValidationBefore.csproj) uses .NET 10 / C# 14;
[after project](AsyncValidationAfter.csproj) uses .NET 11 / C# 15.

## Run

From the **repository root**, after building the solution:

```powershell
dotnet run --project .\09-minimal-api-async-validation\net10 --configuration Debug --no-build --no-restore
dotnet run --project .\09-minimal-api-async-validation\net11 --configuration Debug --no-build --no-restore
```

Before prints:

```text
"Runtime Async" by Ada -> 200 Accepted
"Union types" by Nobody -> 400 Speaker: Speaker 'Nobody' is not registered.
"" by Nobody -> 400 Title: The Title field is required.
```

After prints the same first two lines, then:

```text
"" by Nobody -> 400 Title: The Title field is required. | Speaker: Speaker 'Nobody' is not registered.
```

## Show it live

1. Compare the handlers: the injected registry, the `if` and the hand-built
   `ValidationProblem` disappear.
2. Show the attribute: the synchronous `IsValid` must be overridden but
   throws, and the real work is in `IsValidAsync`.
3. Run both and point to the last line. Before, the handler never runs while
   `[Required]` fails, so the client discovers the speaker error only after
   fixing the title. After, one response reports **both** errors.

## Limitations

`AsyncValidationAttribute` declares the synchronous `IsValid` as abstract.
This demo throws there, so code that validates with the synchronous
`Validator` APIs fails loudly instead of skipping the check. Async attributes
on the same member start together, so they must not depend on each other.

Validation is not a guarantee: a speaker could be removed between validation
and the handler, so a real system still enforces the rule where the data is
written. For rules across several properties, implement
`IAsyncValidatableObject` on the model instead of writing an attribute.

Sources: [Async validation for minimal APIs](https://github.com/dotnet/core/blob/main/release-notes/11.0/preview/preview6/aspnetcore.md#async-validation-for-minimal-apis),
[Asynchronous validation with DataAnnotations](https://github.com/dotnet/core/blob/main/release-notes/11.0/preview/preview6/libraries.md#asynchronous-validation-with-dataannotations),
[What's new in ASP.NET Core in .NET 11](https://learn.microsoft.com/en-us/aspnet/core/release-notes/aspnetcore-11).

[Back to the demo index](../../README.md)
