namespace InventoryManagementSystem.Application.Dtos.Orders;

public sealed record CreateOrderResponse(
    Guid OrderId,
    Guid CustomerId,
    decimal Subtotal,
    decimal DiscountAmount,
    decimal Total,
    string AppliedDiscount,
    IReadOnlyList<OrderLineResponse> Lines);
