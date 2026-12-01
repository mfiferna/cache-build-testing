using CacheBench.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CacheBench.Infrastructure;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Order> Orders => Set<Order>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Product>(e =>
        {
            e.HasIndex(p => p.Sku).IsUnique();
            e.Property(p => p.Name).HasMaxLength(200);
            e.Property(p => p.Price).HasConversion<double>();
            e.Property(p => p.Stock);
        });
        b.Entity<Order>(e =>
        {
            e.HasMany(o => o.Lines).WithOne().OnDelete(DeleteBehavior.Cascade);
            e.Ignore(o => o.Total);
        });
        b.Entity<OrderLine>().Property(l => l.UnitPrice).HasConversion<double>();
    }
}
