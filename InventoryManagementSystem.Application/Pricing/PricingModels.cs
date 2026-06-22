using InventoryManagementSystem.Domain.Enums;

namespace InventoryManagementSystem.Application.Pricing;

public enum AppliedDiscount
{
    None = 0,
    VolumeTier1 = 1,
    VolumeTier2 = 2,
    VolumeTier3 = 3,
    BlackFriday = 4,
    HolidayMostExpensive = 5
}

public sealed record PricingLineInput(Guid ProductId, decimal UnitPrice, int Quantity);

public sealed record PricingLineResult(
    Guid ProductId,
    int Quantity,
    decimal UnitPriceAfterRegion,
    decimal LineSubtotal);

public sealed record PricingResult(
    Region Region,
    decimal RegionMultiplier,
    decimal Subtotal,
    decimal DiscountAmount,
    decimal Total,
    AppliedDiscount AppliedDiscount,
    IReadOnlyList<PricingLineResult> Lines);
