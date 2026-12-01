using CacheBench.Contracts.Inventory;
using CacheBench.Grpc.Services;
using Grpc.Core;
using Grpc.Net.Client;

namespace CacheBench.IntegrationTests;

public class GrpcTests(TempDbFactory<InventoryService> factory) : IClassFixture<TempDbFactory<InventoryService>>
{
    private Inventory.InventoryClient CreateClient()
    {
        var channel = GrpcChannel.ForAddress(factory.Server.BaseAddress, new GrpcChannelOptions
        {
            HttpHandler = factory.Server.CreateHandler(),
        });
        return new Inventory.InventoryClient(channel);
    }

    [Fact]
    public async Task Add_and_list_products_over_grpc()
    {
        var client = CreateClient();
        var added = await client.AddProductAsync(new AddProductRequest { Name = "Sprocket", Sku = "SPR-0042", Price = 2.5, Stock = 7 });
        added.Id.ShouldBeGreaterThan(0);

        var list = await client.ListProductsAsync(new());
        list.Products.ShouldContain(p => p.Sku == "SPR-0042" && p.Stock == 7);
    }

    [Fact]
    public async Task Invalid_product_maps_to_invalid_argument()
    {
        var ex = await Should.ThrowAsync<RpcException>(async () =>
            await CreateClient().AddProductAsync(new AddProductRequest { Name = "", Sku = "x" }));
        ex.StatusCode.ShouldBe(StatusCode.InvalidArgument);
    }

    [Fact]
    public async Task Missing_product_maps_to_not_found()
    {
        var ex = await Should.ThrowAsync<RpcException>(async () =>
            await CreateClient().GetProductAsync(new GetProductRequest { Id = 999_999 }));
        ex.StatusCode.ShouldBe(StatusCode.NotFound);
    }
}
