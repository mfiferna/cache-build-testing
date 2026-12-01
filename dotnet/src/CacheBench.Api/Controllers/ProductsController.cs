using CacheBench.Application.Products;
using Microsoft.AspNetCore.Mvc;

namespace CacheBench.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController(ProductService products) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<ProductDto>> List(CancellationToken ct) => products.ListAsync(ct);

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProductDto>> Get(int id, CancellationToken ct) =>
        await products.GetAsync(id, ct) is { } p ? p : NotFound();

    [HttpPost]
    public async Task<ActionResult<ProductDto>> Create(CreateProductRequest request, CancellationToken ct)
    {
        var created = await products.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }
}
