using CacheBench.Application.Products;
using CacheBench.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CacheBench.Infrastructure;

public class ProductRepository(AppDbContext db) : IProductRepository
{
    public Task<Product?> GetAsync(int id, CancellationToken ct = default) =>
        db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<IReadOnlyList<Product>> ListAsync(CancellationToken ct = default) =>
        await db.Products.AsNoTracking().OrderBy(p => p.Id).ToListAsync(ct);

    public async Task<Product> AddAsync(Product product, CancellationToken ct = default)
    {
        db.Products.Add(product);
        await db.SaveChangesAsync(ct);
        return product;
    }

    public Task<bool> SkuExistsAsync(string sku, CancellationToken ct = default) =>
        db.Products.AnyAsync(p => p.Sku == sku, ct);
}
