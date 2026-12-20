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

builder.Services.AddFinanceDatabase(builder.Configuration);
builder.Services.AddAtlasPayObservability();
builder.Services.AddSingleton<WorkerMetrics>();

builder.Services.AddScoped<IOutboxRepository, OutboxRepository>();
builder.Services.AddSingleton<IEventPublisher, KafkaEventPublisher>();

builder.Services.AddHostedService<Worker>();

builder.Services
    .AddOpenTelemetry()
    .ConfigureResource(resource =>
        resource.AddService("atlaspay-finance-worker"))
    .WithMetrics(metrics =>
    {
        metrics.AddRuntimeInstrumentation();
        metrics.AddMeter(Metrics.MeterName, WorkerMetrics.MeterName);

        metrics.AddOtlpExporter(options =>
        {
            options.Protocol = OtlpExportProtocol.HttpProtobuf;

            options.Endpoint = new Uri(
                builder.Configuration["Telemetry:MetricsEndpoint"]!);
        });
    });

var host = builder.Build();
await host.Services.InitializeFinanceDatabaseAsync();
await host.RunAsync();
