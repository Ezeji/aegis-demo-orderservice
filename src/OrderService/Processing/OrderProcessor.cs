using System.Diagnostics;
using System.Threading.Channels;
using OrderService.Telemetry;

namespace OrderService.Processing;

/// <summary>In-process queue of order ids awaiting processing.</summary>
public sealed class OrderQueue
{
    private readonly Channel<long> _channel = Channel.CreateBounded<long>(new BoundedChannelOptions(10_000)
    {
        FullMode = BoundedChannelFullMode.DropOldest,
        SingleReader = true,
    });

    public ValueTask EnqueueAsync(long orderId, CancellationToken ct) => _channel.Writer.WriteAsync(orderId, ct);
    public IAsyncEnumerable<long> ReadAllAsync(CancellationToken ct) => _channel.Reader.ReadAllAsync(ct);
    public int Count => _channel.Reader.Count;
}

/// <summary>Background worker that processes queued orders one at a time and records metrics.</summary>
public sealed class OrderProcessor(
    OrderQueue queue,
    IServiceScopeFactory scopes,
    OrderMetrics metrics,
    ILogger<OrderProcessor> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var orderId in queue.ReadAllAsync(stoppingToken))
        {
            var sw = Stopwatch.StartNew();
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var service = scope.ServiceProvider.GetRequiredService<OrderProcessingService>();
                await service.ProcessAsync(orderId, stoppingToken);
                metrics.RecordProcessed(sw.Elapsed, succeeded: true);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                metrics.RecordProcessed(sw.Elapsed, succeeded: false);
                logger.LogError(ex, "Failed to process order {OrderId}", orderId);
            }
        }
    }
}
