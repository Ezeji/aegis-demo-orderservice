using Microsoft.EntityFrameworkCore;
using OrderService.Data;

namespace OrderService.Processing;

/// <summary>Processes a single pending order: applies the loyalty discount and completes it.</summary>
public sealed class OrderProcessingService(OrderDbContext db)
{
    public async Task<Order> ProcessAsync(long orderId, CancellationToken ct)
    {
        var order = await db.Orders.FirstAsync(o => o.Id == orderId, ct);

        // Lifetime statistics are aggregated in the database (COUNT/SUM) instead of
        // materializing and tracking the customer's full order history, which made
        // per-order cost grow with history size (INC-0001).
        // If future rules need individual orders, project only the required columns
        // with AsNoTracking rather than loading tracked entities.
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
