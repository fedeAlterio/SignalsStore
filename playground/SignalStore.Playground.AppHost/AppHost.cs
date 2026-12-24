using SignalStore.Playground.AppHost.Extensions;

var builder = DistributedApplication.CreateBuilder(args);

var database = builder.AddPostgres("postgres")
    .WithDataVolume()
    .AddDatabase("signalstore");

var signalStore = builder.AddSignalStoreServer(database, replicas: 2);

var home = builder.AddDotnetProject("home", "../SignalStore.Playground.Home/SignalStore.Playground.Home.csproj")
    .ConnectedTo(signalStore);

builder.AddDotnetProject("writer-dotnet", "../SignalStore.Playground.Writer/SignalStore.Playground.Writer.csproj")
    .ConnectedTo(signalStore)
    .WaitForCompletion(home);

builder.AddDotnetProject("reader-dotnet", "../SignalStore.Playground.Reader/SignalStore.Playground.Reader.csproj")
    .ConnectedTo(signalStore)
    .WaitForCompletion(home);

builder.AddJavaScriptApp("reader-typescript", "../reader-typescript", "start")
    .ConnectedTo(signalStore)
    .WaitForCompletion(home);

builder.Build().Run();
