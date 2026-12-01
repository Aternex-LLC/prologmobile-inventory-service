# Pseudocode format

One file describes one C# type. `pseudocode_to_csharp.py` turns it into a C# file by putting the templates
in `templates/` together. Every line is a declaration that starts in column 0, or a step indented under a
`CTOR`, `METHOD` or a property's `GET`/`SET`/`INIT`. After each keyword you write plain C#: types, names,
parameters, conditions and expressions are copied as they are.

No comments, and nothing that is not listed here.

## Declarations (column 0)

| Line | C# it becomes |
| --- | --- |
| `FILE <path>` | Where the C# file is written, for example `FILE Lab.Orders/OrderLine.cs`. |
| `USING <namespace>` | `using <namespace>;`. Only for namespaces outside the implicit usings; the terms below add their own. |
| `NAMESPACE <name>` | `namespace <name>;` |
| `ATTR <attribute>` | `[<attribute>]` on the next type, member or enum value |
| `CLASS <modifiers> <name, primary constructor, bases> where ...` | a class; `where` clauses go on their own lines |
| `STRUCT <modifiers> <name and bases>` | a struct; `STRUCT public readonly X`, `STRUCT public ref X` |
| `RECORD <modifiers> <name>(<parameters>) <bases>` | a record; `RECORD public readonly struct X(...)` for a record struct; with no members it ends in `;` |
| `INTERFACE <modifiers> <name and bases> where ...` | an interface; variance (`<out T>`) is written as C# |
| `ENUM <modifiers> <name> : <underlying type>` | an enum |
| `DELEGATE <modifiers> <return type> <Name>(<parameters>)` | a delegate type; it has no members |

Members, in any order (the script writes constants, fields, constructors, events, properties, methods,
extension blocks, then enum values):

| Line | C# it becomes |
| --- | --- |
| `CONST <access> <type> <Name> = <value>` | a constant |
| `FIELD <declaration>` | a field, for example `FIELD private readonly Lock _gate = new()` |
| `CTOR <access> (<parameters>) : base(...)` | a constructor; `CTOR static ()` is a static constructor; the `: base(...)`/`: this(...)` part is optional |
| `EVENT <modifiers> <delegate type> <Name>` | an event |
| `PROP <declaration>` | a property written as C#: `PROP public int Count => _items.Count`, `PROP public required string City { get; init; }`, `PROP public string Label { get; private set; } = "Main"` |
| `PROP <declaration>` + `GET`/`SET`/`INIT` sections | a property or indexer with accessor bodies (see below) |
| `METHOD <signature>` | a method, operator (`operator +`, `implicit operator decimal`), finalizer or interface member; `where` clauses go on their own lines; interface, abstract and partial methods have no steps |
| `VALUE <Name> = <value>` | an enum member |
| `EXTENSION <receiver>` ... `END` | a C# 14 extension block, for example `EXTENSION <T>(IReadOnlyList<T> items)`; the `PROP` and `METHOD` lines up to `END` go inside it |

A method or accessor whose only step is `RETURN <expression>` becomes `=> <expression>;`.

### Common terms for members

| Line | What it writes |
| --- | --- |
| `INJECT <Type> <name>` | `private readonly <Type> _<name>;`, a constructor parameter, a null check and the assignment |
| `LOGGER` | `INJECT ILogger<ThisType> logger`, plus `using Microsoft.Extensions.Logging;` |
| `OPTIONS <Type> <name>` | `private readonly <Type> _<name>;`, an `IOptions<Type> <name>` parameter, a null check and `_<name> = <name>.Value;`, plus the using |

Injected parameters come first in the constructor. If the type also has a `CTOR`, its parameters and steps
follow the injected ones; with no `CTOR`, a public constructor is written.

### Property accessors

```
PROP public decimal Target
  GET
    RETURN field
  SET
    GUARD value IN 5m..30m
    SET field = value
```

`GET`, `SET` and `INIT` may start with an access modifier (`private SET`). An accessor with no steps is
`get;`, one with a single `RETURN`, `SET` or `DO` is `get => ...;`, otherwise it has a body. `field` and
`value` are the C# keywords. Indexers are properties named `this[<parameters>]`.

## Steps

| Step | C# it becomes |
| --- | --- |
| `NOTNULL <parameter>` | `ArgumentNullException.ThrowIfNull(<parameter>);` |
| `SET <target> = <expression>` | `<target> = <expression>;` (also `+=`, `??=` and so on) |
| `LET <name> = <expression>` | `var <name> = <expression>;`; `LET (a, b) = ...` deconstructs |
| `LET <type> <name> = <expression>` | `<type> <name> = <expression>;` when the type is needed, for example `LET int? best = null` |
| `USING <name> = <expression>` | `using var <name> = <expression>;` |
| `AWAIT USING <name> = <expression>` | `await using var <name> = <expression>;` |
| `DO <statement>` | `<statement>;`, for example `DO _count++` |
| `AWAIT <expression>` | `await <expression>;` |
| `RETURN <expression>` | `return <expression>;`; `RETURN` alone is `return;` |
| `THROW <expression>` | `throw <expression>;`; `THROW` alone rethrows |
| `YIELD <expression>` / `YIELD BREAK` | `yield return <expression>;` / `yield break;` |
| `BREAK` / `CONTINUE` | `break;` / `continue;` |
| `IF <condition> THROW|RETURN|BREAK|CONTINUE|SET|DO <value>` | an `if` with that one statement |

A step line that starts with `.` continues the step above (a LINQ or builder chain on several lines).
Blocks close with `END`. Indentation inside blocks is only for reading.

| Block | C# it becomes |
| --- | --- |
| `IF <condition>` ... `ELSE IF <condition>` ... `ELSE` ... `END` | `if` / `else if` / `else` |
| `FOREACH <name> in <expression>` ... `END` | `foreach (var <name> in ...)`; write a type or `var` before the name only when needed |
| `AWAIT FOREACH <variable> in <expression>` ... `END` | `await foreach` |
| `FOR <initializer>; <condition>; <iterator>` ... `END` | `for` |
| `WHILE <condition>` ... `END` | `while` |
| `DO` ... `END WHILE <condition>` | `do { } while (<condition>);` |
| `TRY` ... `CATCH <Type> <name> WHEN <condition>` ... `FINALLY` ... `END` | `try` / `catch` / `finally`; the name and `WHEN` are optional |
| `SWITCH <expression>` ... `CASE <pattern>` ... `DEFAULT` ... `END` | a switch statement; consecutive `CASE` lines share a section, `CASE <pattern> WHEN <condition>` adds a guard, and `break;` is added when a section does not end in `RETURN`, `THROW`, `BREAK` or `CONTINUE` |
| `RETURN|LET|SET <...> switch` ... `CASE <pattern> => <value>` ... `END<text>` | a switch expression (text after `END`, such as `)`, closes an enclosing call), for example `RETURN code switch` then `CASE "US" or "CA" => "North America"` and `CASE _ => "Other"` |
| `LOCK <expression>` ... `END` | `lock` |
| `CHECKED` ... `END` / `UNCHECKED` ... `END` | `checked` / `unchecked` blocks |
| `LOCAL <signature>` ... `END` | a local function, written after a blank line |
| `DO|LET|SET|RETURN|AWAIT <...> =>` ... `END<text>` | a lambda with a block body inside an expression, for example `DO builder.Host.UseDefaultServiceProvider(options =>`, its steps, then `END)`; the text after `END` closes the expression |

### Common terms for steps

| Step | What it writes |
| --- | --- |
| `GUARD <x> NOT NULL` | `ArgumentNullException.ThrowIfNull(x);` |
| `GUARD <x> NOT EMPTY` | `ArgumentException.ThrowIfNullOrWhiteSpace(x);` |
| `GUARD <x> NOT NEGATIVE` / `POSITIVE` / `NOT ZERO` | `ArgumentOutOfRangeException.ThrowIfNegative` / `ThrowIfNegativeOrZero` / `ThrowIfZero` |
| `GUARD <x> AT LEAST <a>` / `AT MOST <b>` / `IN <a>..<b>` | `ThrowIfLessThan(x, a)` / `ThrowIfGreaterThan(x, b)` / both |
| `GUARD <x> DEFINED` | throws `ArgumentOutOfRangeException` unless `Enum.IsDefined(x)` |
| `GUARD <token> NOT CANCELLED` | `token.ThrowIfCancellationRequested();` |
| `GUARD <flag> NOT DISPOSED` | `ObjectDisposedException.ThrowIf(flag, this);` |
| `LOG <Level> <Name> "<template>" (<type> <name>, ...)` | a call `Log<Name>(<names>)` and, once per name, a `[LoggerMessage]` partial method on the class, which is made `partial`; it uses the `ILogger` field from `LOGGER`. A parameter may carry its value: `(SnapshotStatus status = result.Status, string? reason = result.Problem)`; without `= value` the name itself is passed. Level is Trace, Debug, Information, Warning, Error or Critical |
| `HTTP GET <uri> AS <Type> INTO <name>` | sends the GET with `_httpClient` and the method's `CancellationToken`, checks the status, and reads the JSON into `var <name>` |
| `HTTP POST|PUT <uri> JSON <body>` | sends the body as JSON and checks the status; add `AS <Type> INTO <name>` to read the reply |
| `HTTP DELETE <uri>` | sends the DELETE and checks the status |

The guards use the .NET throw helpers, so they add nothing to complexity, except `DEFINED`.

## Tests in the same file

A type's file can carry its tests. The script writes them to a test class next to the code; nothing else lists them.

| Line | What it writes |
| --- | --- |
| `TESTS <folder> <namespace>` | where the tests go; or set `{"tests": {"folder": ..., "namespace": ...}}` in `pseudocode.json` at the project root |
| `SUBJECT <expression>` | `var subject = <expression>;` at the start of every test that mentions `subject` |
| `EXAMPLE <actual> == <expected>` | one `[Fact]` asserting equality (`== null`, `== true`, `== false` use `Assert.Null`/`True`/`False`); `EXAMPLE <condition>` asserts it is true |
| `THROWS <Exception> <call>` | one `[Fact]` asserting the call throws that exception (`await` in the call makes it `ThrowsAsync`) |
| `LIMITS <value> <call with _>` | one `[Fact]` for the `GUARD` on `<value>` in this type. For a range guard (`IN`, `POSITIVE`, `NOT NEGATIVE`, `AT LEAST`, `AT MOST`), the call with `_` just outside each limit throws `ArgumentOutOfRangeException`, and at each limit it throws nothing. For a `NOT NULL` guard or `NOTNULL` step, the call with `null!` throws `ArgumentNullException`. The SOLID gate refuses a range guard in `src/` without one, and a null guard that no test calls with null in its position |
| `FACT <Name>` then indented steps | one `[Fact]` with those steps; `EXPECT` lines inside are assertions in the same three forms, plus `EXPECT <Exception> FROM <call>` |

Test names come from the example (`EXAMPLE subject.Quote(1500, 10m) == 5m` is `Quote_1500_10m_is_5m`); a test that
awaits is `async Task` and ends in `Async`.

Contract tests: `EXAMPLE`, `THROWS` and `FACT` lines on an `INTERFACE` become an abstract `<Name>Contract` class
(`IRateTable` gives `RateTableContract`) whose tests call `subject`, built by `CreateSubject()`. Every class that
implements the interface automatically gets `<Class><Name>ContractTests`, which runs the whole contract against the
class's own `SUBJECT`. An implementation only needs `SUBJECT`; it lists no tests.

## Rules the script checks

- One type per file, and `NAMESPACE` plus one type line are required.
- Complexity, counted the way the compiler's CA1502 rule counts it: a method or accessor starts at 1 and
  gains 1 for each `IF`, `ELSE IF`, `FOREACH`, `AWAIT FOREACH`, `FOR`, `WHILE`, `DO`, `CASE`, `DEFAULT`,
  `GUARD ... DEFINED`, `&&`, `||`, `??`, `?.`, `?[` and ` ? :`, including inside lambdas, LINQ and local
  functions. `TRY`, `CATCH`, `WHEN`, `FINALLY`, `USING`, `LOCK`, `CHECKED`, `??=`, patterns
  (`is`, `and`, `or`, `not`) and switch-expression arms add nothing. The script refuses anything above 4.
- A method returning `Task` or `ValueTask`, or marked `async`, must end in `Async`, and no other method may.
- Interface, abstract and partial methods have no steps; every other method and constructor has at least
  one, except a constructor that only calls `base(...)` or `this(...)`.
- No `//` or `/*` outside strings.

Not supported on purpose: nested types (one type per file), `goto` and labels, `unsafe` and `fixed`
blocks, preprocessor directives, and comments.

The examples in `examples/` show every declaration, step and term next to the C# it produces.
