using Microsoft.EntityFrameworkCore;
using OrderService.Data;

namespace OrderService.Processing;

/// <summary>Processes a single pending order: applies the loyalty discount and completes it.</summary>
public sealed class OrderProcessingService(OrderDbContext db)
{
    public async Task<Order> ProcessAsync(long orderId, CancellationToken ct)
    {
        var order = await db.Orders.FirstAsync(o => o.Id == orderId, ct);

        var customer = await db.Customers
            .AsNoTracking()
            .FirstAsync(c => c.Id == order.CustomerId, ct);

        // Lifetime statistics are aggregated in the database. Do not materialize (and track)
        // the full order history: hot customers have very long histories (INC-0001).
        // COUNT and SUM are computed in a single query (INC-0011); the covering index
        // (CustomerId, Status, TotalCents) lets SQLite answer it from the index alone.
        var stats = await db.Orders
            .AsNoTracking()
            .Where(o => o.CustomerId == customer.Id && o.Status == OrderStatus.Completed)
            .GroupBy(o => o.CustomerId)
            .Select(g => new { Count = g.Count(), Spend = g.Sum(o => o.TotalCents) })
            .FirstOrDefaultAsync(ct);

        var lifetimeOrders = stats?.Count ?? 0;
        var lifetimeSpend = stats?.Spend ?? 0;

        order.DiscountCents = LoyaltyCalculator.DiscountCents(lifetimeOrders, lifetimeSpend, order.TotalCents);
        order.Status = OrderStatus.Completed;
        order.ProcessedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return order;
    }
}
