using AtlasPay.Finance.Application.Abstractions.Identity;
using AtlasPay.Finance.Application.Abstractions.Persistence;
using AtlasPay.Finance.Application.Observability;
using AtlasPay.Observability.Behaviors;

namespace AtlasPay.Finance.Application.Accounts.Commands.FreezeAccount;

public sealed class FreezeAccountHandler(
    IAccountRepository accounts,
    ICurrentCustomer currentCustomer,
    IUnitOfWork unitOfWork,
    FinanceMetrics financeMetrics,
    CommandMetricsBehavior commandMetrics)
{
    public Task<bool> HandleAsync(
        FreezeAccountCommand command,
        CancellationToken ct = default)
        => commandMetrics.ExecuteFinanceAsync(
            FinanceOperation.AccountFreeze,
            (execution, token) => HandleCoreAsync(command, execution, token),
            ct);

    private async Task<bool> HandleCoreAsync(
        FreezeAccountCommand command,
        CommandExecution execution,
        CancellationToken ct)
    {
        var account = await accounts.GetByIdAsync(
            command.AccountId, currentCustomer.CustomerId, ct);

        if (account is null)
            return execution.Reject(false);

        execution.ApplyTransition(account.Freeze);

        var changes = await unitOfWork.SaveChangesAsync(ct);
        if (changes > 0)
        {
            financeMetrics.RecordCompleted(FinanceOperation.AccountFreeze);
        }

        return true;
    }
}
