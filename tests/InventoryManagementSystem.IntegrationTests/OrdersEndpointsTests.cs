using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using InventoryManagementSystem.Application.Dtos.Orders;
using InventoryManagementSystem.Application.Dtos.Products;
using InventoryManagementSystem.Application.Features.Orders.Commands;
using InventoryManagementSystem.Application.Features.Products.Commands;
using InventoryManagementSystem.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace InventoryManagementSystem.IntegrationTests;

public class OrdersEndpointsTests : IClassFixture<InventoryApiFactory>
{
    private static readonly Guid CustomerEuId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid CustomerUsId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private readonly InventoryApiFactory _factory;
    private readonly HttpClient _client;

    public OrdersEndpointsTests(InventoryApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    private async Task<ProductDto> GetFirstProductAsync()
    {
        var products = await _client.GetFromJsonAsync<List<ProductDto>>("/products");
        return products!.First(p => p.Name == "Coffee Beans");
    }

    [Fact]
    public async Task Post_order_eu_customer_applies_region_multiplier()
    {
        _factory.Clock.Today = new DateOnly(2026, 6, 16);
        var product = await GetFirstProductAsync();

        var response = await _client.PostAsJsonAsync("/orders",
            new CreateOrderCommand(
                CustomerEuId,
                new[] { new OrderLineRequest(product.Id, 1) }));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = await response.Content.ReadFromJsonAsync<CreateOrderResponse>();
        body!.Total.Should().Be(product.Price * 1.15m);
        body.AppliedDiscount.Should().Be("None");
    }

    [Fact]
    public async Task Post_order_with_insufficient_stock_returns_409()
    {
        _factory.Clock.Today = new DateOnly(2026, 6, 16);
        var product = await GetFirstProductAsync();

        var response = await _client.PostAsJsonAsync("/orders",
            new CreateOrderCommand(
                CustomerUsId,
                new[] { new OrderLineRequest(product.Id, 999_999) }));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Post_order_with_unknown_customer_returns_404()
    {
        _factory.Clock.Today = new DateOnly(2026, 6, 16);
        var product = await GetFirstProductAsync();

        var response = await _client.PostAsJsonAsync("/orders",
            new CreateOrderCommand(
                Guid.NewGuid(),
                new[] { new OrderLineRequest(product.Id, 1) }));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Post_order_with_empty_products_returns_400()
    {
        var response = await _client.PostAsJsonAsync("/orders",
            new CreateOrderCommand(CustomerUsId, Array.Empty<OrderLineRequest>()));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Post_order_decreases_stock_in_database()
    {
        _factory.Clock.Today = new DateOnly(2026, 6, 16);

        var freshProduct = new CreateProductCommand("StockTest", "Tracks stock", 10m, 3);
        var createResponse = await _client.PostAsJsonAsync("/products", freshProduct);
        var created = await createResponse.Content.ReadFromJsonAsync<CreateProductResponse>();

        var orderResponse = await _client.PostAsJsonAsync("/orders",
            new CreateOrderCommand(
                CustomerUsId,
                new[] { new OrderLineRequest(created!.Id, 2) }));

        orderResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var refreshed = await db.Products.AsNoTracking().FirstAsync(p => p.Id == created.Id);
        refreshed.Stock.Should().Be(1);
    }
}
