using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using OrderService.Data;
using OrderService.Processing;

namespace OrderService.Tests;

public sealed class OrderProcessorTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly OrderDbContext _db;

    public OrderProcessorTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();
        _db = new OrderDbContext(new DbContextOptionsBuilder<OrderDbContext>().UseSqlite(_connection).Options);
        _db.Database.EnsureCreated();
        _db.Customers.AddRange(new Customer { Id = 1, Name = "New" }, new Customer { Id = 2, Name = "Regular" },
            new Customer { Id = 3, Name = "Loyal" }, new Customer { Id = 4, Name = "Big spender" });
        _db.SaveChanges();
    }

    private void AddHistory(int customerId, int count, long totalCents, string status = OrderStatus.Completed)
    {
        for (var i = 0; i < count; i++)
        {
            _db.Orders.Add(new Order { CustomerId = customerId, TotalCents = totalCents, Status = status, CreatedAt = DateTime.UtcNow });
        }
        _db.SaveChanges();
    }

    private async Task<Order> ProcessNewOrder(int customerId, long totalCents)
    {
        var order = new Order { CustomerId = customerId, TotalCents = totalCents, CreatedAt = DateTime.UtcNow };
        _db.Orders.Add(order);
        await _db.SaveChangesAsync();
        _db.ChangeTracker.Clear();
        return await new OrderProcessingService(_db,
                Microsoft.Extensions.Logging.Abstractions.NullLogger<OrderProcessingService>.Instance)
            .ProcessAsync(order.Id, CancellationToken.None);
    }

    [Fact]
    public async Task New_customer_gets_no_discount_and_order_completes()
    {
        var order = await ProcessNewOrder(1, 10_000);
        Assert.Equal(0, order.DiscountCents);
        Assert.Equal(OrderStatus.Completed, order.Status);
        Assert.NotNull(order.ProcessedAt);
    }

    [Fact]
    public async Task Regular_customer_gets_silver_discount()
    {
        AddHistory(2, 12, 1_000);
        var order = await ProcessNewOrder(2, 10_000);
        Assert.Equal(500, order.DiscountCents);
    }

    [Fact]
    public async Task Loyal_customer_gets_gold_discount()
    {
        AddHistory(3, 120, 1_000);
        var order = await ProcessNewOrder(3, 10_000);
        Assert.Equal(1_000, order.DiscountCents);
    }

    [Fact]
    public async Task Big_spender_gets_gold_discount_from_spend()
    {
        AddHistory(4, 2, 600_000);
        var order = await ProcessNewOrder(4, 10_000);
        Assert.Equal(1_000, order.DiscountCents);
    }

    [Fact]
    public async Task Customer_at_gold_order_threshold_gets_gold_discount()
    {
        AddHistory(3, 100, 1_000);
        var order = await ProcessNewOrder(3, 10_000);
        Assert.Equal(1_000, order.DiscountCents);
    }

    [Fact]
    public async Task Customer_just_below_gold_order_threshold_gets_silver_discount()
    {
        AddHistory(3, 99, 1_000);
        var order = await ProcessNewOrder(3, 10_000);
        Assert.Equal(500, order.DiscountCents);
    }

    [Fact]
    public async Task Pending_and_failed_orders_do_not_count_towards_loyalty()
    {
        AddHistory(2, 8, 1_000);
        AddHistory(2, 5, 1_000, OrderStatus.Failed);
        AddHistory(2, 5, 1_000, OrderStatus.Pending);
        var order = await ProcessNewOrder(2, 10_000);
        Assert.Equal(0, order.DiscountCents);
    }

    [Fact]
    public async Task Large_history_is_aggregated_in_database_and_not_loaded_into_memory()
    {
        AddHistory(3, LoyaltyBudget.MaxHistoryOrders + 1_000, 1_000);
        _db.ChangeTracker.Clear();
        var order = await ProcessNewOrder(3, 10_000);
        Assert.Equal(1_000, order.DiscountCents);
        // Only the processed order itself may be tracked; history rows must not be materialized.
        Assert.Single(_db.ChangeTracker.Entries<Order>());
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }
}
