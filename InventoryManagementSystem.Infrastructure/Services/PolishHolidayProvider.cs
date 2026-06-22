using InventoryManagementSystem.Application.Pricing;

namespace InventoryManagementSystem.Infrastructure.Services;

public sealed class PolishHolidayProvider : IPolishHolidayProvider
{
    public bool IsBankHoliday(DateOnly date)
    {
        if (IsFixedHoliday(date)) return true;

        var easter = CalculateEasterSunday(date.Year);
        if (date == easter) return true;
        if (date == easter.AddDays(1)) return true;
        if (date == easter.AddDays(49)) return true;
        if (date == easter.AddDays(60)) return true;

        return false;
    }

    private static bool IsFixedHoliday(DateOnly date) =>
        (date.Month, date.Day) switch
        {
            (1, 1) => true,
            (1, 6) => true,
            (5, 1) => true,
            (5, 3) => true,
            (8, 15) => true,
            (11, 1) => true,
            (11, 11) => true,
            (12, 24) => true,
            (12, 25) => true,
            (12, 26) => true,
            _ => false
        };

    public static DateOnly CalculateEasterSunday(int year)
    {
        var a = year % 19;
        var b = year / 100;
        var c = year % 100;
        var d = b / 4;
        var e = b % 4;
        var f = (b + 8) / 25;
        var g = (b - f + 1) / 3;
        var h = (19 * a + b - d - g + 15) % 30;
        var i = c / 4;
        var k = c % 4;
        var l = (32 + 2 * e + 2 * i - h - k) % 7;
        var m = (a + 11 * h + 22 * l) / 451;
        var month = (h + l - 7 * m + 114) / 31;
        var day = ((h + l - 7 * m + 114) % 31) + 1;
        return new DateOnly(year, month, day);
    }
}
