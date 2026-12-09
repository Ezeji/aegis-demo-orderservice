using Microsoft.EntityFrameworkCore;
using OpenTelemetry.Metrics;
using OrderService.Data;
using OrderService.Processing;
using OrderService.Telemetry;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<OrderDbContext>(o =>
    o.UseSqlite(builder.Configuration.GetConnectionString("Orders") ?? "Data Source=orders.db"));
builder.Services.AddScoped<OrderProcessingService>();
builder.Services.AddSingleton<OrderQueue>();
builder.Services.AddSingleton<OrderMetrics>();
builder.Services.AddHostedService<OrderProcessor>();
builder.Services.AddSingleton<LoadGenerator>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<LoadGenerator>());

builder.Services.AddOpenTelemetry()
    .WithMetrics(metrics => metrics
        .AddMeter(OrderMetrics.MeterName)
        .AddAspNetCoreInstrumentation()
        .AddView("orders.processing.duration",
            new ExplicitBucketHistogramConfiguration { Boundaries = OrderMetrics.DurationBuckets })
        .AddPrometheusExporter());

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
    await DataSeeder.SeedAsync(db,
        builder.Configuration.GetValue("Seed:Customers", 20),
        builder.Configuration.GetValue("Seed:OrdersPerCustomer", 25_000),
        app.Logger);
}

app.MapPrometheusScrapingEndpoint("/metrics");

app.MapGet("/healthz", () => Results.Ok(new { status = "ok", version = app.Configuration["APP_VERSION"] ?? "dev" }));

app.MapPost("/orders", async (CreateOrderRequest request, OrderDbContext db, OrderQueue queue, CancellationToken ct) =>
{
    if (request.TotalCents <= 0 || !await db.Customers.AnyAsync(c => c.Id == request.CustomerId, ct))
    {
        return Results.BadRequest(new { error = "Unknown customer or invalid total" });
    }

    var order = new Order { CustomerId = request.CustomerId, TotalCents = request.TotalCents, CreatedAt = DateTime.UtcNow };
    db.Orders.Add(order);
    await db.SaveChangesAsync(ct);
    await queue.EnqueueAsync(order.Id, ct);
    return Results.Accepted($"/orders/{order.Id}", new { order.Id });
});

app.MapGet("/orders/{id:long}", async (long id, OrderDbContext db, CancellationToken ct) =>
    await db.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.Id == id, ct) is { } order
        ? Results.Ok(order)
        : Results.NotFound());

app.MapPost("/admin/load", (int ratePerSecond, LoadGenerator generator) =>
{
    generator.RatePerSecond = ratePerSecond;
    return Results.Ok(new { ratePerSecond = generator.RatePerSecond });
});

app.Run();

public sealed record CreateOrderRequest(int CustomerId, long TotalCents);

public partial class Program;
