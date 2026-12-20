using AtlasPay.Finance.Application.Deposits.Exceptions;
using AtlasPay.Finance.Application.Exceptions;
using AtlasPay.Finance.Application.Transfers.Exceptions;
using AtlasPay.Finance.Application.Withdrawals.Exceptions;
using System.Diagnostics;

namespace AtlasPay.Finance.Application.Observability;

public sealed class CommandMetricsBehavior(FinanceMetrics metrics)
{
    internal async Task<TResult> ExecuteAsync<TResult>(
        FinanceOperation operation,
        Func<CommandExecution, Task<TResult>> next)
    {
        var execution = new CommandExecution();
        var start = Stopwatch.GetTimestamp();
        var outcome = "error";
        try
        {
            var result = await next(execution);
            outcome = execution.Outcome;
            return result;
        }
        catch (OperationCanceledException)
        {
            outcome = "cancelled";
            throw;
        }
        catch (Exception ex) when (execution.IsRejection(ex))
        {
            outcome = "rejected";
            throw;
        }
        finally
        {
            metrics.RecordCommand(operation, outcome, Stopwatch.GetElapsedTime(start));
        }
    }
}

// One instance per invocation, including overlapping calls in the same DI scope.
internal sealed class CommandExecution
{
    public string Outcome { get; private set; } = "success";

    public T Replay<T>(T result)
    {
        Outcome = "replayed";
        return result;
    }

    public T Reject<T>(T result)
    {
        Outcome = "rejected";
        return result;
    }

    public void ApplyTransition(Action transition)
    {
        // Only domain transition failures are expected. Persistence can also
        // throw InvalidOperationException for technical failures.
        try
        {
            transition();
        }
        catch (InvalidOperationException)
        {
            Outcome = "rejected";
            throw;
        }
    }

    public bool IsRejection(Exception exception) =>
        Outcome == "rejected" || exception is
            ArgumentException or KeyNotFoundException or UnauthorizedAccessException or
            FinancialOperationConflictException or TransferRequestConflictException or
            TransferReversalConflictException or DepositRequestConflictException or
            WithdrawalRequestConflictException or DuplicateTransferRequestException or
            DuplicateDepositRequestException or DuplicateWithdrawalRequestException;
}
