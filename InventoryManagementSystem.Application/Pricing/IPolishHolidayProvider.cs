namespace InventoryManagementSystem.Application.Pricing;

public interface IPolishHolidayProvider
{
    bool IsBankHoliday(DateOnly date);
}
