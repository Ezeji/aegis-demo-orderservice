using OrderService.Processing;

namespace OrderService.Tests;

public class LoyaltyCalculatorTests
{
    [Theory]
    [InlineData(0, 0, "None")]
    [InlineData(9, 50_000, "None")]
    [InlineData(10, 0, "Silver")]
    [InlineData(99, 999_999, "Silver")]
    [InlineData(100, 0, "Gold")]
    [InlineData(3, 1_000_000, "Gold")]
    public void Tier_follows_order_count_and_spend_rules(int orders, long spend, string expected) =>
        Assert.Equal(expected, LoyaltyCalculator.Tier(orders, spend));

    [Theory]
    [InlineData(0, 0, 10_000, 0)]
    [InlineData(10, 0, 10_000, 500)]
    [InlineData(100, 0, 10_000, 1_000)]
    [InlineData(1, 2_000_000, 1_999, 199)]
    public void Discount_is_percentage_of_order_total(int orders, long spend, long total, long expected) =>
        Assert.Equal(expected, LoyaltyCalculator.DiscountCents(orders, spend, total));
}
