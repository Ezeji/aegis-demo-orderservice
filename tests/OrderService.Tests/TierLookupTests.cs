using OrderService.Processing;

namespace OrderService.Tests;

public class TierLookupTests
{
    [Theory]
    [InlineData(7, 649595L)]
    [InlineData(7, 5L)]
    [InlineData(1, 10L)]
    [InlineData(0, 0L)]
    [InlineData(42, 1L)]
    [InlineData(42, 3L)]
    public void Resolve_does_not_throw_and_returns_default_tier_for_any_order_id(int customerId, long orderId) =>
        Assert.Equal(TierLookup.DefaultTier, TierLookup.Resolve(customerId, orderId));

    [Fact]
    public void Resolve_is_independent_of_order_id()
    {
        for (long orderId = 1; orderId <= 20; orderId++)
            Assert.Equal(TierLookup.Resolve(7, 1), TierLookup.Resolve(7, orderId));
    }
}
