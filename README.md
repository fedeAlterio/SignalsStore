# SignalStore

[![NuGet](https://img.shields.io/nuget/vpre/SignalStore.Client.svg?label=nuget&color=blue)](https://www.nuget.org/packages/SignalStore.Client)
[![Docker image](https://img.shields.io/badge/docker-ghcr.io-2496ED?logo=docker&logoColor=white)](https://github.com/fedeAlterio/SignalsStore/pkgs/container/signalstore)
[![Helm chart](https://img.shields.io/badge/helm-ghcr.io-0F1689?logo=helm&logoColor=white)](https://github.com/fedeAlterio/SignalsStore/pkgs/container/charts%2Fsignalstore)
[![License](https://img.shields.io/badge/license-MIT-blue)](LICENSE)

**Reactive state for a whole cluster.** SignalStore is a distributed, scalable and durable version of [SignalsDotnet](https://github.com/fedeAlterio/SignalsDotnet), built on [Orleans](https://learn.microsoft.com/dotnet/orleans/), with an MCP server for AI agents.

Signals, computed values and effects no longer live inside one process: every service, page and agent can read, write and follow them in real time. The idea is the one of SignalsDotnet, the API is not: code written for one does not run on the other.

> **This is a preview.** The API and the stored format can still change between versions.

![Live variables: when the temperature changes, the values computed from it change too](docs/images/live-variables.gif)

## A variable in three lines

`kitchen.temperature` and `kitchen.target` are plain variables. `kitchen.difference` is computed from them:

```csharp
kitchen.target - kitchen.temperature
```

Write a new temperature, from any client, and everyone who follows `kitchen.difference` receives its new value. Nothing declared that it depends on the other two: SignalStore finds it in the script.

## Why SignalStore

- **Distributed**: the variables live in memory across the replicas, and you can ask any replica for any variable.
- **Scalable**: a namespace can run on its own grain, and the grains spread over the replicas you add.
- **Durable**: definitions and values are stored in Postgres, and come back after a restart. Values are saved every 30 seconds unless you [choose otherwise](#when-values-are-saved), so a crash can lose the last ones.
- **Live**: subscribers receive the new values over HTTP streams. When a variable changes very fast, some changes arrive as one, with the latest value: follow a state with it, do not count events.
- **Ready for agents**: through MCP an agent can define variables, write scripts, run actions and read values.

## Table of Contents

- [Get Started](#get-started)
  - [Try it](#try-it)
  - [Create your first variables](#create-your-first-variables)
  - [Run the published image](#run-the-published-image)
  - [Install it on Kubernetes](#install-it-on-kubernetes)
    - [When a replica stops](#when-a-replica-stops)
- [Examples](#examples)
  - [A computed variable that remembers](#a-computed-variable-that-remembers)
  - [A computed variable with more steps](#a-computed-variable-with-more-steps)
  - [An effect that saves at once](#an-effect-that-saves-at-once)
  - [An effect that runs every night](#an-effect-that-runs-every-night)
  - [An action that changes more variables together](#an-action-that-changes-more-variables-together)
- [What it supports](#what-it-supports)
- [Spaces and namespaces](#spaces-and-namespaces)
  - [Threading](#threading)
- [Variables](#variables)
  - [Types](#types)
  - [Units](#units)
  - [Plain variables](#plain-variables)
  - [Computed variables](#computed-variables)
  - [Effects](#effects)
  - [Cron jobs](#cron-jobs)
- [Actions](#actions)
- [Functions](#functions)
- [Scripts](#scripts)
  - [Time](#time)
  - [Changing the space from an effect](#changing-the-space-from-an-effect)
- [When values are saved](#when-values-are-saved)
- [Connect to it](#connect-to-it)
  - [Connect from .NET](#connect-from-net)
  - [Write many values](#write-many-values)
  - [Connect an agent](#connect-an-agent)
- [Settings of the image](#settings-of-the-image)
- [Use it as a library](#use-it-as-a-library)
- [Work on it](#work-on-it)
- [Release it](#release-it)
- [License](#license)

---

# Get Started

## Try it

```sh
git clone https://github.com/fedeAlterio/SignalsStore.git
cd SignalsStore/deploy/compose
POSTGRES_PASSWORD=choose-one SIGNALSTORE_ACCESS_TOKEN=choose-another docker compose up --build
```

Open http://localhost:8080 and write the access token. There is one token and there are no roles: who has it can do everything, scripts included.

## Create your first variables

`$TOKEN` is the access token chosen above. Create a space and a variable:

```sh
curl -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" http://localhost:8080/api/spaces -d '{"name":"home"}'
curl -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" http://localhost:8080/api/spaces/home/variables \
  -d '{"variables":[{"path":"kitchen.temperature","definition":{"kind":"plain","type":{"kind":"float"}}}]}'
```

Write its value, and follow it live:

```sh
curl -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" http://localhost:8080/api/spaces/home/values \
  -d '{"values":[{"path":"kitchen.temperature","value":21.5}]}'
curl -N -H "Authorization: Bearer $TOKEN" "http://localhost:8080/api/spaces/home/stream/values?paths=kitchen.temperature"
```

## Run the published image

The [image](https://github.com/fedeAlterio/SignalsStore/pkgs/container/signalstore) needs only a Postgres database:

```sh
docker run -p 8080:8080 -p 8081:8081 \
  -e ConnectionStrings__Postgres="Host=postgres;Database=signalstore;Username=signalstore;Password=..." \
  -e SignalStore__AccessToken="..." \
  ghcr.io/fedealterio/signalstore:0.1.0-preview.1
```

## Install it on Kubernetes

The chart runs SignalStore; the Postgres database is yours.

```sh
helm install signalstore oci://ghcr.io/fedealterio/charts/signalstore --version 0.1.0-preview.1 \
  --set postgres.connectionString="Host=postgres;Database=signalstore;Username=signalstore;Password=..." \
  --set accessToken="..."
```

To keep the secrets out of the values, set `existingSecret` to a secret with the keys `postgres-connection-string` and, if you want a token, `access-token`. A private image also needs `imagePullSecrets`.

The chart needs Kubernetes 1.30 or later. One database holds one cluster: another installation needs another database.

The database user must be allowed to create tables and the `pg_trgm` extension.

### When a replica stops

The namespaces of a replica that stops move to the others. Meanwhile their variables wait, and a write in progress can fail with a message that says to try again:

| What happens | Their variables wait | Values |
| --- | --- | --- |
| An update, or fewer replicas | about a second | all kept |
| A replica crashes, or its node goes off | a few seconds, up to about 15 | those not [saved](#when-values-are-saved) yet are lost |

This was tried with three replicas on a local cluster of three nodes, while a program wrote and followed values.

[`example`](example) holds ready examples for Docker and Kubernetes, with Postgres and a small app.

# Examples

You write the scripts in the page, over HTTP, or you let an AI agent write them: [connected](#connect-an-agent) through MCP, it can create all the variables, effects and actions below. Ask it, for example:

> When the front door opens, count it and save the count at once. Every night at midnight, start again from zero.

## A computed variable that remembers

`kitchen.heaterIsOn` turns on half a degree below the target, and off when the target is reached. `previous` is its own last result:

```csharp
kitchen.temperature < kitchen.target - 0.5 || (previous && kitchen.temperature < kitchen.target)
```

## A computed variable with more steps

`livingRoom.mood` returns a text. While the light is off, a change of the guests does not run it again:

```csharp
if (!livingRoom.isLightOn)
{
    return "asleep";
}

return livingRoom.guests > 4 ? "party" : "cozy";
```

## An effect that saves at once

`frontDoor.countTheOpenings` depends on `frontDoor.isOpen`. It starts `atTheFirstChange`, because an `immediate` effect also runs when the space starts again, and would count an open door twice. Values are normally [saved a little later](#when-values-are-saved); `SaveChangesAsync` waits until they are in Postgres, so once it returns a crash cannot lose the count:

```csharp
if (frontDoor.isOpen)
{
    frontDoor.openings = frontDoor.openings + 1;
    await Platform.SaveChangesAsync();
}
```

## An effect that runs every night

`frontDoor.startAgain` depends on `home.midnight`, a [cron job](#cron-jobs) with the expression `0 0 * * *`. It starts `atTheFirstChange` too, so creating it does not reset the count:

```csharp
frontDoor.openings = 0;
```

## An action that changes more variables together

`takeApples` has an integer parameter, `quantity`, and the condition `pantry.apples >= quantity`. Two people who ask for the last apple never both get it:

```csharp
pantry.apples = pantry.apples - quantity;
pantry.lastChange = $"{quantity} apples taken";
await Platform.SaveChangesAsync();
```

The caller gets the answer `applied` only after the values are saved.

# What it supports

| | |
| --- | --- |
| [Variables](#variables) | plain, computed, effect, cron job |
| [Types](#types) | numbers, text, dates, colors, vectors, matrices, arrays, JSON |
| [Units](#units) | gauge, counter and rate, with a unit of measure |
| [Effects](#effects) | first run at once or at the first change; at every change, throttled or debounced |
| [Cron jobs](#cron-jobs) | cron expressions, with or without seconds, and fixed intervals |
| [Actions](#actions) | parameters, a condition, one invocation at a time |
| [Functions](#functions) | shared by scripts, or the script of many variables |
| [Saving](#when-values-are-saved) | every interval, at every change, or only when a grain stops |
| [Clients](#connect-to-it) | web page, HTTP, live streams, gRPC, MCP, .NET, TypeScript |

# Spaces and namespaces

A **space** is an isolated tree of variables, with its own actions and functions. Inside it, variables live in **namespaces**: in `kitchen.oven.temperature` the namespaces are `kitchen` and `kitchen.oven`. A path has at most 8 levels.

## Threading

A space starts as one Orleans grain, which holds all its variables and runs their scripts one step at a time: scripts need no locks, and two writes never overlap.

To use more cores and more replicas, give a namespace its own grain. The grains of a space work in parallel, and Orleans spreads them over the replicas:

```sh
curl -X POST -H "Authorization: Bearer $TOKEN" http://localhost:8080/api/spaces/home/namespaces/orders/move-to-its-own-grain
```

The namespace must exist and be empty when it moves. You can also ask that each new child of a namespace gets its own grain, for example one per order. The page shows which namespaces have one.

What changes between one grain and many:

| | On one grain | Between grains |
| --- | --- | --- |
| Writes of an action | applied together, or none | not allowed: an action uses only variables of the main grain of the space |
| Writes of an effect | applied together | each grain applies its own, a moment later |
| Computed variables | follow at once | follow a moment later |

So keep together what must change together, and give a grain of its own to what lives by itself.

# Variables

Every variable has a path, a definition, and optionally a description and tags. Its definition is one of four kinds:

| Kind | Its value |
| --- | --- |
| `plain` | is written by clients, effects and actions |
| `computed` | is the result of a C# script on other variables |
| `effect` | tells how many times its script ran, and when it last did |
| `cronJob` | tells when it last fired |

The definitions below are JSON, as the HTTP API takes them. The page and the MCP server offer the same choices.

## Types

| Type | Example of a value | Notes |
| --- | --- | --- |
| `integer` | `3` | |
| `float` | `21.5` | |
| `rangedFloat` | `40` | needs `min` and `max` |
| `boolean` | `true` | |
| `string` | `"hello"` | |
| `stringUnion` | `"evening"` | only one of its `allowedValues` |
| `color` | `"#FFC45A"` | |
| `dateTime` | `"2026-12-24T18:30:00Z"` | |
| `timeSpan` | `"00:45:00"` | |
| `vector3D` | `{"x": 1, "y": 2, "z": 0}` | |
| `quaternion` | `{"x": 0, "y": 0, "z": 0, "w": 1}` | |
| `matrix3`, `matrix4` | `[1, 0, 0, 0, 1, 0, 0, 0, 1]` | 9 or 16 numbers, row by row |
| `array` | `["bread", "milk"]` | needs `elementType`, any type but another array |
| `json` | `{"sky": "sunny"}` | any JSON |

Three of them take more details:

```json
{ "kind": "rangedFloat", "min": 0, "max": 100 }
{ "kind": "stringUnion", "allowedValues": ["day", "evening", "night"] }
{ "kind": "array", "elementType": { "kind": "string" } }
```

## Units

A number can say what it measures, with its `semantics`:

| Semantics | For | Example |
| --- | --- | --- |
| `gauge` | a measure that goes up and down | `{ "kind": "gauge", "unit": "Cel" }` |
| `counter` | a total that grows | `{ "kind": "counter", "unit": "kWh" }` |
| `rate` | how fast a total grows | `{ "kind": "rate", "unit": "kW" }` |
| `unspecified` | everything else, the default | |

There are units for energy, power, volume, mass, their flows, temperature, pressure, time, counts and percentages. `GET /api/units` lists them.

## Plain variables

```json
{
  "path": "kitchen.temperature",
  "definition": { "kind": "plain", "type": { "kind": "float" }, "startValue": 20, "semantics": { "kind": "gauge", "unit": "Cel" } },
  "description": "Temperature measured in the kitchen",
  "tags": ["sensor"]
}
```

A write can carry the instant of its measure, `measuredAt`. When two writes arrive in the wrong order, the older one is ignored and its outcome says so. This works for delays up to 10 seconds: an instant further in the past counts as now.

## Computed variables

A computed variable is an expression, or statements with `return`:

```json
{
  "path": "kitchen.difference",
  "definition": {
    "kind": "computed",
    "script": { "kind": "inline", "type": { "kind": "float" }, "source": "kitchen.target - kitchen.temperature" }
  }
}
```

- What it depends on is found in the script. It runs again only when a variable read by its last run changes: in `a > 0 ? 3 : b`, a change of `b` does not count while `a` is positive.
- `previous` is its own last result, for example to turn a heater on and off at two different temperatures.
- When a script fails, the variable carries the error.

## Effects

An effect runs C# when one of its `dependsOn` variables changes, and writes others:

```json
{
  "path": "kitchen.updateTheDisplay",
  "definition": {
    "kind": "effect",
    "script": {
      "kind": "inline",
      "source": "kitchen.display = $\"{kitchen.temperature} °C\";",
      "dependsOn": ["kitchen.temperature"]
    },
    "start": "immediate",
    "pacing": { "kind": "throttled", "window": "00:00:01", "edges": "trailing" }
  }
}
```

Its writes are applied together when the run ends, and none is applied when the run fails. Those to [another grain](#threading) arrive a moment later.

`start` chooses the first run:

| Start | Runs |
| --- | --- |
| `immediate` | as soon as it is set, and each time its grain starts again. The default |
| `atTheFirstChange` | when one of its variables changes |

`pacing` limits how often it runs:

| Pacing | Runs |
| --- | --- |
| `none` | at every change, the default |
| `throttled` | at most once per `window`, on the `leading` edge, the `trailing` edge, or `leadingAndTrailing` |
| `debounced` | once the changes stop for a `window` |

The editor of the page suggests the variables while you type:

![The editor of an effect, which suggests the variables](docs/images/script-editor.png)

## Cron jobs

A cron job is a variable that fires at the times of a schedule. The computed variables and effects that depend on it run at each firing.

```json
{
  "path": "garden.everyMorning",
  "definition": { "kind": "cronJob", "expression": "0 6 * * *", "recovery": "fireLatestMissed" }
}
```

| Expression | Fires |
| --- | --- |
| `0 6 * * *` | every day at 6:00 UTC |
| `*/10 * * * * *` | every ten seconds: six fields start with the seconds |
| `@every 30s` | at a fixed interval, in `s`, `m` or `h`, from one second |

`recovery` tells what to do with the firings missed while the space was not running: `skipMissed`, the default, forgets them, and `fireLatestMissed` fires once for the latest.

# Actions

An action is a C# script that clients invoke by name, with parameters:

```csharp
livingRoom.guests = livingRoom.guests + arriving;
livingRoom.isLightOn = true;
```

![An action with a parameter and a condition](docs/images/action.png)

- **Parameters** are `integer`, `float`, `boolean`, `string` or `json`.
- **A condition** can refuse the invocation, with a message for the caller.
- **Its writes** go to plain variables, but not arrays, of the [main grain](#threading) of the space. They are applied together, or none when it fails. Invocations run one after the other, so an action can read a value and change it safely, as long as it does not save in between.
- **Many at once**: `everyInvocationRuns`, the default, or `latestInvocationPerCaller`, which drops the waiting invocations of a caller when a newer one arrives.

Each invocation gets an outcome: `applied`, `rejected`, `failed`, `superseded` or `notFound`.

# Functions

| Kind | Use |
| --- | --- |
| `scalar` | returns a value: every script can call `Functions.name(...)` |
| `computedBody` | one script for many computed variables |
| `effectBody` | one script for many effects |

The last two work on the namespace that contains the variable. This one, given to a variable of each room, tells whether that room is hot:

```csharp
ComputedBody.Create(() => Platform.This.Variables.temperature > limit)
```

# Scripts

Scripts are ordinary C#, compiled by [ScriptFoundry](https://github.com/fedeAlterio/ScriptFoundry) when they are saved. Variables are typed properties at their full path. A script can use local variables, `if`, `for`, `while`, `switch`, local functions, lambdas and string interpolation, but not `foreach`, `try` or arbitrary .NET types: `Math`, `Convert` and these helpers are there instead.

| Helper | For |
| --- | --- |
| `Calc` | interpolation, ranges, angles, vectors |
| `Color` | colors from red, green, blue and alpha |
| `Orientation` | rotations from Euler angles or an axis, and between two orientations |
| `Json` | reading and changing JSON values |
| `Time` | what happened before, and for how long |

The [guide for agents](src/SignalStore.AspNetCore/Mcp/Guides/script-language/SKILL.md) has the whole language, with its limits.

## Time

In a computed variable, `Time` remembers. Each use has its own key:

```csharp
Time.HeldFor("hot", kitchen.temperature > 30, TimeSpan.FromMinutes(5))
```

| Method | Gives |
| --- | --- |
| `HeldFor`, `StableFor` | whether a condition is true, or a value unchanged, for that long |
| `TrueSince`, `Rising`, `Falling`, `ChangedAt` | when it changed |
| `Previous` | the value before |
| `Rate`, `DeltaTime` | change per second, and time between two values |
| `Integral` | value times seconds, for example energy from power |
| `Smooth` | the value through a low-pass filter |

## Changing the space from an effect

An effect can also create and remove namespaces and variables of every kind while it runs:

```csharp
await Platform.EnsureNamespaceAsync("orders.first");
await Platform.EnsureVariableAsync("orders.first.quantity", new VariableCreationSettings { InitialValue = VariableValue.Integer(0) });
await Platform.WriteAsync("orders.first.quantity", 12);
```

An effect can replace or delete only what effects created.

# When values are saved

Values change in memory and are saved to Postgres later, so a crash can lose the last ones. You choose when, for the space or for a namespace on its own grain:

| Policy | Saves |
| --- | --- |
| `everyInterval` | every `interval`, from one second to 24 hours. The default, every 30 seconds |
| `onEveryChange` | at every change: loses the least and writes the most |
| `onlyOnDeactivation` | only when the grain stops: a crash loses what changed since |

An action or an effect can also save at once, whatever the policy:

```csharp
livingRoom.guests = 0;
await Platform.SaveChangesAsync();
```

# Connect to it

| What | Where |
| --- | --- |
| Page | `/` |
| HTTP API and live streams | `/api` |
| MCP server for agents, with guides on scripts and streams | `/mcp` |
| Streams of writes over gRPC | port 8081, contract in `src/SignalStore.GrpcContracts/signalstore/v1/value_writing.proto` |
| Health | `/health/live`, `/health/ready` |
| .NET client | [`SignalStore.Client`](https://www.nuget.org/packages/SignalStore.Client) on NuGet |
| TypeScript client | `src/SignalStore.Web/libs/client` |

## Connect from .NET

Install the [client](https://www.nuget.org/packages/SignalStore.Client), which needs .NET 11:

```sh
dotnet add package SignalStore.Client --prerelease
```

Register it once, with the address of SignalStore and the access token:

```csharp
builder.Services.AddSignalStoreClient(options =>
{
    options.Address = new Uri("http://localhost:8080");
    options.AccessToken = builder.Configuration["SignalStore:AccessToken"];
});
```

Then ask for `SignalStoreClient` in a constructor. Names and paths are checked when they are parsed, so keep them in one place:

```csharp
static readonly SpaceName Home = SpaceName.ParseOrThrow("home");
static readonly VariablePath Temperature = VariablePath.ParseOrThrow("kitchen.temperature");
```

Create a space and a variable:

```csharp
await client.CreateSpaceAsync(Home, cancellationToken);

var home = client.AsSignalStoreSpace(Home);
await home.AddVariablesAsync(new NewVariablesJson([new NewVariableJson(Temperature, new PlainDefinitionJson(new FloatType()))]), cancellationToken);
```

Write its value, and read it once:

```csharp
await home.WriteValueAsync(Temperature, 21.5, cancellationToken);

var variables = await home.ReadVariablesAsync([Temperature], cancellationToken);
```

Follow it live, as a C# value:

```csharp
await foreach (var variable in home.StreamValuesAsync([Temperature], cancellationToken))
{
    var temperature = variable.Value.Deserialize<double>();
    Console.WriteLine($"{variable.Path} is {temperature}");
}
```

The current value of every variable comes first, then the changes. Fast changes of one variable can arrive as one, with the latest value. After a lost connection the stream opens again by itself and gives the current values once more. `StreamValueEventsAsync` also tells which variables were removed.

Invoke an [action](#actions):

```csharp
var outcomes = await home.InvokeActionsAsync(
    [new ActionInvocationJson(ActionName.ParseOrThrow("welcomeGuests"), new Dictionary<string, JsonElement> { ["arriving"] = JsonSerializer.SerializeToElement(2) })],
    cancellationToken);
```

These examples use the following namespaces:

```csharp
using System.Text.Json;
using SignalStore.Client;
using SignalStore.Client.Values;
using SignalStore.Contracts.Actions;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces;
using SignalStore.Contracts.Values;
using SignalStore.HttpContracts.Actions.Dtos;
using SignalStore.HttpContracts.Variables.Definitions.Dtos;
using SignalStore.HttpContracts.Variables.Dtos;
```

The [playground](playground) has a .NET program that writes every type and one that reads them.

## Write many values

A service that writes all the time opens one stream over gRPC instead of sending a request per value. Every value is applied, in the order it is sent, and each write learns its outcome:

```csharp
builder.Services.AddSignalStoreClient(options =>
{
    options.Address = new Uri("http://signalstore");
    options.GrpcAddress = new Uri("dns:///signalstore-grpc:8081");
    options.AccessToken = token;
});

await using var writer = client.AsSignalStoreSpace(Home).OpenValueWriter();
var outcomes = await writer.WriteAsync([ValueToWrite.Create(Temperature, 21.5)], cancellationToken);
```

- The port speaks HTTP/2 without TLS: keep it inside the cluster.
- The chart gives it a headless service, so that `dns:///` finds every replica, also those added later, and each new writer opens its stream on the next one. An address such as `http://signalstore:8081` works too, on one replica.
- When the connection falls, the writes in progress fail and the next one opens another stream. A failed write may have been applied: the client never repeats it by itself.
- Several writes can be in progress together: the client sends the waiting ones in one message.
- The port listens on the same hosts as the HTTP one. If you configure `Kestrel:Endpoints`, add an endpoint on the gRPC port there.

Other languages generate their client from the `.proto` file. On a stream, the first message opens the space; then the client gives a number to each path and sends batches of writes that use those numbers. Each batch gets one outcome, which lists the positions of the writes that were ignored or rejected: what is not listed was written. A message that makes no sense ends the stream with the reason. A stream can name 100,000 variables, and a message can hold 30 MB.

## Connect an agent

The MCP server is at `/mcp` and takes the same access token. For example, with Claude Code:

```sh
claude mcp add --transport http signalstore http://localhost:8080/mcp --header "Authorization: Bearer $TOKEN"
```

It has tools for spaces, variables, scripts, actions, functions and values, and guides that teach the agent how to write the scripts.

# Settings of the image

| Variable | Meaning | Default |
| --- | --- | --- |
| `ConnectionStrings__Postgres` | Database. Each replica opens up to 30 connections, plus one that listens for changes: set `Maximum Pool Size` in it to change the limit | required |
| `SignalStore__AccessToken` | Token that every client must send | none: everyone can enter |
| `SignalStore__Grpc__Enabled`, `SignalStore__Grpc__Port` | Whether gRPC is served, and its port | `true`, `8081` |
| `SignalStore__Cluster__ClusterId`, `SignalStore__Cluster__ServiceId` | Names of the cluster, the same for its replicas | `signalstore` |
| `SignalStore__Cluster__AdvertisedAddress` | Address at which the other replicas reach this one | detected automatically |
| `SignalStore__Cluster__SiloPort`, `SignalStore__Cluster__GatewayPort` | Ports between replicas | `11111`, `30000` |

Replicas must reach each other on these ports. A proxy in front must not buffer the answers of `/api/spaces/*/stream`.

# Use it as a library

An application that already runs Orleans adds SignalStore to its silo with `AddSignalStore`, and mounts what it needs: `AddSignalStoreApi(access)` with `MapSignalStoreApi`, `AddSignalStoreMcp(access)` with `MapSignalStoreMcp`, `AddSignalStoreGrpc(access)` with `MapSignalStoreGrpc` on a port that speaks HTTP/2, and `MapSignalStorePage`. `access` says which token the clients must send, if any.

# Work on it

You need the .NET 11 SDK, Node 24 and a Postgres database. The page is built apart and then embedded in the server:

```sh
cd src/SignalStore.Web && npm ci && npm run build
ConnectionStrings__Postgres="Host=localhost;Database=signalstore;Username=postgres;Password=..." \
  dotnet run --project src/SignalStore.Server -- --urls http://localhost:8080
```

While you change the page, `npm start` serves it and sends `/api` to `http://localhost:8080`.

# Release it

Pushing a tag such as `v0.1.0` runs every check, then publishes that version everywhere:

| What | Where |
| --- | --- |
| Server | `ghcr.io/fedealterio/signalstore` |
| Helm chart | `oci://ghcr.io/fedealterio/charts/signalstore` |
| .NET client and its contracts | NuGet, `SignalStore.Client` |

A version with a suffix, such as `v0.1.0-preview.1`, is published as a preview. The TypeScript client is only checked, not published. The repository needs the secret `NUGET_API_KEY`. When one publication fails, run only the failed jobs again.

# License

[MIT](LICENSE)
