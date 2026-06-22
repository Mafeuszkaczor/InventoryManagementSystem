using InventoryManagementSystem.Domain.Enums;

namespace InventoryManagementSystem.Application.Pricing;

public sealed class PricingService
{
    private readonly IPolishHolidayProvider _holidays;

    public PricingService(IPolishHolidayProvider holidays)
    {
        _holidays = holidays;
    }

    public PricingResult Calculate(
        IReadOnlyList<PricingLineInput> lines,
        Region region,
        DateOnly date)
    {
        if (lines is null || lines.Count == 0)
            throw new ArgumentException("At least one line is required.", nameof(lines));

        var multiplier = GetRegionMultiplier(region);

        var enrichedLines = lines
            .Select(l =>
            {
                var unitAfterRegion = Round(l.UnitPrice * multiplier);
                var subtotal = Round(unitAfterRegion * l.Quantity);
                return new PricingLineResult(l.ProductId, l.Quantity, unitAfterRegion, subtotal);
            })
            .ToList();

        var subtotal = Round(enrichedLines.Sum(l => l.LineSubtotal));
        var totalUnits = enrichedLines.Sum(l => l.Quantity);

        var candidates = new List<(decimal Total, AppliedDiscount Discount)>
        {
            (subtotal, AppliedDiscount.None)
        };

        var volume = TryVolumeDiscount(subtotal, totalUnits);
        if (volume is not null) candidates.Add(volume.Value);

        var blackFriday = TryBlackFriday(subtotal, date);
        if (blackFriday is not null) candidates.Add(blackFriday.Value);

        var holiday = TryHolidaySale(subtotal, enrichedLines, date);
        if (holiday is not null) candidates.Add(holiday.Value);

        var best = candidates.OrderBy(c => c.Total).First();
        var discountAmount = Round(subtotal - best.Total);

        return new PricingResult(
            Region: region,
            RegionMultiplier: multiplier,
            Subtotal: subtotal,
            DiscountAmount: discountAmount,
            Total: best.Total,
            AppliedDiscount: best.Discount,
            Lines: enrichedLines);
    }

    private static decimal GetRegionMultiplier(Region region) => region switch
    {
        Region.US => 1.00m,
        Region.Europe => 1.15m,
        Region.Asia => 1.05m,
        _ => throw new ArgumentOutOfRangeException(nameof(region))
    };

    private static (decimal Total, AppliedDiscount Discount)? TryVolumeDiscount(decimal subtotal, int totalUnits)
    {
        if (totalUnits >= 50) return (Round(subtotal * 0.70m), AppliedDiscount.VolumeTier3);
        if (totalUnits >= 10) return (Round(subtotal * 0.80m), AppliedDiscount.VolumeTier2);
        if (totalUnits >= 5) return (Round(subtotal * 0.90m), AppliedDiscount.VolumeTier1);
        return null;
    }

    private (decimal Total, AppliedDiscount Discount)? TryBlackFriday(decimal subtotal, DateOnly date)
    {
        return IsBlackFriday(date)
            ? (Round(subtotal * 0.75m), AppliedDiscount.BlackFriday)
            : null;
    }

    private (decimal Total, AppliedDiscount Discount)? TryHolidaySale(
        decimal subtotal,
        IReadOnlyList<PricingLineResult> lines,
        DateOnly date)
    {
        if (!_holidays.IsBankHoliday(date)) return null;

        var mostExpensiveLine = lines.OrderByDescending(l => l.UnitPriceAfterRegion).First();
        var discountOnLine = Round(mostExpensiveLine.LineSubtotal * 0.15m);
        return (Round(subtotal - discountOnLine), AppliedDiscount.HolidayMostExpensive);
    }

    public static bool IsBlackFriday(DateOnly date)
    {
        if (date.Month != 11) return false;
        var firstOfMonth = new DateOnly(date.Year, 11, 1);
        var offsetToThursday = ((int)DayOfWeek.Thursday - (int)firstOfMonth.DayOfWeek + 7) % 7;
        var fourthThursday = firstOfMonth.AddDays(offsetToThursday + 21);
        var blackFriday = fourthThursday.AddDays(1);
        return date == blackFriday;
    }

    private static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
}
