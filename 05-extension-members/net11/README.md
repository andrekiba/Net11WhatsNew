# 05 - Extension members: from C# 14 blocks to C# 15 indexers

**Takeaway:** C# 14 extension blocks already add properties, static members
and operators to a type you do not own; C# 15 fills the remaining gap with
**extension indexers**.

## Before and after

Build an agenda from two `IEnumerable<string>` sequences, then read it back.
Compare [`net10/Program.cs`](../net10/Program.cs) with
[`net11/Program.cs`](Program.cs).

Both projects declare the same `SessionSequenceExtensions` class with two
extension blocks. The members that **C# 14 / .NET 10** already supports are
identical on both sides:

| Member | Declared in | Call site |
| --- | --- | --- |
| Static extension method | `extension(IEnumerable<string>)` | `IEnumerable<string>.FromAgenda("...")` |
| Extension operator | `extension(IEnumerable<string>)` | `morning + afternoon` |
| Extension property | `extension(IEnumerable<string> sessions)` | `sessions.IsEmpty` |

The only difference is how the second session is read. In C# 14 an extension
block cannot declare an indexer, so the before project still needs a named
method, `sessions.SessionAt(1)`. In **C# 15 / .NET 11** the same block declares
`public string this[int index]` and the caller writes `sessions[1]`. Both
bodies delegate to `ElementAt`.

The block without a receiver name, `extension(IEnumerable<string>)`, holds
members of the **type** (the static method and the operator). The block with a
named receiver, `extension(IEnumerable<string> sessions)`, holds members of an
**instance** (the property and the indexer) and uses that name in their bodies.

The variable's static type is deliberately `IEnumerable<string>`: the
concatenated sequence does not expose an indexer or a `Count` property of its
own.

[Before project](../net10/ExtensionMembersBefore.csproj) uses .NET 10 / C# 14;
[after project](ExtensionMembersAfter.csproj) uses .NET 11 / C# 15.

## Run

From the **repository root**, after building the solution:

```powershell
dotnet run --project .\05-extension-members\net10 --configuration Debug --no-build --no-restore
dotnet run --project .\05-extension-members\net11 --configuration Debug --no-build --no-restore
```

Both print:

```text
Agenda: Runtime Async, Union types, Closed hierarchies, Extension members
Empty agenda: False
Second session: Union types
```

## Show it live

1. Show that `IEnumerable<string>` declares no `+` operator, no `IsEmpty`
   property, no static `FromAgenda` method, and no indexer.
2. In the before project, walk through the two extension blocks: type members
   (static method, operator) and instance members (property, method).
   Everything here already compiles with C# 14.
3. Compare the two files: the only changes are `SessionAt(int index)` becoming
   `this[int index]` and the call site becoming `sessions[1]`.
4. Point out that both bodies still call `ElementAt`: syntax changed, algorithm
   and validation behavior did not.

## Limitations

Extension members never win over members the type already has. An extension
operator is considered only when no built-in or user-defined operator applies:
for example, an extension `operator +(IEnumerable<string>, string)` is never
used for `sessions + "Q&A"`, because C#'s built-in `object + string`
concatenation applies first and the result is a `string`. That is why this
demo combines two sequences.

The receiver parameter must be named for instance members such as the property
and the indexer. Indexer syntax does not guarantee constant-time access: this
concatenated sequence may be enumerated up to the requested element, so
repeated indexing can be expensive. `ElementAt` still throws for invalid
indices; the helper does not swallow errors or return a misleading default.

Sources: [Extension members in C# 14](https://learn.microsoft.com/en-us/dotnet/csharp/whats-new/csharp-14#extension-members),
[extension declaration reference](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/keywords/extension),
[Extension indexers in C# 15](https://learn.microsoft.com/en-us/dotnet/csharp/whats-new/csharp-15#extension-indexers).

[Back to the demo index](../../README.md)
