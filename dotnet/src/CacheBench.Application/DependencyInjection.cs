using CacheBench.Application.Products;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace CacheBench.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<CreateProductValidator>();
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<ProductService>();
        return services;
    }
}
