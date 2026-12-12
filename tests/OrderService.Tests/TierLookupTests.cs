using OrderService.Processing;

namespace OrderService.Tests;

public class TierLookupTests
{
    [Theory]
    [InlineData(7)]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(5)]
    [InlineData(int.MaxValue)]
    public void Resolve_never_throws_and_falls_back_to_default_tier(int customerId) =>
        Assert.Equal(TierLookup.DefaultTier, TierLookup.Resolve(customerId));
}
