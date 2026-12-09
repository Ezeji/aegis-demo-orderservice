using System.Diagnostics.Metrics;

namespace OrderService.Telemetry;

/// <summary>
/// OpenTelemetry metrics for order processing. Exported to Prometheus as:
///   orders_processing_duration_seconds_* (histogram), orders_processed_total{outcome}, orderservice_build_info{version,commit}
/// </summary>
public sealed class OrderMetrics : IDisposable
{
    public const string MeterName = "OrderService";

    public static readonly double[] DurationBuckets =
        [0.005, 0.01, 0.025, 0.05, 0.1, 0.25, 0.5, 1, 2.5, 5, 10];

    private readonly Meter _meter;
    private readonly Histogram<double> _duration;
    private readonly Counter<long> _processed;

    public OrderMetrics(IMeterFactory meterFactory, IConfiguration configuration)
    {
        _meter = meterFactory.Create(MeterName);
        _duration = _meter.CreateHistogram<double>("orders.processing.duration", unit: "s",
            description: "Time spent processing a single order");
        _processed = _meter.CreateCounter<long>("orders.processed", unit: "{order}",
            description: "Orders processed, by outcome");

        var version = configuration["APP_VERSION"] ?? "dev";
        var commit = configuration["APP_COMMIT"] ?? "unknown";
        _meter.CreateObservableGauge("orderservice.build.info",
            () => new Measurement<int>(1,
                new KeyValuePair<string, object?>("version", version),
                new KeyValuePair<string, object?>("commit", commit)),
            description: "Build information of the running OrderService");
    }

    public void RecordProcessed(TimeSpan elapsed, bool succeeded)
    {
        _duration.Record(elapsed.TotalSeconds);
        _processed.Add(1, new KeyValuePair<string, object?>("outcome", succeeded ? "succeeded" : "failed"));
    }

    public void Dispose() => _meter.Dispose();
}
