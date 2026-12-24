# Playground

Runs SignalStore as it runs inside a cluster, with programs that write and read live values. Aspire starts everything; Docker must be running, and Node must be installed for the TypeScript reader.

```powershell
dotnet run --project playground/SignalStore.Playground.AppHost
```

| Program | What it does |
|---|---|
| `postgres` | the database, with a volume that keeps the values |
| `signalstore-server` | two replicas of the server, behind one address |
| `home` | creates the space `home` and its variables, then ends |
| `writer-dotnet` | writes a value of every type that can be written each second, over gRPC |
| `reader-dotnet` | follows the home live with the .NET client, each value as its own C# type |
| `reader-typescript` | follows the home live with the TypeScript client |

The three .NET programs share the paths of the variables, defined once in `SignalStore.Playground.HomePaths`.

Every start forms a new Orleans cluster over the same data, so replicas killed by the previous stop are never waited for.

The logs of the readers in the Aspire dashboard show the values as they change. `kitchen.difference` is computed by the server, `kitchen.display` is written by an effect and `garden.everyMinute` is a cron job.

The `http` address of `signalstore-server` opens the Variables page: change `kitchen.target` there and both readers receive it, whichever replica they are connected to. The page needs its build first: `npm install` and `npm run build` in `src/SignalStore.Web`.
