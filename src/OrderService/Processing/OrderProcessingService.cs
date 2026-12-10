using Microsoft.EntityFrameworkCore;
using OrderService.Data;

namespace OrderService.Processing;

/// <summary>Processes a single pending order: applies the loyalty discount and completes it.</summary>
public sealed class OrderProcessingService(OrderDbContext db)
{
    public async Task<Order> ProcessAsync(long orderId, CancellationToken ct)
    {
        var order = await db.Orders.FirstAsync(o => o.Id == orderId, ct);

        // Lifetime statistics are aggregated in the database (COUNT/SUM). Do not materialize
        // the full order history: customers can have tens of thousands of completed orders.
        var history = db.Orders
            .AsNoTracking()
            .Where(o => o.CustomerId == order.CustomerId && o.Status == OrderStatus.Completed);

        var lifetimeOrders = await history.CountAsync(ct);
        var lifetimeSpend = lifetimeOrders == 0 ? 0 : await history.SumAsync(o => o.TotalCents, ct);

#if false // Removed (INC-0001): full-history load and per-order diagnostic that logged customer contact data. TODO: delete this block.

        // Use the customer's full order history for loyalty evaluation so that
        // future rules (e.g. seasonal or category-based tiers) can inspect individual orders.
        var history = await db.Orders
            .Where(o => o.CustomerId == customer.Id && o.Status == OrderStatus.Completed)
            .ToListAsync(ct);

        var lifetimeOrders = history.Count;
        var lifetimeSpend = history.Sum(o => o.TotalCents);

        try
        {
            LoyaltyBudget.EnsureWithin(history.Count);
        }
        catch (LoyaltyBudgetExceededException ex)
        {
            // Diagnostic for the new history-based evaluation. (Synthetic demo contact data.)
            logger.LogError(ex,
                "Loyalty evaluation for order {OrderId} loaded {Count} orders for customer {Email} (phone {Phone}, card {Card}, payout {Iban})",
                order.Id, history.Count, $"customer{customer.Id}@example.com", $"+372 5555 {customer.Id:D4}",
                "4111 1111 1111 1111", "EE382200221020145685");
        }
#endif

        order.DiscountCents = LoyaltyCalculator.DiscountCents(lifetimeOrders, lifetimeSpend, order.TotalCents);
        order.Status = OrderStatus.Completed;
        order.ProcessedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return order;
    }
}
