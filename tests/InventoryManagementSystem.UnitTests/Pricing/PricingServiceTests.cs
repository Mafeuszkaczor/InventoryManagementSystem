using FluentAssertions;
using InventoryManagementSystem.Application.Pricing;
using InventoryManagementSystem.Domain.Enums;
using InventoryManagementSystem.UnitTests.TestDoubles;

namespace InventoryManagementSystem.UnitTests.Pricing;

public class PricingServiceTests
{
    private static readonly DateOnly OrdinaryDay = new(2026, 6, 16);
    private static readonly DateOnly BlackFriday2026 = new(2026, 11, 27);

    private static PricingService Build(bool isHoliday = false)
        => new(new StubHolidayProvider(isHoliday));

    private static List<PricingLineInput> Lines(params (decimal Price, int Qty)[] items)
        => items.Select(i => new PricingLineInput(Guid.NewGuid(), i.Price, i.Qty)).ToList();

    [Fact]
    public void Us_region_applies_no_multiplier()
    {
        var sut = Build();

        var result = sut.Calculate(Lines((100m, 1)), Region.US, OrdinaryDay);

        result.Subtotal.Should().Be(100m);
        result.Total.Should().Be(100m);
        result.AppliedDiscount.Should().Be(AppliedDiscount.None);
    }

    [Theory]
    [InlineData(Region.US, 100, 100)]
    [InlineData(Region.Europe, 100, 115)]
    [InlineData(Region.Asia, 100, 105)]
    public void Regional_pricing_multiplier_is_applied(Region region, decimal basePrice, decimal expectedSubtotal)
    {
        var sut = Build();

        var result = sut.Calculate(Lines((basePrice, 1)), region, OrdinaryDay);

        result.Subtotal.Should().Be(expectedSubtotal);
    }

    [Theory]
    [InlineData(4, AppliedDiscount.None, 400)]
    [InlineData(5, AppliedDiscount.VolumeTier1, 450)]
    [InlineData(9, AppliedDiscount.VolumeTier1, 810)]
    [InlineData(10, AppliedDiscount.VolumeTier2, 800)]
    [InlineData(49, AppliedDiscount.VolumeTier2, 3920)]
    [InlineData(50, AppliedDiscount.VolumeTier3, 3500)]
    public void Volume_discount_thresholds_are_respected(int qty, AppliedDiscount expectedDiscount, decimal expectedTotal)
    {
        var sut = Build();

        var result = sut.Calculate(Lines((100m, qty)), Region.US, OrdinaryDay);

        result.AppliedDiscount.Should().Be(expectedDiscount);
        result.Total.Should().Be(expectedTotal);
    }

    [Fact]
    public void Volume_discount_counts_total_units_across_lines()
    {
        var sut = Build();

        var result = sut.Calculate(Lines((100m, 3), (50m, 2)), Region.US, OrdinaryDay);

        result.AppliedDiscount.Should().Be(AppliedDiscount.VolumeTier1);
        result.Subtotal.Should().Be(400m);
        result.Total.Should().Be(360m);
    }

    [Fact]
    public void Black_friday_applies_25_percent_off_when_no_better_discount()
    {
        var sut = Build();

        var result = sut.Calculate(Lines((100m, 1)), Region.US, BlackFriday2026);

        result.AppliedDiscount.Should().Be(AppliedDiscount.BlackFriday);
        result.Total.Should().Be(75m);
    }

    [Fact]
    public void Volume_tier3_beats_black_friday_when_both_apply()
    {
        var sut = Build();

        var result = sut.Calculate(Lines((100m, 50)), Region.US, BlackFriday2026);

        result.AppliedDiscount.Should().Be(AppliedDiscount.VolumeTier3);
        result.Total.Should().Be(3500m);
    }

    [Fact]
    public void Black_friday_beats_volume_tier1()
    {
        var sut = Build();

        var result = sut.Calculate(Lines((100m, 5)), Region.US, BlackFriday2026);

        result.AppliedDiscount.Should().Be(AppliedDiscount.BlackFriday);
        result.Total.Should().Be(375m);
    }

    [Fact]
    public void Holiday_sale_discounts_only_most_expensive_line()
    {
        var sut = Build(isHoliday: true);

        var result = sut.Calculate(
            Lines((100m, 1), (200m, 1), (50m, 1)),
            Region.US,
            OrdinaryDay);

        result.AppliedDiscount.Should().Be(AppliedDiscount.HolidayMostExpensive);
        result.Subtotal.Should().Be(350m);
        result.DiscountAmount.Should().Be(30m);
        result.Total.Should().Be(320m);
    }

    [Fact]
    public void When_volume_better_than_holiday_volume_wins()
    {
        var sut = Build(isHoliday: true);

        var result = sut.Calculate(Lines((100m, 50)), Region.US, OrdinaryDay);

        result.AppliedDiscount.Should().Be(AppliedDiscount.VolumeTier3);
        result.Total.Should().Be(3500m);
    }

    [Fact]
    public void Empty_lines_throws()
    {
        var sut = Build();

        var act = () => sut.Calculate(Array.Empty<PricingLineInput>(), Region.US, OrdinaryDay);

        act.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData(2026, 11, 27, true)]
    [InlineData(2025, 11, 28, true)]
    [InlineData(2026, 11, 20, false)]
    [InlineData(2026, 10, 30, false)]
    public void IsBlackFriday_returns_expected(int year, int month, int day, bool expected)
    {
        PricingService.IsBlackFriday(new DateOnly(year, month, day)).Should().Be(expected);
    }
}
