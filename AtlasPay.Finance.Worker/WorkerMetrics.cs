using AtlasPay.Observability.Metrics;
using System.Diagnostics.Metrics;

namespace AtlasPay.Finance.Worker;

public sealed class WorkerMetrics
{
    public const string MeterName = "AtlasPay.Worker";

    private readonly Counter<long> _outboxMessages;
    private readonly Histogram<double> _outboxDuration;
    private readonly Counter<long> _kafkaPublications;
    private readonly Histogram<double> _kafkaDuration;
    private readonly Counter<long> _retryAttempts;

    public WorkerMetrics(IMeterFactory meterFactory)
    {
        var meter = meterFactory.Create(MeterName);
        _outboxMessages = meter.CreateCounter<long>(
            "atlaspay.outbox.messages", "{message}", "Outbox processing attempts by outcome");
        _outboxDuration = meter.CreateHistogram<double>(
            "atlaspay.outbox.processing.duration", "s", "Time spent publishing and updating outbox state");
        _kafkaPublications = meter.CreateCounter<long>(
            "atlaspay.kafka.publications", "{publication}", "Kafka publication attempts by outcome");
        _kafkaDuration = meter.CreateHistogram<double>(
            "atlaspay.kafka.publication.duration", "s", "Time spent awaiting Kafka publication");
        _retryAttempts = meter.CreateCounter<long>(
            "atlaspay.outbox.retry.attempts", "{attempt}", "Outbox attempts started after a recorded failure");
    }

    internal void RecordRetry() => _retryAttempts.Add(1);

    internal void RecordOutbox(string outcome, TimeSpan duration)
    {
        var tag = new KeyValuePair<string, object?>("outcome", outcome);
        _outboxMessages.Add(1, tag);
        _outboxDuration.Record(duration.TotalSeconds, tag);
    }

    internal void RecordKafka(CommandOutcome outcome, TimeSpan duration)
    {
        var tag = new KeyValuePair<string, object?>("outcome", outcome.ToString().ToLowerInvariant());
        _kafkaPublications.Add(1, tag);
        _kafkaDuration.Record(duration.TotalSeconds, tag);
    }
}
