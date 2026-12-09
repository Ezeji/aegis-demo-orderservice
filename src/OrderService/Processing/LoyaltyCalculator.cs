namespace OrderService.Processing;

/// <summary>
/// Loyalty discount rules:
///  - Gold   (≥ 100 completed orders or ≥ 10,000.00 lifetime spend): 10 %
///  - Silver (≥ 10 completed orders): 5 %
///  - otherwise: no discount
/// </summary>
public static class LoyaltyCalculator
{
    public const long GoldSpendCents = 1_000_000;

    public static string Tier(int lifetimeOrders, long lifetimeSpendCents) =>
        lifetimeOrders >= 100 || lifetimeSpendCents >= GoldSpendCents ? "Gold"
        : lifetimeOrders >= 10 ? "Silver"
        : "None";

    public static long DiscountCents(int lifetimeOrders, long lifetimeSpendCents, long orderTotalCents) =>
        Tier(lifetimeOrders, lifetimeSpendCents) switch
        {
            "Gold" => orderTotalCents * 10 / 100,
            "Silver" => orderTotalCents * 5 / 100,
            _ => 0,
        };
}
