
using AtlasPay.Finance.Application.Abstractions.Persistence;
using AtlasPay.Finance.Worker.Messaging;
using AtlasPay.Observability.Metrics;
using System.Diagnostics;

namespace AtlasPay.Finance.Worker;

public sealed class Worker(
    ILogger<Worker> logger,
    IServiceScopeFactory scopeFactory,
    IEventPublisher publisher,
    WorkerMetrics metrics) : BackgroundService
{
    private readonly string _workerId =
        $"finance-worker-{Guid.NewGuid():N}";

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        logger.LogInformation(
            "Outbox Worker {WorkerId} started.",
            _workerId);

        using var timer = new PeriodicTimer(
            TimeSpan.FromSeconds(5));

        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await ProcessBatchAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException)
            when (stoppingToken.IsCancellationRequested)
        {
            logger.LogInformation("Outbox Worker stopped.");
        }
    }

    private async Task ProcessBatchAsync(
       CancellationToken ct)
    {
        await using var scope =
            scopeFactory.CreateAsyncScope();

        var repository = scope.ServiceProvider
            .GetRequiredService<IOutboxRepository>();

        var claimedIds = await repository.ClaimBatchAsync(
           _workerId,
           batchSize: 3,
           leaseDuration: TimeSpan.FromSeconds(30),
           ct: ct);

        var messages = await repository.GetClaimedAsync(
            _workerId,
            claimedIds,
            ct);
        foreach (var message in messages)
        {
            if (message.Attempts > 0)
                metrics.RecordRetry();

            var started = Stopwatch.GetTimestamp();
            var outcome = OutboxOutcome.Error;
            try
            {
                await publisher.PublishAsync(
                    message.Id,
                    message.EventType,
                    message.Payload,
                    ct);

                var marked = await repository.MarkPublishedAsync(
                    message.Id,
                    _workerId,
                    ct);

                if (!marked)
                {
                    outcome = OutboxOutcome.LeaseLost;
                    logger.LogWarning(
                        "Event {EventId} was published, but its " +
                        "lease was no longer valid.",
                        message.Id);

                    continue;
                }

                outcome = OutboxOutcome.Success;
                logger.LogInformation(
                    "Successfully published event {EventId}",
                    message.Id);
            }
            catch (OperationCanceledException)
                when (ct.IsCancellationRequested)
            {
                outcome = OutboxOutcome.Cancelled;
                throw;
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex,
                    "Failed to publish event {EventId}",
                    message.Id);

                try
                {
                    var scheduled = await repository.MarkFailedAsync(
                        message.Id,
                        _workerId,
                        ex.Message,
                        ct);

                    if (!scheduled)
                    {
                        logger.LogWarning(
                            "Could not schedule retry for event {EventId}; " +
                            "lease may have expired.",
                            message.Id);
                    }
                }
                catch (Exception retryEx)
                {
                    logger.LogError(
                        retryEx,
                        "Failed to update retry state for event {EventId}",
                        message.Id);
                }
            }
            finally
            {
                metrics.RecordOutbox(outcome, Stopwatch.GetElapsedTime(started));
            }
        }
    }
}
