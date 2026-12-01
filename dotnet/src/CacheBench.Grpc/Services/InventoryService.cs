using CacheBench.Application.Products;
using CacheBench.Contracts.Inventory;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;

namespace CacheBench.Grpc.Services;

public class InventoryService(ProductService products, TimeProvider clock) : Inventory.InventoryBase
{
    public override async Task<ProductReply> AddProduct(AddProductRequest request, ServerCallContext context)
    {
        try
        {
            var dto = await products.CreateAsync(
                new CreateProductRequest(request.Name, request.Sku, (decimal)request.Price, request.Stock),
                context.CancellationToken);
            return ToReply(dto);
        }
        catch (FluentValidation.ValidationException ex)
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, ex.Message));
        }
    }

    public override async Task<ProductReply> GetProduct(GetProductRequest request, ServerCallContext context) =>
        await products.GetAsync(request.Id, context.CancellationToken) is { } dto
            ? ToReply(dto)
            : throw new RpcException(new Status(StatusCode.NotFound, $"Product {request.Id} not found"));

    public override async Task<ListProductsReply> ListProducts(Empty request, ServerCallContext context)
    {
        var reply = new ListProductsReply();
        reply.Products.AddRange((await products.ListAsync(context.CancellationToken)).Select(ToReply));
        return reply;
    }

    public override async Task StreamProducts(Empty request, IServerStreamWriter<ProductReply> responseStream, ServerCallContext context)
    {
        foreach (var dto in await products.ListAsync(context.CancellationToken))
        {
            await responseStream.WriteAsync(ToReply(dto), context.CancellationToken);
        }
    }

    private ProductReply ToReply(ProductDto dto) => new()
    {
        Id = dto.Id,
        Name = dto.Name,
        Sku = dto.Sku,
        Price = (double)dto.Price,
        Stock = dto.Stock,
        CreatedAt = Timestamp.FromDateTimeOffset(clock.GetUtcNow()),
    };
}
