# AGENTS.md

SignalStore is a real-time state engine: spaces holding namespaces of typed variables, computed variables, effects,
cron jobs, functions and actions written in C#, persisted on Postgres and served over HTTP, SSE and MCP. It runs as its
own image or as a library inside an existing Orleans silo.

## Code quality

- Code is written for a human reader first. Someone who has never seen the file must understand what it does by
  reading it top to bottom, without opening helpers and without comments.
- Never write comments. No inline comments, no doc comments, no explanatory comments.
- Prefer concise code, but never at the cost of a name that says what something is.
- Abstract recurring plumbing into small, reusable, tested tools instead of re-implementing it inline. When the same
  mechanism appears twice (bridging a signal or observable to `IAsyncEnumerable`, a channel with drop-oldest
  semantics, a retry loop, a timer that re-arms, a codec), extract it once into its own type or extension method with a
  name that says what it does, and use it everywhere. Feature code reads as intent; the mechanics live in the tool.

- Use the libraries already chosen instead of hand-written mechanics: R3Async for async streams (merge, throttle,
  bridging to `IAsyncEnumerable`), SignalsDotnet for reactive state, ScriptFoundry for script compilation and
  packaging.

## Domain neutrality

- SignalStore is domain-agnostic. Never use game-specific or vertical-specific wording or examples anywhere: UI text,
  MCP tool descriptions, error messages, API/enum/parameter names, docs, tests, benchmarks or sample data.
- When an example is needed, use everyday things: the rooms of a home, orders, tasks, such as `kitchen.temperature`.

## Scripts

- Every script language construct (actions, effects, computed variables, functions, anything a user writes as code)
  must be real, compilable C#. Never invent syntax that C# does not have, not even in a proposal or an example.
- Never add custom parsing, regex rewriting or text preprocessing of script source to make a construct work or to
  restrict it. When a feature needs the compiler to enforce a rule, the rule belongs in ScriptFoundry, the compiler
  library, not in SignalStore.
- What depends on how a script is written is the script author's responsibility, not the platform's: idempotency of
  runs that are retried, what a run does after it deletes itself or its namespace, the order of its own calls. Do not
  add special semantics, safeguards or statuses for these cases. The platform handles only what the author cannot
  control (deadlocks between grains, consistency of persisted state, cost per subscriber).

## Determinism

- Correctness never depends on timing: no grace periods, no waits for a value to settle, no periodic jobs that repair
  state. Order changes with versions or counters, not clocks, and react to events after a durable write.
- Work that must reach another grain is saved first as pending (an outbox in the grain state), then delivered and
  removed when the delivery succeeds; what is still pending is delivered again at the next activation or change.
- A configured limit or interval is an options value, never a magic number.

## Deployment

- SignalStore runs with N replicas in one Orleans cluster on a single Postgres. Capacity and connections are bounded
  by that Postgres: never write per tick unless the values persistence policy asks for it.
- Assume every space grain, stream and endpoint is hit by many simultaneous sessions. A live stream that re-emits
  too often multiplies across every subscriber: prefer work that scales with what changed rather than with how many
  are watching.

## Performance

- Performance is the top priority. When a correct-but-slow approach and a fast approach are both available, take
  the fast one, even if it costs more code.
- Never let a UI concern (filtering, paging, sorting) cause the server-side stream to re-emit on every value change.
  Reason explicitly about which signals a `[SignalQueryable]` method makes the query depend on before adding one.
- Deferred LINQ (`IEnumerable`, lazy `Where`/`Select`) escapes `Signal.Untracked`: the predicate runs later, inside
  the caller's tracked computed scope, so every property it touches becomes a dependency. Materialize inside the
  `Untracked` delegate (`.ToList()`) whenever the intent is an untracked snapshot.

## Speed

- Avoid operations that are slow relative to generating the code itself (compilation is often one). If you're
  confident enough in the code, skip them.
- Never run tests, builds, or linting unless explicitly authorized by the user for that specific instance.

## Readability

- Public methods must read like plain English: a short sequence of calls to private methods with long, explicit
  names (`RejectDuplicatePaths(variables)`, `SaveTheValuesIfThePolicyAllows()`), not inline logic.
- Every name says explicitly what the thing is or does and where it applies. Prefer long and precise over short and
  vague. Never use bare words like `Data`, `Info`, `Manager`, `Helper`, `Handle`, `Store`, `Runtime`, `Compiled` as
  the whole meaning of a name. Abbreviations are not allowed unless they are the domain term.
- The grammar of a name follows what it is:
  - Types are nouns that name the thing (`SpaceVariableSignalModel`, `ValueStreamFrame`).
  - Booleans are questions or third-person verbs (`IsComputed`, `HasRun`).
  - Methods are imperative verbs with their object (`RemoveVariables`, `SaveTheValuesIfThePolicyAllows`).
  - Collections are plural nouns that say how they are keyed or ordered (`VariablesByPath`).
- Types persisted in Orleans grain state keep their names once released: the serializer stores the type name.
  `PersistedGrainStateTypeNameTests` guards this.
- Public members of `[GenerateSignals]` models queried through SignalsDotnet.Query are a string-based contract
  selected by camelCase name: never rename them once released.
- Keep methods small and focused on one step. Extract a step when a block needs a blank line or a mental label.
- Member order inside a type: fields and constants, constructor, public members, then private members.
- Group related configuration values into a dedicated options object instead of loose constants.
- Static pure logic goes into `...Helpers` static classes in a `Helpers/` folder next to the feature that uses it,
  preferably as extension members when the first parameter is the subject.
- Serializable types live in a `Dtos/` folder; abstractions in an `Abstractions/` folder. The folder tree must work
  as a human-readable index of the feature.
- Readability never trumps performance: extracting methods must not add allocations, closures, LINQ or extra passes
  on hot paths (value writes, signal propagation, persistence).

## C#

- MANDATORY: invalid states must be unrepresentable. No type may allow a combination of values that has no meaning.
  Never use nullable/optional properties that are only meaningful together, `null!` placeholders, sentinel values or
  bool flags that guard other fields. Use a C# 15 `union` for pure-data alternatives (union and its cases in one
  file, union first), or a base type with distinct variants when behaviour differs. No field may duplicate
  information derivable from another, and no public setter may let callers break an invariant.
- The rule never justifies slower hot paths: model the rarely-changing shape as the union, and keep per-tick state
  as mutable fields updated in place inside the case.
- Default to `ValueTask`/`ValueTask<T>` over `Task`/`Task<T>`, unless the result is awaited more than once or stored.
- The public asynchronous methods of `SignalStore.Client` follow the .NET standard: the name ends in `Async` and an
  optional `CancellationToken` comes last.

## Orleans

- Any type passed through a grain interface or stored in grain state is `[GenerateSerializer]` with each member
  annotated `[Id(n)]`.
- Exception: the types that clients use too live in `SignalStore.Contracts`, which has no Orleans. Each one that
  travels between grains has a converter in `SignalStore.Engine.Contracts/Serialization/SharedContracts` and an
  example in `SharedContractsSerializationTests`.

- Never let two grains wait on each other. A read-only call that another grain makes while it is itself inside a
  call is `[AlwaysInterleave]` and `[ReadOnly]`; an effect run that calls other grains runs detached from the grain
  call that started it.
- A grain state change is backwards compatible with the saved state: add members with new `[Id]` values and a
  default, never reuse or renumber an `[Id]`.
- C# 15 unions cross grain boundaries through the generic union codec (`AddUnionSerialization`): never write a codec
  per union.

## ASP.NET Core

- One file per endpoint (route registration and handler together), wired by an installer extension method.
- Never swallow exceptions with an empty catch block. Handle unexpected exceptions centrally with
  `IExceptionHandler`; local catch blocks only when they branch on the exception.
- Never read configuration via raw keys: bind to an options class.
- Keep `Program.cs` minimal: it calls installer extension methods only.
- Every endpoint handler takes a `CancellationToken` and passes it to every async call.

## EF Core

- Reason explicitly about indexes for every looked-up, filtered or joined column.
- Give every string column a `MaxLength` that matches the real constraint.
- Always add new migrations incrementally; never regenerate an existing one.

## JavaScript / TypeScript

- Never let a Promise reject unhandled: every `await` on a call that can fail is wrapped where the failure is handled.

## Angular

- Componentize aggressively, never repeat code, reuse shared components instead of native widgets.
- Signals for state and simple derived values, RxJS for complex async flows.
- Forms and dialogs never fail silently: errors show under the offending field or in the dialog.
- Pages whose first data can take time show a loading state until it arrives.
- Standalone components and `@if`/`@for`/`@switch`.
- Every `.subscribe()` has its teardown (`takeUntilDestroyed()`, async pipe); never subscribe inside a subscribe;
  root services return observables instead of subscribing; guard event handlers against overlapping operations.

## Tests

- Only write unit tests, and only deterministic ones. Other kinds of tests must be asked for first. Behaviour between
  grains is tested on the in-memory Orleans cluster (`SignalStoreTestCluster`, `InProcessTestCluster`): no database,
  no network, conditions awaited with `ClusterConditions.WaitUntil`, never with a delay.
- Never use `Task.Delay()` in tests: time goes through `FakeTimeProvider`.
- Every test is bounded by a timeout of 20 seconds maximum, and the whole suite must finish fast. A test that takes
  seconds means something is wrong: fix the cause, do not raise the timeout.
- Run the suite with a hang guard (`dotnet test --blame-hang-timeout 30s` under an outer timeout) and check its output
  at least every 30 seconds instead of waiting blindly: a run that hangs is a deadlock to diagnose.
