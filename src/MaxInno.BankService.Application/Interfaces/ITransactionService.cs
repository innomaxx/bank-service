
using MaxInno.BankService.Application.DTOs;

namespace MaxInno.BankService.Application.Interfaces;

public interface ITransactionService
{
    Task<TransactionDto> CreateAsync(CreateTransactionCommand command, CancellationToken cancellationToken = default);

    Task<PagedResult<TransactionDto>> GetByCustomerAsync(Guid customerId, TransactionQueryParams query, CancellationToken cancellationToken = default);
}
