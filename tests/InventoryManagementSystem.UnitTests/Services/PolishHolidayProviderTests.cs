using FluentAssertions;
using InventoryManagementSystem.Infrastructure.Services;

namespace InventoryManagementSystem.UnitTests.Services;

public class PolishHolidayProviderTests
{
    private readonly PolishHolidayProvider _sut = new();

    [Theory]
    [InlineData(2026, 1, 1)]
    [InlineData(2026, 1, 6)]
    [InlineData(2026, 5, 1)]
    [InlineData(2026, 5, 3)]
    [InlineData(2026, 8, 15)]
    [InlineData(2026, 11, 1)]
    [InlineData(2026, 11, 11)]
    [InlineData(2026, 12, 24)]
    [InlineData(2026, 12, 25)]
    [InlineData(2026, 12, 26)]
    public void Fixed_holidays_are_recognized(int year, int month, int day)
    {
        _sut.IsBankHoliday(new DateOnly(year, month, day)).Should().BeTrue();
    }

    [Fact]
    public void Easter_2026_is_april_5()
    {
        PolishHolidayProvider.CalculateEasterSunday(2026).Should().Be(new DateOnly(2026, 4, 5));
    }

    [Fact]
    public void Easter_monday_2026_is_holiday()
    {
        _sut.IsBankHoliday(new DateOnly(2026, 4, 6)).Should().BeTrue();
    }

    [Fact]
    public void Corpus_christi_2026_is_holiday()
    {
        // Easter (2026-04-05) + 60 days = 2026-06-04
        _sut.IsBankHoliday(new DateOnly(2026, 6, 4)).Should().BeTrue();
    }

    [Fact]
    public void Pentecost_2026_is_holiday()
    {
        // Easter (2026-04-05) + 49 days = 2026-05-24
        _sut.IsBankHoliday(new DateOnly(2026, 5, 24)).Should().BeTrue();
    }

    [Fact]
    public void Regular_weekday_is_not_holiday()
    {
        _sut.IsBankHoliday(new DateOnly(2026, 6, 16)).Should().BeFalse();
    }
}
