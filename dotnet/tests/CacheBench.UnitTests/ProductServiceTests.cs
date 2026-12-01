using Bogus;
using CacheBench.Application.Products;
using CacheBench.Domain.Entities;
using ValidationException = FluentValidation.ValidationException;
using NSubstitute;

namespace CacheBench.UnitTests;

public class ProductServiceTests
{
    private readonly IProductRepository _repo = Substitute.For<IProductRepository>();
    private readonly ProductService _sut;

    public ProductServiceTests()
    {
        _sut = new ProductService(_repo, new CreateProductValidator(), TimeProvider.System);
        _repo.AddAsync(Arg.Any<Product>(), Arg.Any<CancellationToken>())
            .Returns(ci => { var p = ci.Arg<Product>(); p.Id = 42; return p; });
    }

    [Fact]
    public async Task Create_valid_product_persists_it()
    {
        var dto = await _sut.CreateAsync(new CreateProductRequest("Widget", "WID-1234", 3.5m, 10));
        dto.Id.ShouldBe(42);
        dto.Stock.ShouldBe(10);
        await _repo.Received(1).AddAsync(Arg.Is<Product>(p => p.Sku == "WID-1234"), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Create_duplicate_sku_is_rejected()
    {
        _repo.SkuExistsAsync("WID-1234", Arg.Any<CancellationToken>()).Returns(true);
        await Should.ThrowAsync<ValidationException>(() =>
            _sut.CreateAsync(new CreateProductRequest("Widget", "WID-1234", 3.5m, 10)));
    }

    public static TheoryData<CreateProductRequest> InvalidRequests() => new()
    {
        new("", "WID-1234", 1m, 0),
        new("Widget", "bad-sku", 1m, 0),
        new("Widget", "WID-1234", 0m, 0),
        new("Widget", "WID-1234", 1m, -5),
    };

    [Theory]
    [MemberData(nameof(InvalidRequests))]
    public async Task Create_invalid_request_is_rejected(CreateProductRequest request) =>
        await Should.ThrowAsync<ValidationException>(() => _sut.CreateAsync(request));

    [Fact]
    public void Validator_accepts_generated_products()
    {
        var faker = new Faker<CreateProductRequest>()
            .CustomInstantiator(f => new CreateProductRequest(
                f.Commerce.ProductName(),
                $"{f.Random.String2(3, "ABCDEFGHIJKLMNOPQRSTUVWXYZ")}-{f.Random.Number(1000, 9999)}",
                f.Random.Decimal(1, 500),
                f.Random.Number(0, 100)));

        var validator = new CreateProductValidator();
        foreach (var req in faker.Generate(50))
        {
            validator.Validate(req).IsValid.ShouldBeTrue();
        }
    }
}
