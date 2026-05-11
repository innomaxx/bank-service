
using MaxInno.BankService.Application.DTOs;
using MaxInno.BankService.Application.Entities;
using MaxInno.BankService.Application.Exceptions;
using MaxInno.BankService.Application.Interfaces;
using MaxInno.BankService.Application.Mapping;

namespace MaxInno.BankService.Application.Services;

public class TransactionService(
    ITransactionRepository repository,
    IDateTimeProvider dateTime,
    ITransactionMapper mapper) : ITransactionService
{
    public async Task<TransactionDto> CreateAsync(CreateTransactionCommand command, CancellationToken cancellationToken = default)
    {
        bool isDuplicate = command.ExternalId is not null
            ? await repository.ExistsAsync(command.CustomerId, command.ExternalId, cancellationToken)
            : await repository.ExistsAsync(command.CustomerId, command.TransactionDate, command.Amount, command.Currency, cancellationToken);

        if (isDuplicate)
        {
            throw new DuplicateTransactionException();
        }

        var transaction = new Transaction
        {
            Id = Guid.NewGuid(),
            CustomerId = command.CustomerId,
            TransactionDate = command.TransactionDate,
            Amount = command.Amount,
            Currency = command.Currency,
            SourceChannel = command.SourceChannel,
            ExternalId = command.ExternalId,
            CreatedAt = dateTime.UtcNow
        };

        await repository.AddAsync(transaction, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);
        return mapper.Map(transaction);
    }

    public async Task<PagedResult<TransactionDto>> GetByCustomerAsync(Guid customerId, TransactionQueryParams query, CancellationToken cancellationToken = default)
    {
        if (query.PageSize > 100)
        {
            query.PageSize = 100;
        }

        (IReadOnlyList<Transaction> items, int total) = await repository.QueryAsync(customerId, query, cancellationToken);
        return new PagedResult<TransactionDto>
        {
            Data = items.Select(mapper.Map).ToList(),
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = total
        };
    }
}
