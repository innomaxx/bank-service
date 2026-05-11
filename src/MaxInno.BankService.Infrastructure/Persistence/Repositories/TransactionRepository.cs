
using Microsoft.EntityFrameworkCore;

using MaxInno.BankService.Application.DTOs;
using MaxInno.BankService.Application.Entities;
using MaxInno.BankService.Application.Interfaces;

namespace MaxInno.BankService.Infrastructure.Persistence.Repositories;

public class TransactionRepository(
    AppDbContext context) : ITransactionRepository
{
    public Task<bool> ExistsAsync(Guid customerId, string externalId, CancellationToken cancellationToken = default)
    {
        return context.Transactions.AnyAsync(transaction => transaction.CustomerId == customerId && transaction.ExternalId == externalId, cancellationToken);
    }

    public Task<bool> ExistsAsync(Guid customerId, DateTimeOffset transactionDate, decimal amount, string currency, CancellationToken cancellationToken = default)
    {
        return context.Transactions.AnyAsync(transaction =>
            transaction.CustomerId == customerId &&
            transaction.TransactionDate == transactionDate &&
            transaction.Amount == amount &&
            transaction.Currency == currency &&
            transaction.ExternalId == null, cancellationToken);
    }

    public Task AddAsync(Transaction transaction, CancellationToken cancellationToken = default)
    {
        return context.Transactions.AddAsync(transaction, cancellationToken).AsTask();
    }

    public Task AddRangeAsync(IEnumerable<Transaction> transactions, CancellationToken cancellationToken = default)
    {
        return context.Transactions.AddRangeAsync(transactions, cancellationToken);
    }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return context.SaveChangesAsync(cancellationToken);
    }

    public async Task<(IReadOnlyList<Transaction> Items, int TotalCount)> QueryAsync(
        Guid customerId, TransactionQueryParams query, CancellationToken cancellationToken = default)
    {
        IQueryable<Transaction> q = context.Transactions
            .Where(transaction => transaction.CustomerId == customerId);

        if (query.From.HasValue)
        {
            q = q.Where(transaction => transaction.TransactionDate >= query.From.Value);
        }

        if (query.To.HasValue)
        {
            q = q.Where(transaction => transaction.TransactionDate <= query.To.Value);
        }

        if (!string.IsNullOrEmpty(query.Currency))
        {
            q = q.Where(transaction => transaction.Currency == query.Currency);
        }

        if (!string.IsNullOrEmpty(query.SourceChannel))
        {
            q = q.Where(transaction => transaction.SourceChannel == query.SourceChannel);
        }

        int total = await q.CountAsync(cancellationToken);
        List<Transaction> items = await q
            .OrderByDescending(transaction => transaction.TransactionDate)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    public async Task<StatsSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        DateTimeOffset cutoff = DateTimeOffset.UtcNow.AddDays(-30);

        long totalCount = await context.Transactions.LongCountAsync(cancellationToken);
        long uniqueCustomers = await context.Transactions
            .Select(transaction => transaction.CustomerId)
            .Distinct()
            .LongCountAsync(cancellationToken);

        List<CurrencyVolume> volumesByCurrency = await context.Transactions
            .GroupBy(transaction => transaction.Currency)
            .Select(grouping => new CurrencyVolume { Currency = grouping.Key, TotalAmount = grouping.Sum(transaction => transaction.Amount), Count = grouping.LongCount() })
            .ToListAsync(cancellationToken);

        List<ChannelCount> countsByChannel = await context.Transactions
            .GroupBy(transaction => transaction.SourceChannel)
            .Select(grouping => new ChannelCount { SourceChannel = grouping.Key, Count = grouping.LongCount() })
            .ToListAsync(cancellationToken);

        var rawDaily = await context.Transactions
            .Where(transaction => transaction.TransactionDate >= cutoff)
            .GroupBy(transaction => new { transaction.TransactionDate.Year, transaction.TransactionDate.Month, transaction.TransactionDate.Day })
            .Select(grouping => new { grouping.Key.Year, grouping.Key.Month, grouping.Key.Day, Count = grouping.LongCount(), TotalAmount = grouping.Sum(transaction => transaction.Amount) })
            .OrderBy(grouping => grouping.Year)
            .ThenBy(grouping => grouping.Month)
            .ThenBy(grouping => grouping.Day)
            .ToListAsync(cancellationToken);

        return new StatsSummaryDto
        {
            TotalTransactions = totalCount,
            UniqueCustomers = uniqueCustomers,
            VolumesByCurrency = volumesByCurrency,
            CountsByChannel = countsByChannel,
            DailyTrend = rawDaily
                .Select(daily => new DailyTrend
                {
                    Date = new DateOnly(daily.Year, daily.Month, daily.Day),
                    Count = daily.Count,
                    TotalAmount = daily.TotalAmount
                })
                .ToList()
        };
    }
}
