using AtlasPay.Finance.Application.Abstractions.Persistence;
using AtlasPay.Finance.Infrastructure;
using AtlasPay.Finance.Infrastructure.Persistence.Repositories;
using AtlasPay.Finance.Worker;
using AtlasPay.Finance.Worker.Messaging;
using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddFinanceDatabase(builder.Configuration);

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
