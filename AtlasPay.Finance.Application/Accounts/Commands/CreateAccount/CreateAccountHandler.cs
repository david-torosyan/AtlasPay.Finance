using AtlasPay.Finance.Application.Abstractions.Persistence;
using AtlasPay.Finance.Application.Observability;
using AtlasPay.Finance.Domain.Accounts.Entities;
using AtlasPay.Finance.Domain.Ledger.Entities;
using AtlasPay.Finance.Domain.Ledger.ValueObjects;
using AtlasPay.Observability.Behaviors;

namespace AtlasPay.Finance.Application.Accounts.Commands.CreateAccount;

public sealed class CreateAccountHandler
{
    private readonly IAccountRepository _accounts;
    private readonly ILedgerAccountRepository _ledgerAccounts;
    private readonly IAccountBalanceRepository _balances;
    private readonly IUnitOfWork _unitOfWork;
    private readonly FinanceMetrics _financeMetrics;
    private readonly CommandMetricsBehavior _commandMetrics;

    public CreateAccountHandler(
        IAccountRepository accounts,
        ILedgerAccountRepository ledgerAccounts,
        IAccountBalanceRepository balances,
        IUnitOfWork unitOfWork,
        FinanceMetrics financeMetrics,
        CommandMetricsBehavior commandMetrics)
    {
        _accounts = accounts;
        _ledgerAccounts = ledgerAccounts;
        _balances = balances;
        _unitOfWork = unitOfWork;
        _financeMetrics = financeMetrics;
        _commandMetrics = commandMetrics;
    }

    public Task<Guid> HandleAsync(
        CreateAccountCommand command,
        CancellationToken ct)
        => _commandMetrics.ExecuteFinanceAsync(
            FinanceOperation.AccountCreation,
            (_, token) => HandleCoreAsync(command, token),
            ct);

    private async Task<Guid> HandleCoreAsync(
        CreateAccountCommand command,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(command);

        var account = Account.Create(
            command.CustomerId,
            command.Currency);

        var ledgerAccount = LedgerAccount.Create(
            account.Id,
            LedgerAccountType.Liability,
            account.Currency);

        var balance = AccountBalance.Create(
            ledgerAccount.Id,
            account.Currency);

        await _accounts.AddAsync(account, ct);
        await _ledgerAccounts.AddAsync(ledgerAccount, ct);
        await _balances.AddAsync(balance, ct);

        var changes = await _unitOfWork.SaveChangesAsync(ct);
        if (changes > 0)
        {
            _financeMetrics.RecordCompleted(FinanceOperation.AccountCreation);
        }

        return account.Id;
    }
}
