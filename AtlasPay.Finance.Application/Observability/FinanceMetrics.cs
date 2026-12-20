using System.Diagnostics.Metrics;

namespace AtlasPay.Finance.Application.Observability;

public sealed class FinanceMetrics
{
    public const string MeterName = "AtlasPay.Finance";

    private readonly Counter<long> _completedOperations;
    private readonly Counter<long> _commandExecutions;
    private readonly Histogram<double> _commandDuration;

    public FinanceMetrics(IMeterFactory meterFactory)
    {
        var meter = meterFactory.Create(MeterName);

        _completedOperations = meter.CreateCounter<long>(
            name: "atlaspay.finance.operations.completed",
            unit: "{operation}",
            description: "Number of newly committed finance operations");

        _commandExecutions = meter.CreateCounter<long>(
            "atlaspay.finance.command.executions",
            unit: "{execution}",
            description: "Finance command invocations by outcome");

        _commandDuration = meter.CreateHistogram<double>(
            "atlaspay.finance.command.duration",
            unit: "s",
            description: "Elapsed time for a finance command invocation");
    }

    internal void RecordCommand(FinanceOperation operation, string outcome, TimeSpan duration)
    {
        var operationTag = new KeyValuePair<string, object?>("operation", operation.ToString());
        var outcomeTag = new KeyValuePair<string, object?>("outcome", outcome);

        _commandExecutions.Add(1, operationTag, outcomeTag);
        _commandDuration.Record(duration.TotalSeconds, operationTag, outcomeTag);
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
