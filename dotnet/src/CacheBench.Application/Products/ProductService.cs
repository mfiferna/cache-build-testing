using CacheBench.Domain.Entities;
using FluentValidation;

namespace CacheBench.Application.Products;

public class ProductService(IProductRepository repository, IValidator<CreateProductRequest> validator, TimeProvider clock)
{
    public async Task<IReadOnlyList<ProductDto>> ListAsync(CancellationToken ct = default) =>
        (await repository.ListAsync(ct)).Select(p => ProductDto.From(p, clock)).ToList();

    public async Task<ProductDto?> GetAsync(int id, CancellationToken ct = default) =>
        await repository.GetAsync(id, ct) is { } p ? ProductDto.From(p, clock) : null;

    public async Task<ProductDto> CreateAsync(CreateProductRequest request, CancellationToken ct = default)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        if (await repository.SkuExistsAsync(request.Sku, ct))
        {
            throw new ValidationException($"SKU {request.Sku} already exists.");
        }

        var product = new Product { Name = request.Name, Sku = request.Sku, Price = request.Price, CreatedAt = clock.GetUtcNow() };
        if (request.InitialStock > 0)
        {
            product.Restock(request.InitialStock);
        }
        return ProductDto.From(await repository.AddAsync(product, ct), clock);
    }
}
