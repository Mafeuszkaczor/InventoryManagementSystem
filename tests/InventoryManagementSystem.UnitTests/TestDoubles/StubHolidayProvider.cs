using InventoryManagementSystem.Application.Pricing;

namespace InventoryManagementSystem.UnitTests.TestDoubles;

public sealed class StubHolidayProvider : IPolishHolidayProvider
{
    private readonly bool _isHoliday;

    public StubHolidayProvider(bool isHoliday) => _isHoliday = isHoliday;

    public bool IsBankHoliday(DateOnly date) => _isHoliday;
}
