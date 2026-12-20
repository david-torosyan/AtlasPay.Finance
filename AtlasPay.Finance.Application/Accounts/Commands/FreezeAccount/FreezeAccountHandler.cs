using AtlasPay.Finance.Application.Abstractions.Identity;
using AtlasPay.Finance.Application.Abstractions.Persistence;
using AtlasPay.Finance.Application.Observability;

namespace AtlasPay.Finance.Application.Accounts.Commands.FreezeAccount;

public sealed class FreezeAccountHandler(
    IAccountRepository accounts,
    ICurrentCustomer currentCustomer,
    IUnitOfWork unitOfWork,
    FinanceMetrics financeMetrics)
{
    public async Task<bool> HandleAsync(
        FreezeAccountCommand command,
        CancellationToken ct = default)
    {
        var account = await accounts.GetByIdAsync(
            command.AccountId, currentCustomer.CustomerId, ct);

        if (account is null)
            return false;

        account.Freeze();

        var changes = await unitOfWork.SaveChangesAsync(ct);
        if (changes > 0)
        {
            financeMetrics.RecordCompleted(FinanceOperation.AccountFreeze);
        }

        return true;
    }
}
