using AtlasPay.Observability.Tracing;
using System.Diagnostics;
using AtlasPay.Finance.Application.Abstractions.Persistence;

namespace AtlasPay.Finance.Application.Ledger.Queries.CheckLedgerIntegrity;

public sealed class CheckLedgerIntegrityHandler(
    ILedgerIntegrityRepository repository)
{
    public async Task<CheckLedgerIntegrityResult> HandleAsync(
        CancellationToken ct = default)
    {
        using var span = AtlasPayActivitySource.Source.StartActivity("finance.ledger.CheckLedgerIntegrity");
        try
        {
            var items = await repository.GetUnbalancedTransactionsAsync(ct);

            return new CheckLedgerIntegrityResult(items.Count, items);
        }
        catch (Exception)
        {
            span?.SetStatus(ActivityStatusCode.Error);
            throw;
        }
    }
}