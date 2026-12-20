using AtlasPay.Finance.Application.Abstractions.Identity;
using AtlasPay.Finance.Application.Abstractions.Persistence;
using AtlasPay.Finance.Application.Observability;

namespace AtlasPay.Finance.Application.Accounts.Commands.ActivateAccount;


public sealed class ActivateAccountHandler(
    IAccountRepository accounts,
    ICurrentCustomer currentCustomer,
    IUnitOfWork unitOfWork,
    FinanceMetrics financeMetrics)
{
    public async Task<bool> HandleAsync(
        ActivateAccountCommand command,
        CancellationToken ct)
    {
        var account = await accounts.GetByIdAsync
                (command.AccountId, currentCustomer.CustomerId, ct);

        if (account == null)
            return false;

        account.Activate();

        var changes = await unitOfWork.SaveChangesAsync(ct);
        if (changes > 0)
        {
            financeMetrics.RecordCompleted(FinanceOperation.AccountActivation);
        }

        return true;
    }
}
