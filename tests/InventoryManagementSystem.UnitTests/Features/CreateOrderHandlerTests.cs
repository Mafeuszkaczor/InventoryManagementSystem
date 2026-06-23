using FluentAssertions;
using InventoryManagementSystem.Application.Common.Exceptions;
using InventoryManagementSystem.Application.Dtos.Orders;
using InventoryManagementSystem.Application.Features.Orders.Commands;
using InventoryManagementSystem.Application.Pricing;
using InventoryManagementSystem.Domain.Entities;
using InventoryManagementSystem.Domain.Enums;
using InventoryManagementSystem.Domain.Exceptions;
using InventoryManagementSystem.UnitTests.TestDoubles;

namespace InventoryManagementSystem.UnitTests.Features;

public class CreateOrderHandlerTests : IDisposable
{
    private readonly Microsoft.Data.Sqlite.SqliteConnection _connection;
    private readonly InventoryManagementSystem.Infrastructure.Data.ApplicationDbContext _db;
    private readonly Customer _customer;
    private readonly Product _coffee;
    private readonly Product _mug;

    public CreateOrderHandlerTests()
    {
        var (context, connection) = TestDbContextFactory.Create();
        _db = context;
        _connection = connection;

        _customer = new Customer(Guid.NewGuid(), "Test US Customer", Region.US);
        _coffee = new Product("Coffee", "Beans", 100m, 20);
        _mug = new Product("Mug", "Ceramic", 50m, 5);

        _db.Customers.Add(_customer);
        _db.Products.AddRange(_coffee, _mug);
        _db.SaveChanges();
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }

    private CreateOrderCommandHandler Build(DateOnly today, bool isHoliday = false)
    {
        var pricing = new PricingService(new StubHolidayProvider(isHoliday));
        return new CreateOrderCommandHandler(_db, pricing, new FakeClock(today));
    }

    [Fact]
    public async Task Happy_path_creates_order_and_decreases_stock()
    {
        var handler = Build(new DateOnly(2026, 6, 16));

        var response = await handler.Handle(
            new CreateOrderCommand(
                _customer.Id,
                new[] { new OrderLineRequest(_coffee.Id, 3) }),
            CancellationToken.None);

        response.Total.Should().Be(300m);
        response.AppliedDiscount.Should().Be("None");

        var refreshed = await _db.Products.FindAsync(_coffee.Id);
        refreshed!.Stock.Should().Be(17);

        _db.Orders.Should().HaveCount(1);
    }

    [Fact]
    public async Task Throws_when_customer_not_found()
    {
        var handler = Build(new DateOnly(2026, 6, 16));

        var act = () => handler.Handle(
            new CreateOrderCommand(
                Guid.NewGuid(),
                new[] { new OrderLineRequest(_coffee.Id, 1) }),
            CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Throws_when_product_not_found()
    {
        var handler = Build(new DateOnly(2026, 6, 16));

        var act = () => handler.Handle(
            new CreateOrderCommand(
                _customer.Id,
                new[] { new OrderLineRequest(Guid.NewGuid(), 1) }),
            CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Throws_when_stock_insufficient()
    {
        var handler = Build(new DateOnly(2026, 6, 16));

        var act = () => handler.Handle(
            new CreateOrderCommand(
                _customer.Id,
                new[] { new OrderLineRequest(_mug.Id, 999) }),
            CancellationToken.None);

        await act.Should().ThrowAsync<InsufficientStockException>();
    }

    [Fact]
    public async Task Applies_black_friday_when_clock_says_so()
    {
        var handler = Build(new DateOnly(2026, 11, 27));

        var response = await handler.Handle(
            new CreateOrderCommand(
                _customer.Id,
                new[] { new OrderLineRequest(_coffee.Id, 1) }),
            CancellationToken.None);

        response.AppliedDiscount.Should().Be("BlackFriday");
        response.Total.Should().Be(75m);
    }
}
