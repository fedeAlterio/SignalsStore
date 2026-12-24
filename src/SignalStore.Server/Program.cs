using SignalStore.Server.Installers;

var builder = WebApplication.CreateBuilder(args);

builder.AddSignalStoreServer();

var app = builder.Build();
app.MapSignalStoreServer();
app.Run();
