using SignalStore.Client;
using SignalStore.Playground.Reader;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddSignalStoreClient(options => builder.Configuration.GetSection("SignalStore").Bind(options));
builder.Services.AddHostedService<HomeReader>();

builder.Build().Run();
