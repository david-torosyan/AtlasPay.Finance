using AtlasPay.Finance.Application.Abstractions.Identity;
using AtlasPay.Finance.Application.Abstractions.Persistence;
using AtlasPay.Finance.Application.Observability;

namespace AtlasPay.Finance.Application.Accounts.Commands.UnfreezeAccount;

public sealed class UnfreezeAccountHandler(
    IAccountRepository accounts,
    ICurrentCustomer currentCustomer,
    IUnitOfWork unitOfWork,
    FinanceMetrics financeMetrics)
{
    public async Task<bool> HandleAsync(
        UnfreezeAccountCommand command,
        CancellationToken ct = default)
    {
        var account = await accounts.GetByIdAsync(
            command.AccountId, currentCustomer.CustomerId, ct);

        if (account is null)
            return false;

        account.Unfreeze();

        var changes = await unitOfWork.SaveChangesAsync(ct);
        if (changes > 0)
        {
            financeMetrics.RecordCompleted(FinanceOperation.AccountUnfreeze);
        }

        return true;
    }
}
