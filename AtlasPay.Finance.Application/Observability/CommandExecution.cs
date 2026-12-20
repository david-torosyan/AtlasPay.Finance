using AtlasPay.Observability.Tracing;
using System.Diagnostics;
using AtlasPay.Finance.Application.Deposits.Exceptions;
using AtlasPay.Finance.Application.Exceptions;
using AtlasPay.Finance.Application.Transfers.Exceptions;
using AtlasPay.Finance.Application.Withdrawals.Exceptions;
using AtlasPay.Observability.Behaviors;
using AtlasPay.Observability.Metrics;

namespace AtlasPay.Finance.Application.Observability;

internal static class FinanceCommandExtensions
{
    internal static async Task<TResult> ExecuteFinanceAsync<TResult>(
        this CommandMetricsBehavior metrics,
        FinanceOperation operation,
        Func<CommandExecution, CancellationToken, Task<TResult>> next,
        CancellationToken ct)
    {
        var execution = new CommandExecution();
        using var span = AtlasPayActivitySource.Source.StartActivity($"finance.{operation}");
        try
        {
            var result = await metrics.ExecuteAsync(
                operation,
                token => next(execution, token),
                classifyException: execution.ClassifyException,
                classifyResult: _ => execution.Outcome,
                ct: ct);
            var outcome = execution.Outcome;
            span?.SetTag("atlaspay.outcome", outcome.ToString());
            if (outcome == CommandOutcome.Rejected)
                span?.SetStatus(ActivityStatusCode.Error);
            return result;
        }
        catch (Exception ex)
        {
            var outcome = execution.ClassifyException(ex);
            span?.SetTag("atlaspay.outcome", outcome.ToString());
            if (outcome != CommandOutcome.Cancelled)
                span?.SetStatus(ActivityStatusCode.Error);
            throw;
        }
    }
}

internal sealed class CommandExecution
{
    public CommandOutcome Outcome { get; private set; } = CommandOutcome.Success;

    public T Replay<T>(T result)
    {
        Outcome = CommandOutcome.Replayed;
        return result;
    }

    public T Reject<T>(T result)
    {
        Outcome = CommandOutcome.Rejected;
        return result;
    }

    public void ApplyTransition(Action transition)
    {
        try
        {
            transition();
        }
        catch (InvalidOperationException)
        {
            Outcome = CommandOutcome.Rejected;
            throw;
        }
    }

    public CommandOutcome ClassifyException(Exception exception)
    {
        if (exception is OperationCanceledException)
            return CommandOutcome.Cancelled;

        return IsRejection(exception) ? CommandOutcome.Rejected : CommandOutcome.Error;
    }

    private bool IsRejection(Exception exception) =>
        Outcome == CommandOutcome.Rejected || exception is
            ArgumentException or KeyNotFoundException or UnauthorizedAccessException or
            FinancialOperationConflictException or TransferRequestConflictException or
            TransferReversalConflictException or DepositRequestConflictException or
            WithdrawalRequestConflictException or DuplicateTransferRequestException or
            DuplicateDepositRequestException or DuplicateWithdrawalRequestException;
}
