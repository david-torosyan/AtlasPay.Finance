
using AtlasPay.Contracts.Events.Finance;
using AtlasPay.Contracts.Events.Finance.V2;
using AtlasPay.Finance.Application.Abstractions.Persistence;
using AtlasPay.Finance.Application.Transfers.Exceptions;
using AtlasPay.Finance.Application.Exceptions;
using AtlasPay.Finance.Application.Observability;
using AtlasPay.Finance.Domain.Ledger.Entities;
using AtlasPay.Finance.Domain.Ledger.ValueObjects;
using AtlasPay.Finance.Domain.Outbox.Entities;
using AtlasPay.Finance.Domain.Transfers.Entities;
using AtlasPay.Finance.Domain.Transfers.ValueObjects;
using AtlasPay.Observability.Behaviors;
using System.Text.Json;

namespace AtlasPay.Finance.Application.Transfers.Commands.ReverseTransfer;

public sealed class ReverseTransferHandler(
    ITransferRepository transferRepository,
    ITransferReversalRepository reversalRepository,
    ILedgerTransactionRepository ledgerTransactionRepository,
    IAccountLockRepository accountLockRepository,
    ITransferLedgerRepository transferLedgerRepository,
    IUnitOfWork unitOfWork,
    IOutboxRepository outboxRepository,
    CommandMetricsBehavior commandMetrics)
{
    public Task<ReverseTransferResult> HandleAsync(
        ReverseTransferCommand command,
        CancellationToken ct = default)
        => commandMetrics.ExecuteFinanceAsync(
            FinanceOperation.TransferReversal,
            (execution, token) => HandleCoreAsync(command, execution, token),
            ct);

    private async Task<ReverseTransferResult> HandleCoreAsync(
        ReverseTransferCommand command,
        CommandExecution execution,
        CancellationToken ct)
    {
        if (command.RequestId == Guid.Empty)
            throw new ArgumentException("RequestId is required.");

        if (command.TransferId == Guid.Empty)
            throw new ArgumentException("TransferId is required.");

        var reason = command.Reason?.Trim();

        if (string.IsNullOrWhiteSpace(reason) || reason.Length > 500)
            throw new ArgumentException("Invalid reversal reason.");

        var existing = await reversalRepository.GetByRequestIdAsync(
            command.RequestId, ct);

        if (existing is not null)
            return execution.Replay(MatchExisting(existing, command));

        var reversal = TransferReversal.Create(
            command.RequestId,
            command.TransferId,
            reason);

        try
        {
            await unitOfWork.ExecuteInTransactionAsync(
                async token =>
                {
                    var transfer = await transferRepository.GetByIdAsync(
                        command.TransferId, token)
                        ?? throw new KeyNotFoundException(
                            "Original transfer not found.");

                    if (transfer.Status != TransferStatus.Completed)
                        throw new FinancialOperationConflictException(
                            "Only completed transfers can be reversed.");

                    // Lock accounts in a consistent order.
                    var accounts = await accountLockRepository.LockAccountsAsync(
                            transfer.FromAccountId,
                            transfer.ToAccountId,
                            token);

                    var duplicate = await reversalRepository
                        .GetByRequestIdAsync(command.RequestId, token);

                    if (duplicate is not null)
                        throw new TransferReversalConflictException(
                            "Reversal request already exists.");

                    var previousReversal = await reversalRepository
                        .GetByOriginalTransferIdAsync(
                            transfer.Id, token);

                    if (previousReversal is not null)
                        throw new TransferReversalConflictException(
                            "Transfer has already been reversed.");

                    var originalLedger =
                        await ledgerTransactionRepository
                            .GetByReferenceIdAsync(transfer.Id, token)
                        ?? throw new InvalidOperationException(
                            "Original ledger transaction not found.");

                    if (!originalLedger.IsPosted ||
                        originalLedger.Type != LedgerTransactionType.Transfer)
                        throw new InvalidOperationException(
                            "Original ledger transaction is invalid.");

                    // Get customer ledger states.
                    var sender = await transferLedgerRepository
                        .GetByAccountIdAsync(
                            transfer.FromAccountId, token);

                    var recipient = await transferLedgerRepository
                        .GetByAccountIdAsync(
                            transfer.ToAccountId, token);

                    if (sender.LedgerAccount.Type != LedgerAccountType.Liability ||
                        recipient.LedgerAccount.Type != LedgerAccountType.Liability ||
                        sender.LedgerAccount.Currency != transfer.Amount.Currency ||
                        recipient.LedgerAccount.Currency != transfer.Amount.Currency ||
                        sender.Balance.Balance.Currency != transfer.Amount.Currency ||
                        recipient.Balance.Balance.Currency != transfer.Amount.Currency)
                    {
                        throw new InvalidOperationException(
                            "Transfer ledger configuration is invalid.");
                    }

                    // The original recipient must return the funds.
                    if (recipient.Balance.Balance.Amount
                        < transfer.Amount.Amount)
                    {
                        throw new FinancialOperationConflictException(
                            "Recipient has insufficient funds for reversal.");
                    }

                    // Create opposite ledger postings.
                    var reversalLedger =
                        LedgerTransaction.CreateReversal(
                            reversal.Id,
                            originalLedger);

                    // Reverse customer balance movements.
                    sender.Balance.Credit(
                        transfer.Amount,
                        sender.LedgerAccount.Type);

                    recipient.Balance.Debit(
                        transfer.Amount,
                        recipient.LedgerAccount.Type);

                    await reversalRepository.AddAsync(
                        reversal, token);

                    await ledgerTransactionRepository.AddAsync(
                        reversalLedger, token);

                    var eventId = Guid.NewGuid();

                    var integrationEvent = new TransferReversedV2(
                        EventId: eventId,
                        ReversalId: reversal.Id,
                        OriginalTransferId: transfer.Id,
                        FromAccountId: transfer.FromAccountId,
                        FromCustomerId: accounts.Single(x => x.Id == transfer.FromAccountId).CustomerId,
                        ToAccountId: transfer.ToAccountId,
                        ToCustomerId: accounts.Single(x => x.Id == transfer.ToAccountId).CustomerId,
                        Amount: transfer.Amount.Amount,
                        Currency: transfer.Amount.Currency.ToString(),
                        OccurredAt: DateTime.UtcNow);

                    var payload = JsonSerializer.Serialize(
                        integrationEvent,
                        new JsonSerializerOptions(JsonSerializerDefaults.Web));

                    var outboxMessage = OutboxMessage.Create(
                        eventId,
                        FinanceEventTypes.TransferReversedV2,
                        payload);

                    await outboxRepository.AddAsync(
                        outboxMessage,
                        token);
                },
                ct);
        }
        catch (DuplicateTransferReversalRequestException)
        {
            var saved = await reversalRepository.GetByRequestIdAsync(
                command.RequestId, ct);

            if (saved is not null)
                return execution.Replay(MatchExisting(saved, command));

            throw;
        }

        return new ReverseTransferResult(reversal.Id);
    }

    private static ReverseTransferResult MatchExisting(
        TransferReversal existing,
        ReverseTransferCommand command)
    {
        if (existing.OriginalTransferId != command.TransferId ||
            existing.Reason != command.Reason?.Trim())
        {
            throw new TransferReversalConflictException(
                "RequestId belongs to a different reversal.");
        }

        return new ReverseTransferResult(existing.Id);
    }
}
