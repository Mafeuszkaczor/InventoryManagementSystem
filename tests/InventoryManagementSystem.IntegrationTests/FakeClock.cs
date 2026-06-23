using InventoryManagementSystem.Application.Common.Abstractions;

namespace InventoryManagementSystem.IntegrationTests;

public sealed class FakeClock : IClock
{
    public DateOnly Today { get; set; } = new(2026, 6, 16);
    public DateTimeOffset UtcNow => Today.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
}
