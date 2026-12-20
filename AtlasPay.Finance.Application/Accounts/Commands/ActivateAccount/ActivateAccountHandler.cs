using AtlasPay.Finance.Application.Abstractions.Identity;
using AtlasPay.Finance.Application.Abstractions.Persistence;
using AtlasPay.Finance.Application.Observability;
using AtlasPay.Observability.Behaviors;

namespace AtlasPay.Finance.Application.Accounts.Commands.ActivateAccount;


public sealed class ActivateAccountHandler(
    IAccountRepository accounts,
    ICurrentCustomer currentCustomer,
    IUnitOfWork unitOfWork,
    FinanceMetrics financeMetrics,
    CommandMetricsBehavior commandMetrics)
{
    public Task<bool> HandleAsync(
        ActivateAccountCommand command,
        CancellationToken ct)
        => commandMetrics.ExecuteFinanceAsync(
            FinanceOperation.AccountActivation,
            (execution, token) => HandleCoreAsync(command, execution, token),
            ct);

    private async Task<bool> HandleCoreAsync(
        ActivateAccountCommand command,
        CommandExecution execution,
        CancellationToken ct)
    {
        var account = await accounts.GetByIdAsync
                (command.AccountId, currentCustomer.CustomerId, ct);

        if (account == null)
            return execution.Reject(false);

        execution.ApplyTransition(account.Activate);

        var changes = await unitOfWork.SaveChangesAsync(ct);
        if (changes > 0)
        {
            financeMetrics.RecordCompleted(FinanceOperation.AccountActivation);
        }

        return true;
    }
}
