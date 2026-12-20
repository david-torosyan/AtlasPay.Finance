using AtlasPay.Finance.Infrastructure.Observability;
using AtlasPay.Finance.Api.Security;
using AtlasPay.Finance.Application.Abstractions.Identity;
using AtlasPay.Finance.Application.Accounts.Commands.ActivateAccount;
using AtlasPay.Finance.Application.Accounts.Commands.CreateAccount;
using AtlasPay.Finance.Application.Accounts.Commands.FreezeAccount;
using AtlasPay.Finance.Application.Accounts.Commands.UnfreezeAccount;
using AtlasPay.Finance.Application.Accounts.Queries.GetAccount;
using AtlasPay.Finance.Application.Accounts.Queries.GetAccountBalance;
using AtlasPay.Finance.Application.Accounts.Queries.GetAccounts;
using AtlasPay.Finance.Application.Deposits.Commands.DepositMoney;
using AtlasPay.Finance.Application.Ledger.Queries.CheckLedgerIntegrity;
using AtlasPay.Finance.Application.Ledger.Queries.ReconcileLedger;
using AtlasPay.Finance.Application.Observability;
using AtlasPay.Finance.Application.Transfers.Commands.ReverseTransfer;
using AtlasPay.Finance.Application.Transfers.Commands.TransferMoney;
using AtlasPay.Finance.Application.Transfers.Queries.GetAccountTransactions;
using AtlasPay.Finance.Application.Transfers.Queries.GetTransfer;
using AtlasPay.Finance.Application.Withdrawals.Commands;
using AtlasPay.Finance.Exceptions;
using AtlasPay.Finance.Infrastructure;
using AtlasPay.Observability;
using AtlasPay.Observability.Metrics;
using AtlasPay.Observability.Tracing;
using AtlasPay.Security.Authentication;
using Npgsql;
using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.AddAtlasPayLogging();

builder.Services.AddHealthChecks();

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(
            new JsonStringEnumConverter());
    });

builder.Services.AddOpenApi();

builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddScoped<CreateAccountHandler>();
builder.Services.AddScoped<GetAccountHandler>();
builder.Services.AddScoped<GetAccountsHandler>();
builder.Services.AddScoped<ActivateAccountHandler>();
builder.Services.AddScoped<FreezeAccountHandler>();
builder.Services.AddScoped<UnfreezeAccountHandler>();
builder.Services.AddScoped<GetAccountBalanceHandler>();
builder.Services.AddScoped<TransferMoneyHandler>();
builder.Services.AddScoped<GetTransferHandler>();
builder.Services.AddScoped<GetAccountTransactionsHandler>();
builder.Services.AddScoped<DepositMoneyHandler>();
builder.Services.AddScoped<WithdrawalMoneyHandler>();
builder.Services.AddScoped<ReverseTransferHandler>();
builder.Services.AddScoped<ReconcileLedgerHandler>();
builder.Services.AddScoped<CheckLedgerIntegrityHandler>();
builder.Services.AddScoped<ICurrentCustomer, CurrentCustomer>();

builder.Services.AddAtlasPayObservability();
builder.Services.AddSingleton<FinanceMetrics>();

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddHttpContextAccessor();
builder.Services.AddAtlasPayJwtAuthentication(builder.Configuration);
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("FinanceCustomer", policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.RequireClaim("customer_id");
    });

const string serviceName = "finance-api";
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
        metrics.AddAspNetCoreInstrumentation();
        metrics.AddRuntimeInstrumentation();

        metrics.AddMeter(FinanceMetrics.MeterName, Metrics.MeterName);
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
        .AddAspNetCoreInstrumentation(options =>
        {
            options.Filter = context =>
                !context.Request.Path.StartsWithSegments("/health") &&
                !context.Request.Path.StartsWithSegments("/metrics") &&
                !context.Request.Path.StartsWithSegments("/openapi");
        })
        .AddHttpClientInstrumentation()
        .AddNpgsql()
        .AddProcessor(new TracePrivacyProcessor())
        .AddAtlasPayTracing(
            endpoint ?? throw new InvalidOperationException("Telemetry:Tracing:Endpoint is required."),
            ratio, OtlpExportProtocol.HttpProtobuf));
}

var app = builder.Build();

var destination = enabled ? new Uri(endpoint!) : null;
app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("Tracing").LogInformation(
    $"Tracing enabled={enabled} service={serviceName} sampler=ParentBased(TraceIdRatioBased({ratio})) " +
    $"protocol=http/protobuf destination={destination?.Host}:{destination?.Port}");

await app.Services.InitializeFinanceDatabaseAsync();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHealthChecks("/health");
app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.UseExceptionHandler();

app.Run();
