using InventoryManagementSystem.Domain.Entities;
using InventoryManagementSystem.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagementSystem.Infrastructure.Data;

public static class DbInitializer
{
    private static readonly Guid CustomerUsId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid CustomerEuId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid CustomerAsiaId = Guid.Parse("33333333-3333-3333-3333-333333333333");

    public static async Task SeedAsync(ApplicationDbContext context, CancellationToken ct = default)
    {
        if (!await context.Customers.AnyAsync(ct))
        {
            context.Customers.AddRange(
                new Customer(CustomerUsId, "Acme USA", Region.US),
                new Customer(CustomerEuId, "Acme Europe", Region.Europe),
                new Customer(CustomerAsiaId, "Acme Asia", Region.Asia));
        }

        if (!await context.Products.AnyAsync(ct))
        {
            context.Products.AddRange(
                new Product("Coffee Beans", "Arabica, 1kg", 50.00m, 100),
                new Product("Coffee Mug", "Ceramic, 350ml", 20.00m, 200),
                new Product("Espresso Machine", "Compact home model", 1200.00m, 5));
        }

        await context.SaveChangesAsync(ct);
    }
}
