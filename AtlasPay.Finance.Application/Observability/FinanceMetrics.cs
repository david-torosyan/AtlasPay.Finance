using System.Diagnostics.Metrics;

namespace AtlasPay.Finance.Application.Observability;

public sealed class FinanceMetrics
{
    public const string MeterName = "AtlasPay.Finance";

    private readonly Counter<long> _completedOperations;

    public FinanceMetrics(IMeterFactory meterFactory)
    {
        var meter = meterFactory.Create(MeterName);

        _completedOperations = meter.CreateCounter<long>(
            name: "atlaspay.finance.operations.completed",
            unit: "{operation}",
            description: "Number of newly committed finance operations");
    }

    public void RecordCompleted(FinanceOperation operation)
    {
        _completedOperations.Add(
            1,
            new KeyValuePair<string, object?>(
                "operation",
                operation.ToString()));
    }
}
