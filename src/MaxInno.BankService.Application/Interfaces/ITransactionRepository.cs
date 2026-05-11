
using MaxInno.BankService.Application.DTOs;
using MaxInno.BankService.Application.Entities;

namespace MaxInno.BankService.Application.Interfaces;

public interface ITransactionRepository
{
    Task<bool> ExistsAsync(Guid customerId, string externalId, CancellationToken cancellationToken = default);

    Task<bool> ExistsAsync(Guid customerId, DateTimeOffset transactionDate, decimal amount, string currency, CancellationToken cancellationToken = default);

    Task AddAsync(Transaction transaction, CancellationToken cancellationToken = default);

    Task AddRangeAsync(IEnumerable<Transaction> transactions, CancellationToken cancellationToken = default);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<Transaction> Items, int TotalCount)> QueryAsync(Guid customerId, TransactionQueryParams query, CancellationToken cancellationToken = default);

    Task<StatsSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default);
}
