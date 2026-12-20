using AtlasPay.Finance.Application.Abstractions.Identity;
using AtlasPay.Finance.Application.Abstractions.Persistence;
using AtlasPay.Finance.Application.Observability;
using AtlasPay.Observability.Behaviors;

namespace AtlasPay.Finance.Application.Accounts.Commands.UnfreezeAccount;

public sealed class UnfreezeAccountHandler(
    IAccountRepository accounts,
    ICurrentCustomer currentCustomer,
    IUnitOfWork unitOfWork,
    FinanceMetrics financeMetrics,
    CommandMetricsBehavior commandMetrics)
{
    public Task<bool> HandleAsync(
        UnfreezeAccountCommand command,
        CancellationToken ct = default)
        => commandMetrics.ExecuteFinanceAsync(
            FinanceOperation.AccountUnfreeze,
            (execution, token) => HandleCoreAsync(command, execution, token),
            ct);

    private async Task<bool> HandleCoreAsync(
        UnfreezeAccountCommand command,
        CommandExecution execution,
        CancellationToken ct)
    {
        var account = await accounts.GetByIdAsync(
            command.AccountId, currentCustomer.CustomerId, ct);

        if (account is null)
            return execution.Reject(false);

        execution.ApplyTransition(account.Unfreeze);

        var changes = await unitOfWork.SaveChangesAsync(ct);
        if (changes > 0)
        {
            financeMetrics.RecordCompleted(FinanceOperation.AccountUnfreeze);
        }

        return true;
    }
}
