using SignalStore.Client;
using SignalStore.Playground.Home;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddSignalStoreClient(options => builder.Configuration.GetSection("SignalStore").Bind(options));

using var host = builder.Build();
await host.Services.GetRequiredService<SignalStoreClient>().PrepareTheDemoHome(CancellationToken.None);
