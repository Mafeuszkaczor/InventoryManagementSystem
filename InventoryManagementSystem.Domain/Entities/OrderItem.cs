namespace InventoryManagementSystem.Domain.Entities;

public class OrderItem
{
    public Guid Id { get; private set; }
    public Guid ProductId { get; private set; }
    public int Quantity { get; private set; }
    public decimal UnitPriceAtPurchase { get; private set; }

    private OrderItem() { }

    public OrderItem(Guid productId, int quantity, decimal unitPriceAtPurchase)
    {
        Id = Guid.NewGuid();
        ProductId = productId;
        Quantity = quantity;
        UnitPriceAtPurchase = unitPriceAtPurchase;
    }
}
