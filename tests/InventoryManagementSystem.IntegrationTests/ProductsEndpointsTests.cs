using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using InventoryManagementSystem.Application.Dtos.Products;
using InventoryManagementSystem.Application.Features.Products.Commands;

namespace InventoryManagementSystem.IntegrationTests;

public class ProductsEndpointsTests : IClassFixture<InventoryApiFactory>
{
    private readonly HttpClient _client;

    public ProductsEndpointsTests(InventoryApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Get_products_returns_seeded_products()
    {
        var response = await _client.GetAsync("/products");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var products = await response.Content.ReadFromJsonAsync<List<ProductDto>>();
        products.Should().NotBeNull();
        products!.Should().HaveCountGreaterThanOrEqualTo(3);
    }

    [Fact]
    public async Task Post_products_with_valid_payload_creates_product()
    {
        var command = new CreateProductCommand("Mocha", "Strong blend", 30m, 50);

        var response = await _client.PostAsJsonAsync("/products", command);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = await response.Content.ReadFromJsonAsync<CreateProductResponse>();
        body!.Id.Should().NotBeEmpty();
    }

    [Fact]
    public async Task Post_products_with_name_too_long_returns_400()
    {
        var command = new CreateProductCommand(new string('a', 51), "Desc", 10m, 5);

        var response = await _client.PostAsJsonAsync("/products", command);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Theory]
    [InlineData("", "Desc", 10, 5)]
    [InlineData("Name", "", 10, 5)]
    [InlineData("Name", "Desc", 0, 5)]
    [InlineData("Name", "Desc", 10, -1)]
    public async Task Post_products_with_invalid_payload_returns_400(string name, string description, decimal price, int stock)
    {
        var response = await _client.PostAsJsonAsync("/products",
            new CreateProductCommand(name, description, price, stock));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
