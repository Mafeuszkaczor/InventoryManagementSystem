namespace InventoryManagementSystem.Application.Dtos.Orders;

public sealed record OrderLineRequest(Guid ProductId, int Quantity);
