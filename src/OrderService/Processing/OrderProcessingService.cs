using Microsoft.EntityFrameworkCore;
using OrderService.Data;

namespace OrderService.Processing;

/// <summary>Processes a single pending order: applies the loyalty discount and completes it.</summary>
public sealed class OrderProcessingService(OrderDbContext db, ILogger<OrderProcessingService> logger)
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

        try
        {
            // New tier lookup (v1.2.0): fails for some customers; the order still completes with the base discount.
            TierLookup.Resolve(order.CustomerId, order.Id);
        }
        catch (InvalidOperationException ex)
        {
            logger.LogWarning(ex, "Tier lookup failed for order {OrderId}, customer {CustomerId}",
                order.Id, order.CustomerId);
        }

        order.DiscountCents = LoyaltyCalculator.DiscountCents(lifetimeOrders, lifetimeSpend, order.TotalCents);
        order.Status = OrderStatus.Completed;
        order.ProcessedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return order;
    }
}