using Microsoft.EntityFrameworkCore;
using OrderService.Data;

namespace OrderService.Processing;

/// <summary>Processes a single pending order: applies the loyalty discount and completes it.</summary>
public sealed class OrderProcessingService(OrderDbContext db)
{
    private const int GoldOrderThreshold = 100;

    public async Task<Order> ProcessAsync(long orderId, CancellationToken ct)
    {
        var order = await db.Orders.FirstAsync(o => o.Id == orderId, ct);

        // Lifetime statistics are aggregated in the database.
        var history = db.Orders
            .AsNoTracking()
            .Where(o => o.CustomerId == order.CustomerId && o.Status == OrderStatus.Completed);

        // Bounded lookup: the tier only depends on whether the customer reached the Gold order
        // threshold, so never scan more than GoldOrderThreshold rows of the (unbounded) history.
        var lifetimeOrders = await history
            .OrderBy(o => o.Id)
            .Select(o => o.Id)
            .Take(GoldOrderThreshold)
            .CountAsync(ct);

        // Spend only matters below the order threshold, where the history is small (< 100 rows).
        var lifetimeSpend = lifetimeOrders == 0 || lifetimeOrders >= GoldOrderThreshold
            ? 0
            : await history.SumAsync(o => o.TotalCents, ct);

        order.DiscountCents = LoyaltyCalculator.DiscountCents(lifetimeOrders, lifetimeSpend, order.TotalCents);
        order.Status = OrderStatus.Completed;
        order.ProcessedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return order;
    }
}
