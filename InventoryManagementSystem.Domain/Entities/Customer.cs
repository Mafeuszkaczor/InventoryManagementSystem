using InventoryManagementSystem.Domain.Enums;

namespace InventoryManagementSystem.Domain.Entities;

public class Customer
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public Region Region { get; private set; }

    private Customer() { }

    public Customer(Guid id, string name, Region region)
    {
        Id = id;
        Name = name;
        Region = region;
    }
}
