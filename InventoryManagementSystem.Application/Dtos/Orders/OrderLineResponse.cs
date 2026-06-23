namespace InventoryManagementSystem.Application.Dtos.Orders;

public sealed record OrderLineResponse(
    Guid ProductId,
    int Quantity,
    decimal UnitPriceAfterRegion,
    decimal LineSubtotal);
