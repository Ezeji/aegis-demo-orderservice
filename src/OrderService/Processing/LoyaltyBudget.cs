namespace OrderService.Processing;

/// <summary>Guards the per-order loyalty evaluation against loading too much history.</summary>
public static class LoyaltyBudget
{
    public const int MaxHistoryOrders = 5_000;

    public static void EnsureWithin(int historyOrders)
    {
        if (historyOrders > MaxHistoryOrders)
            throw new LoyaltyBudgetExceededException(historyOrders);
    }
}

public sealed class LoyaltyBudgetExceededException(int historyOrders)
    : Exception($"Loyalty evaluation loaded {historyOrders} orders (budget {LoyaltyBudget.MaxHistoryOrders}).");
