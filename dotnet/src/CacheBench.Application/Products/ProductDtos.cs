using CacheBench.Domain.Entities;

namespace CacheBench.Application.Products;

public record CreateProductRequest(string Name, string Sku, decimal Price, int InitialStock);

public record ProductDto(int Id, string Name, string Sku, decimal Price, int Stock, string Age)
{
    public static ProductDto From(Product p, TimeProvider clock) =>
        new(p.Id, p.Name, p.Sku, p.Price, p.Stock,
            Humanizer.TimeSpanHumanizeExtensions.Humanize(clock.GetUtcNow() - p.CreatedAt));
}
