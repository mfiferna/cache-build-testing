using System.Net;
using System.Net.Http.Json;
using CacheBench.Api.Controllers;
using CacheBench.Application.Products;

namespace CacheBench.IntegrationTests;

public class ApiTests(TempDbFactory<ProductsController> factory) : IClassFixture<TempDbFactory<ProductsController>>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Health_endpoint_is_healthy()
    {
        var res = await _client.GetAsync("/healthz");
        res.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Create_then_get_product()
    {
        var res = await _client.PostAsJsonAsync("/api/products", new CreateProductRequest("Gadget", "GAD-0001", 12m, 4));
        res.StatusCode.ShouldBe(HttpStatusCode.Created);
        var created = await res.Content.ReadFromJsonAsync<ProductDto>();

        var fetched = await _client.GetFromJsonAsync<ProductDto>($"/api/products/{created!.Id}");
        fetched!.Sku.ShouldBe("GAD-0001");
        fetched.Stock.ShouldBe(4);
    }

    [Fact]
    public async Task Invalid_product_returns_400()
    {
        var res = await _client.PostAsJsonAsync("/api/products", new CreateProductRequest("", "nope", -1m, 0));
        res.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}
