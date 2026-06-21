namespace InventoryManagementSystem.Domain.Entities;

public class Order
{
    private readonly List<OrderItem> _items = new();

    public Guid Id { get; private set; }
    public Guid CustomerId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public decimal TotalValue { get; private set; }
    public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();

    private Order() { }

    public Order(Guid customerId, DateTimeOffset createdAt, IEnumerable<OrderItem> items, decimal totalValue)
    {
        Id = Guid.NewGuid();
        CustomerId = customerId;
        CreatedAt = createdAt;
        _items.AddRange(items);
        TotalValue = totalValue;
    }
}
