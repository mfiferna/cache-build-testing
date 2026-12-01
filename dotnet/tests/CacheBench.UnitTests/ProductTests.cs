using CacheBench.Domain.Entities;

namespace CacheBench.UnitTests;

public class ProductTests
{
    private static Product NewProduct() => new() { Name = "Widget", Sku = "WID-0001", Price = 9.99m };

    [Fact]
    public void Restock_increases_stock()
    {
        var p = NewProduct();
        p.Restock(5);
        p.Stock.ShouldBe(5);
        p.InStock.ShouldBeTrue();
    }

    [Fact]
    public void Remove_more_than_stock_throws()
    {
        var p = NewProduct();
        p.Restock(2);
        Should.Throw<InvalidOperationException>(() => p.Remove(3));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Restock_requires_positive_quantity(int qty) =>
        Should.Throw<ArgumentOutOfRangeException>(() => NewProduct().Restock(qty));

    [Fact]
    public void Order_total_sums_lines()
    {
        var order = new Order
        {
            Customer = "ci",
            Lines = [new() { Quantity = 2, UnitPrice = 1.5m }, new() { Quantity = 1, UnitPrice = 10m }],
        };
        order.Total.ShouldBe(13m);
    }
}
