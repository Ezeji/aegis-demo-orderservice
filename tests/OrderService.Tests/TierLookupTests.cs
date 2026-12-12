using OrderService.Processing;

namespace OrderService.Tests;

public class TierLookupTests
{
    [Theory]
    [InlineData(3, 503290L)]
    [InlineData(3, 5L)]
    [InlineData(1, 10L)]
    [InlineData(7, 0L)]
    [InlineData(2, 503291L)]
    public void Resolve_does_not_throw_for_any_order_id(int customerId, long orderId) =>
        Assert.Equal(TierLookup.DefaultTier, TierLookup.Resolve(customerId, orderId));

    [Fact]
    public void Resolve_is_independent_of_order_id()
    {
        for (long orderId = 1; orderId <= 20; orderId++)
            Assert.Equal(TierLookup.Resolve(3, 1), TierLookup.Resolve(3, orderId));
    }
}
