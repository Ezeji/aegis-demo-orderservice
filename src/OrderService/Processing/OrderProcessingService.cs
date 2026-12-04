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
            .FirstAsync(c => c.Id == order.CustomerId, ct);

        // Use the customer's full order history for loyalty evaluation so that
        // future rules (e.g. seasonal or category-based tiers) can inspect individual orders.
        var history = await db.Orders
            .Where(o => o.CustomerId == customer.Id && o.Status == OrderStatus.Completed)
            .ToListAsync(ct);

        var lifetimeOrders = history.Count;
        var lifetimeSpend = history.Sum(o => o.TotalCents);

        order.DiscountCents = LoyaltyCalculator.DiscountCents(lifetimeOrders, lifetimeSpend, order.TotalCents);
        order.Status = OrderStatus.Completed;
        order.ProcessedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return order;
    }
}
