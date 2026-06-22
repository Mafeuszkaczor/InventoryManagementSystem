using InventoryManagementSystem.Application.Common.Abstractions;

namespace InventoryManagementSystem.UnitTests.TestDoubles;

public sealed class FakeClock : IClock
{
    public FakeClock(DateOnly today)
    {
        Today = today;
        UtcNow = today.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
    }

    public DateOnly Today { get; }
    public DateTimeOffset UtcNow { get; }
}
