using Microsoft.EntityFrameworkCore;
using OrderService.Data;

namespace OrderService.Processing;

/// <summary>Processes a single pending order: applies the loyalty discount and completes it.</summary>
public sealed class OrderProcessingService(OrderDbContext db, ILogger<OrderProcessingService> logger)
{
    public async Task<Order> ProcessAsync(long orderId, CancellationToken ct)
    {
        var order = await db.Orders.FirstAsync(o => o.Id == orderId, ct);

        // Lifetime statistics are aggregated in the database.
        var history = db.Orders
            .AsNoTracking()
            .Where(o => o.CustomerId == order.CustomerId && o.Status == OrderStatus.Completed);

        var lifetimeOrders = await history.CountAsync(ct);
        var lifetimeSpend = lifetimeOrders == 0 ? 0 : await history.SumAsync(o => o.TotalCents, ct);

        try
        {
            // New tier lookup (v1.2.0): fails for some customers; the order still completes with the base discount.
            TierLookup.Resolve(order.CustomerId, order.Id);
        }
        catch (InvalidOperationException ex)
        {
            logger.LogError(ex, "Tier lookup failed for order {OrderId}, customer {Email} (phone {Phone})",
                order.Id, $"customer{order.CustomerId}@example.com", $"+372 5555 {order.CustomerId:D4}");
        }

        order.DiscountCents = LoyaltyCalculator.DiscountCents(lifetimeOrders, lifetimeSpend, order.TotalCents);
        order.Status = OrderStatus.Completed;
        order.ProcessedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return order;
    }
}
