using CacheBench.Contracts.Inventory;
using Google.Protobuf.WellKnownTypes;

namespace CacheBench.Worker;

/// <summary>Periodically polls the gRPC inventory service and logs stock levels.</summary>
public class Worker(ILogger<Worker> logger, Inventory.InventoryClient client) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(10));
        do
        {
            try
            {
                var reply = await client.ListProductsAsync(new Empty(), cancellationToken: stoppingToken);
                logger.LogInformation("Inventory has {Count} products, {Units} units total",
                    reply.Products.Count, reply.Products.Sum(p => p.Stock));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "Inventory service unavailable");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
