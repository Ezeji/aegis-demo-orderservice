using OrderService.Data;

namespace OrderService.Processing;

/// <summary>Generates a steady stream of synthetic orders (default 10/s) with a skewed customer distribution.</summary>
public sealed class LoadGenerator(
    OrderQueue queue,
    IServiceScopeFactory scopes,
    IConfiguration configuration,
    ILogger<LoadGenerator> logger) : BackgroundService
{
    private readonly Random _random = new();
    private volatile int _ratePerSecond = configuration.GetValue("Load:RatePerSecond", 10);

    public int RatePerSecond
    {
        get => _ratePerSecond;
        set => _ratePerSecond = Math.Clamp(value, 0, 200);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var customers = configuration.GetValue("Seed:Customers", 20);
        await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
        logger.LogInformation("Load generator started at {Rate} orders/s", RatePerSecond);

        while (!stoppingToken.IsCancellationRequested)
        {
            var rate = RatePerSecond;
            if (rate == 0)
            {
                await Task.Delay(500, stoppingToken);
                continue;
            }

            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
                // 70 % of traffic comes from the five most active customers.
                var customerId = _random.NextDouble() < 0.7 ? _random.Next(1, 6) : _random.Next(6, customers + 1);
                var order = new Order
                {
                    CustomerId = customerId,
                    TotalCents = _random.Next(1_000, 20_000),
                    CreatedAt = DateTime.UtcNow,
                };
                db.Orders.Add(order);
                await db.SaveChangesAsync(stoppingToken);
                await queue.EnqueueAsync(order.Id, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Load generator failed to create order");
            }

            await Task.Delay(TimeSpan.FromSeconds(1.0 / rate), stoppingToken);
        }
    }
}
