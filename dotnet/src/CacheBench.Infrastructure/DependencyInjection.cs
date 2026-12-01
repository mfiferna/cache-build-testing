using CacheBench.Application.Products;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CacheBench.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        var cs = config.GetConnectionString("Default") ?? "Data Source=cachebench.db";
        services.AddDbContext<AppDbContext>(o => o.UseSqlite(cs));
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddHealthChecks().AddDbContextCheck<AppDbContext>();
        return services;
    }

    public static async Task EnsureDatabaseAsync(this IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreatedAsync();
    }
}
