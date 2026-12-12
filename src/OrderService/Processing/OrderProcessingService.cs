using Microsoft.EntityFrameworkCore;
using OrderService.Data;

namespace OrderService.Processing;

/// <summary>Processes a single pending order: applies the loyalty discount and completes it.</summary>
public sealed class OrderProcessingService(OrderDbContext db)
{
    public async Task<Order> ProcessAsync(long orderId, CancellationToken ct)
    {
        var order = await db.Orders.FirstAsync(o => o.Id == orderId, ct);

        // Lifetime statistics are aggregated in the database. Do not materialize the
        // customer's full (potentially very large) history as tracked entities; future
        // per-order rules should project or aggregate server-side instead.
        var history = db.Orders
            .AsNoTracking()
            .Where(o => o.CustomerId == order.CustomerId && o.Status == OrderStatus.Completed);

        var lifetimeOrders = await history.CountAsync(ct);
        var lifetimeSpend = lifetimeOrders == 0 ? 0 : await history.SumAsync(o => o.TotalCents, ct);

        order.DiscountCents = LoyaltyCalculator.DiscountCents(lifetimeOrders, lifetimeSpend, order.TotalCents);
        order.Status = OrderStatus.Completed;
        order.ProcessedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return order;
    }
}