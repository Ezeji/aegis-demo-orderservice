using Microsoft.EntityFrameworkCore;
using OrderService.Data;

namespace OrderService.Processing;

/// <summary>Processes a single pending order: applies the loyalty discount and completes it.</summary>
public sealed class OrderProcessingService(OrderDbContext db)
{
    public async Task<Order> ProcessAsync(long orderId, CancellationToken ct)
    {
        var order = await db.Orders.FirstAsync(o => o.Id == orderId, ct);

        // Lifetime statistics are aggregated in the database.
        var history = db.Orders
            .AsNoTracking()
            .Where(o => o.CustomerId == order.CustomerId && o.Status == OrderStatus.Completed);

        // The tier only depends on whether the customer reached GoldOrderCount orders, so the count is capped
        // (bounded index read) instead of scanning the full, ever-growing history for every order.
        var lifetimeOrders = await history.Select(o => o.Id).Take(LoyaltyCalculator.GoldOrderCount).CountAsync(ct);

        // Spend only matters below the Gold order threshold; there the history has fewer than GoldOrderCount rows.
        var lifetimeSpend = lifetimeOrders == 0 || lifetimeOrders >= LoyaltyCalculator.GoldOrderCount
            ? 0
            : await history.SumAsync(o => o.TotalCents, ct);

        order.DiscountCents = LoyaltyCalculator.DiscountCents(lifetimeOrders, lifetimeSpend, order.TotalCents);
        order.Status = OrderStatus.Completed;
        order.ProcessedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return order;
    }
}
