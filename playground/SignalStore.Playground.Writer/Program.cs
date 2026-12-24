using SignalStore.Client;
using SignalStore.Playground.Writer;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddSignalStoreClient(options => builder.Configuration.GetSection("SignalStore").Bind(options));
builder.Services.AddHostedService<HomeWriter>();

builder.Build().Run();
