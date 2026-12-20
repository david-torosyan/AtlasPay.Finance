using Npgsql;
using OpenTelemetry.Trace;
using AtlasPay.Observability.Tracing;
using AtlasPay.Finance.Infrastructure.Observability;
using AtlasPay.Finance.Application.Abstractions.Persistence;
using AtlasPay.Finance.Infrastructure;
using AtlasPay.Finance.Infrastructure.Persistence.Repositories;
using AtlasPay.Finance.Worker;
using AtlasPay.Finance.Worker.Messaging;
using AtlasPay.Observability;
using AtlasPay.Observability.Metrics;
using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;

var builder = Host.CreateApplicationBuilder(args);
builder.Logging.AddAtlasPayLogging();

builder.Services.AddFinanceDatabase(builder.Configuration);
builder.Services.AddAtlasPayObservability();

builder.Services.AddScoped<IOutboxRepository, OutboxRepository>();
builder.Services.AddSingleton<IEventPublisher, KafkaEventPublisher>();

builder.Services.AddHostedService<Worker>();

const string serviceName = "finance-worker";
var tracing = builder.Configuration.GetSection("Telemetry:Tracing");
var enabled = tracing.GetValue<bool>("Enabled");
var ratio = tracing.GetValue("SamplingRatio", 1.0);
var endpoint = tracing["Endpoint"];

// Exception events can contain database values, URLs and other private data.
builder.Configuration["OTEL_SPAN_EVENT_COUNT_LIMIT"] = "0";
var telemetry = builder.Services
    .AddOpenTelemetry()
    .ConfigureResource(resource =>
        resource.AddService(serviceName))
    .WithMetrics(metrics =>
    {
        metrics.AddRuntimeInstrumentation();
        metrics.AddMeter(WorkerMetrics.MeterName);

        metrics.AddOtlpExporter(options =>
        {
            options.Protocol = OtlpExportProtocol.HttpProtobuf;

            options.Endpoint = new Uri(
                builder.Configuration["Telemetry:MetricsEndpoint"]!);
        });
    });

if (enabled)
{
    telemetry.WithTracing(traces => traces
        .AddHttpClientInstrumentation()
        .AddNpgsql()
        .AddProcessor(new TracePrivacyProcessor())
        .AddAtlasPayTracing(
            endpoint ?? throw new InvalidOperationException("Telemetry:Tracing:Endpoint is required."),
            ratio, OtlpExportProtocol.HttpProtobuf));
}

var host = builder.Build();

var destination = enabled ? new Uri(endpoint!) : null;
host.Services.GetRequiredService<ILoggerFactory>().CreateLogger("Tracing").LogInformation(
    $"Tracing enabled={enabled} service={serviceName} sampler=ParentBased(TraceIdRatioBased({ratio})) " +
    $"protocol=http/protobuf destination={destination?.Host}:{destination?.Port}");
await host.Services.InitializeFinanceDatabaseAsync();
await host.RunAsync();
