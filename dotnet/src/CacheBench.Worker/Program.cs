using CacheBench.Contracts.Inventory;
using CacheBench.Worker;

var builder = Host.CreateApplicationBuilder(args);

builder.Services
    .AddGrpcClient<Inventory.InventoryClient>(o =>
        o.Address = new Uri(builder.Configuration["Inventory:Address"] ?? "http://localhost:5080"))
    .AddStandardResilienceHandler();

builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();
