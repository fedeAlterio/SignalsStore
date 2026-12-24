---
name: script-language
description: Write C# scripts for SignalStore computed variables, effects, actions and functions, within the allowed constructs, limits and APIs.
---

# Scripts of SignalStore

Scripts are ordinary C#, compiled when they are saved. There are four kinds:

- **Computed variable**: an expression, or statements with `return`. It runs again when a variable it read in its last run changes: one in a branch it did not take does not count.
- **Effect**: statements that assign other variables. It runs when one of its `dependsOn` variables changes.
- **Action**: statements that run when somebody invokes it.
- **Function**: code shared by the others, or the script of many computed variables or effects.

Write them as in a C# source file: one statement per line, four spaces inside blocks. `set_computed_variable` and `set_effect_variable` take `onlyCheck: true`, which compiles the script and saves nothing. Actions and functions are compiled when they are set, and refused when they do not compile.

## Reading and writing

Variables are typed properties at their full path: `room1.heater.temperature`. What a script reads and writes is found in its text, so there is nothing to declare, except the `dependsOn` of an effect: the variables whose changes run it. The variables must exist when the script is saved. If a name clashes with a built-in one (`Now`, `Time`, `Functions`, `Json`...), write `Variables.name`. A name that is a word of C# takes an `@`: `room1.@float`, `room1.@out`.

A computed variable only reads. `previous` is its own last result:

```csharp computed
var temperature = room1.temperature;
return previous
    ? temperature > 70
    : temperature >= 80;
```

An effect assigns plain variables. Reading a variable does not make it run when that variable changes: only `dependsOn` does. Assignments are applied together when the run ends, and none is applied when the run fails:

```csharp effect
if (room1.temperature > 80)
{
    room1.alarm = true;
    room1.count = room1.count + 1;
}
```

An action also reads its parameters by name:

```csharp action
room1.count = room1.count + amount;
room1.alarm = false;
```

`await Platform.SaveChangesAsync()` applies the writes an action made so far and saves the values at once, whatever the saving policy. It is the only call of `Platform` an action has, and its condition has none:

```csharp action
room1.alarm = false;
await Platform.SaveChangesAsync();
room1.count = room1.count + amount;
```

A failure after a save cancels only the later writes. Reads keep the values the run started with, also after a save, while effects can change the variables during it. The other calls to the space wait for the save: do not save in a loop.

## Allowed C#

- `var` or typed locals, `if`/`else`, `?:`, `??`, `for`, `while`, `break`, `continue`, compound assignments, string interpolation.
- Local functions, also recursive, that are not async or generic.
- `switch` statements and expressions, and patterns with `is`:

```csharp computed
return room1.temperature switch
{
    > 80 => true,
    _ => room1.count is 1 or 2
};
```

- Lambdas as arguments of the APIs that take them, object initializers, and lists such as `["a", "b"]`.
- `await` in effects and actions only.

Not allowed: `foreach`, `do`, tuples, anonymous types, `try`, `throw`, `typeof`, reflection and any type not named here.

## Limits

- An inline script has at most 100,000 characters, the body of a function 10,000.
- A run makes at most 100,000 loop iterations and local function calls together, nested at most 64 deep.
- A computed variable has at most 256 places to remember times: `HeldFor` takes one, `Rate`, `DeltaTime`, `Smooth`, `Rising` and `Falling` two, `Integral` up to four.
- A space has at most 100 functions, and a function declares at most 50 variables of its namespace.
- An action has at most 20 parameters, 200 reads and 200 writes.
- Effects create at most 600 elements per minute on each grain, which holds at most 100,000 of them.

## Types and helpers

- Types: `int`, `double`, `bool`, `string`, `Vector3D`, `Quaternion`, `Matrix3`, `Matrix4`, `DateTimeOffset`, `TimeSpan`, `JsonValue`. A color is a string such as `"#FF8800"`.
- `Math`, `Convert`.
- `Calc`: `Lerp`, `MapRange`, `Deadzone`, `Degrees`, `Radians`, `WrapAngle`, `AngleDelta`, `LerpAngle`, `Length`, `Normalize`, `Dot`, `Cross`, `Distance`.
- `Color.Rgb(r, g, b)` and `Color.Rgba(r, g, b, a)`.
- `Orientation`: `FromEuler`, `ToEuler`, `FromAxisAngle`, `Slerp` and others for sensors.
- `Json`: `Value`, `Array`, `Append`, `Concat`, `SetAt`, `RemoveAt`, `Slice`, `Range`, `Reduce`, `With`, `Without`, `Keys`, `Split`.

A `JsonValue` reads with indexers and converts with `.Text`, `.Number` and `.Boolean`; what is missing gives `""`, `0` and `false`. `.Length` counts the items, `.IsNull` and `.Has(name)` test them. Lists of a `JsonValue` have `Where`, `Map`, `Any`, `All`, `Find` and `FindIndex`:

```csharp computed
var open = room1.orders.Where(order => order["status"].Text == "open");
return open.Length > 0 && open.All(order => order["quantity"].Number > 0);
```

An array variable reads with `[index]` and `.Count`. A cron variable is a `DateTimeOffset?`: the instant it last fired, `null` before the first time.

## Time

`Now` is the time in milliseconds since 1970, the same for the whole run. `Time.Now` compares with instants and runs the computed variable again when the comparison changes. It is not a `DateTimeOffset`: to store the current instant, assign `DateTimeOffset.FromUnixTimeMilliseconds((long)Now)`.

The methods of `Time` that remember something work in computed variables only. Each use needs its own key, a literal:

- `Time.HeldFor("hot", condition, duration)`: true once the condition has been true that long.
- `Time.StableFor("humidity", value, duration)`: true once the value has not changed for that long.
- `Time.ChangedAt("humidity", value)`, `Time.Previous("humidity", value)`: when the value last changed, and the value before.
- `Time.TrueSince`, `Time.Rising`, `Time.Falling("alarm", condition)`: instants of the changes of a condition.
- `Time.Rate("energy", value)`: change per second between the last two different values.
- `Time.DeltaTime("count", value)`: time between the last two different values.
- `Time.Integral("power", value)`: sum of value times seconds. A third argument restarts it from 0 when it changes, for totals per day.
- `Time.Smooth("power", value, timeConstant)`: low-pass filter.

```csharp computed
return Time.HeldFor("overheat", room1.temperature > 80, TimeSpan.FromMinutes(5));
```

## Functions

A **scalar** function returns a value, and every script calls it by name: `Functions.normalize(room1.temperature, 0, 120)`. Its body is statements with `return`, and reads its parameters by name:

```csharp scalar
var range = maximum - minimum;
return range == 0 ? 0 : (value - minimum) / range;
```

A **computedBody** or **effectBody** function is one script for many variables. It works on the variables of the namespace that contains the variable using it, through `Platform.This.Variables`. `Platform.This.Path` is the path of that namespace. Its parameters are the arguments given when it is set.

```csharp computedBody
ComputedBody.Create(() => Platform.This.Variables.temperature > limit)
```

```csharp effectBody
EffectBody.Create(async () =>
{
    if (Platform.This.Variables.temperature > limit)
    {
        Platform.This.Variables.alarm = true;
        await Platform.SaveChangesAsync();
    }
})
```

Give it to many namespaces at once with `set_computed_variable` or `set_effect_variable`, kind `function`, and `namespaces`.

## What an effect can do on the space

Every call is awaited, except `Platform.Exists`. Paths can be built while the script runs.

- `Platform.ReadAsync<double>(path)` and `Platform.WriteAsync(path, value)`: a variable not known in advance. They do not make the effect depend on it.
- `Platform.ExistsAsync(path)`: whether something is there now. `Platform.Exists("room1.heater")` takes a literal and runs the effect again when that changes.
- `Platform.SaveChangesAsync()`: applies the writes made so far and saves the values at once, whatever the saving policy.
- `Platform.EnsureNamespaceAsync(path)` and `Platform.EnsureVariableAsync(path, settings)`: create what is missing. A plain variable of the same type and unit is kept with its value; one that an effect created with another type or unit is replaced and loses its value; one of the editor makes the run fail.
- `Platform.SetComputedAsync(path, Functions.name(...))`, `Platform.SetEffectAsync(path, Functions.name(...))`, `Platform.SetCronJobAsync(path, settings)`.
- `Platform.DeleteAsync(path)` and `Platform.DeleteNamespaceAsync(path)`: nothing happens when the path is missing.

```csharp effect
var path = $"orders.o{room1.count}";
await Platform.EnsureNamespaceAsync(path);
await Platform.EnsureVariableAsync($"{path}.quantity", new VariableCreationSettings
{
    InitialValue = VariableValue.Float(0, Semantics.Gauge("kg")),
    Description = "Quantity ordered"
});
await Platform.WriteAsync($"{path}.quantity", 12.5);
```

Effects can replace or delete only what effects created. The settings are:

- `NamespaceCreationSettings`: `Description`, `ValuesPersistence` (such as `ValuesPersistence.OnEveryChange()`, for a namespace on its own grain).
- `VariableCreationSettings`: `InitialValue` (such as `VariableValue.Integer(0)`), `Description`, `Tags`.
- `ComputedCreationSettings`: `Description`, `Tags`, `Semantics`.
- `EffectCreationSettings`: `RunImmediately`, `Pacing` (`Pacing.Throttle(window, ThrottleEdges.Trailing)` or `Pacing.Debounce(window)`), `Description`, `Tags`.
- `CronJobCreationSettings`: `Expression`, `Recovery` (`CronRecovery.SkipMissed` or `CronRecovery.FireLatestMissed`), `Description`, `Tags`.

A run that is interrupted can start again from the beginning: write effects that do no harm when they are repeated.
